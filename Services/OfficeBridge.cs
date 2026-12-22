using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Booking.Services;

public sealed class OfficeBridge : BackgroundService
{
    private const int MaxFileBytes = 10 * 1024 * 1024;
    private const int MaxOpenSessions = 20;
    private const int MaxTemporaryDrafts = 8;
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(2);
    private readonly ConcurrentDictionary<Guid, Session> sessions = new();
    private readonly ConcurrentDictionary<string, Draft> drafts = new(StringComparer.Ordinal);
    private readonly IConfiguration configuration;
    private readonly ILogger<OfficeBridge> logger;
    private readonly HttpClient httpClient = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(45)
    };

    public OfficeBridge(IConfiguration configuration, ILogger<OfficeBridge> logger)
    {
        this.configuration = configuration;
        this.logger = logger;
    }

    public string Server => RequiredHttpsOrigin("DocumentServerUrl");

    public sealed class Session
    {
        internal Session(Guid id, byte[] bytes, string title)
        {
            Id = id;
            Bytes = bytes;
            Title = title;
            Key = Guid.NewGuid().ToString("N");
            ExpiresAt = DateTimeOffset.UtcNow.Add(SessionLifetime);
        }

        internal Guid Id { get; }
        internal byte[] Bytes { get; set; }
        internal DateTimeOffset ExpiresAt { get; set; }
        internal string? DraftKey { get; set; }
        internal bool Changed { get; set; }
        public string Key { get; }
        public string Title { get; }
    }

    private sealed record Draft(byte[] Bytes, DateTimeOffset ExpiresAt);

    public Session Open(byte[] bytes, string title)
    {
        Validate(bytes, title);
        if (sessions.Count >= MaxOpenSessions)
        {
            throw new InvalidOperationException("The document editor is busy. Close another document and try again.");
        }

        var session = new Session(Guid.NewGuid(), bytes.ToArray(), Path.GetFileName(title));
        if (!sessions.TryAdd(session.Id, session))
        {
            throw new InvalidOperationException("Could not create a document editing session.");
        }
        return session;
    }

    public object Settings(Session session, bool readOnly, bool allowPrint)
    {
        var extension = Path.GetExtension(session.Title).TrimStart('.').ToLowerInvariant();
        var jwtSecret = RequiredSecret("JwtSecret");
        _ = RequiredSecret("OutboxSecret");
        var documentUrl = $"{CallbackBaseUrl()}/office/document/{session.Id:D}/{Sign($"{session.Id:N}:{session.Title}")}/{Uri.EscapeDataString(session.Title)}";
        var callbackUrl = $"{CallbackBaseUrl()}/office/callback/{session.Id:D}";
        var payload = new
        {
            document = new
            {
                fileType = extension,
                key = session.Key,
                title = session.Title,
                url = documentUrl,
                permissions = new
                {
                    edit = !readOnly,
                    download = !readOnly,
                    print = allowPrint
                }
            },
            documentType = "word",
            editorConfig = new
            {
                callbackUrl,
                mode = readOnly ? "view" : "edit",
                user = new { id = "medico-user", name = "Medico User" },
                customization = new { autosave = true, forcesave = true }
            },
            height = "100%",
            width = "100%"
        };

        return new
        {
            payload.document,
            payload.documentType,
            payload.editorConfig,
            payload.height,
            payload.width,
            token = CreateJwt(payload, jwtSecret)
        };
    }

    public IResult ServeDocument(Guid id, string signature, string title)
    {
        if (!sessions.TryGetValue(id, out var session) || session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return Results.NotFound();
        }

        var safeTitle = Path.GetFileName(title);
        if (!string.Equals(safeTitle, session.Title, StringComparison.Ordinal) ||
            !FixedTimeEquals(signature, Sign($"{id:N}:{safeTitle}")))
        {
            return Results.NotFound();
        }

        var contentType = safeTitle.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)
            ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
            : "application/msword";
        return Results.File(session.Bytes, contentType);
    }

    public async Task<IResult> HandleCallbackAsync(Guid id, HttpRequest request, CancellationToken cancellationToken)
    {
        var token = request.Headers.Authorization.ToString();
        if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            token = token[7..].Trim();
        }

        if (!TryReadJwtPayload(token, RequiredSecret("OutboxSecret"), out var payload))
        {
            return Results.Json(new { error = 1 }, statusCode: (int)HttpStatusCode.Unauthorized);
        }

        if (!sessions.TryGetValue(id, out var session) || session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return Results.Json(new { error = 1 }, statusCode: (int)HttpStatusCode.NotFound);
        }

        if (!payload.TryGetProperty("key", out var keyElement) ||
            keyElement.ValueKind != JsonValueKind.String ||
            !string.Equals(keyElement.GetString(), session.Key, StringComparison.Ordinal))
        {
            return Results.Json(new { error = 1 }, statusCode: (int)HttpStatusCode.Forbidden);
        }

        var status = payload.TryGetProperty("status", out var statusElement) && statusElement.TryGetInt32(out var parsedStatus)
            ? parsedStatus
            : 0;
        if (status is not (2 or 6))
        {
            session.ExpiresAt = DateTimeOffset.UtcNow.Add(SessionLifetime);
            return Results.Json(new { error = 0 });
        }

        if (!payload.TryGetProperty("url", out var urlElement) ||
            urlElement.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(urlElement.GetString()))
        {
            return Results.Json(new { error = 1 }, statusCode: (int)HttpStatusCode.BadRequest);
        }

        try
        {
            var bytes = await Fetch(urlElement.GetString()!, session.Title, cancellationToken);
            SaveTemporaryDraft(session, bytes);
            return Results.Json(new { error = 0 });
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or InvalidDataException)
        {
            logger.LogError(exception, "ONLYOFFICE callback could not fetch the updated document for session {SessionId}", id);
            return Results.Json(new { error = 1 }, statusCode: (int)HttpStatusCode.BadGateway);
        }
    }

    public async Task<byte[]> ConvertToPdfAsync(byte[] bytes, string title, CancellationToken cancellationToken = default)
    {
        var session = Open(bytes, title);
        try
        {
            var extension = Path.GetExtension(session.Title).TrimStart('.').ToLowerInvariant();
            var jwtSecret = RequiredSecret("JwtSecret");
            var documentUrl = $"{CallbackBaseUrl()}/office/document/{session.Id:D}/{Sign($"{session.Id:N}:{session.Title}")}/{Uri.EscapeDataString(session.Title)}";
            var pdfTitle = Path.ChangeExtension(session.Title, ".pdf");
            var payload = new
            {
                async = false,
                filetype = extension,
                key = session.Key,
                outputtype = "pdf",
                title = pdfTitle,
                url = documentUrl
            };
            var bodyToken = CreateJwt(payload, jwtSecret);
            var headerToken = CreateJwt(new { payload }, jwtSecret);
            var signedBody = new
            {
                payload.async,
                payload.filetype,
                payload.key,
                payload.outputtype,
                payload.title,
                payload.url,
                token = bodyToken
            };
            var bodyJson = JsonSerializer.Serialize(signedBody);
            var convertEndpoint = $"{Server}/ConvertService.ashx";

            for (int attempt = 0; attempt < 60; attempt++)
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, convertEndpoint);
                req.Headers.Accept.ParseAdd("application/json");
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", headerToken);
                req.Content = new StringContent(bodyJson, Encoding.UTF8, "application/json");

                using var resp = await httpClient.SendAsync(req, cancellationToken);
                var raw = await resp.Content.ReadAsStringAsync(cancellationToken);
                if (!resp.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException($"ONLYOFFICE PDF conversion failed ({(int)resp.StatusCode}).");
                }

                var (endConvert, fileUrl, errorCode) = ParseConversionResponse(raw);
                if (errorCode.HasValue && errorCode.Value != 0)
                {
                    throw new InvalidOperationException($"ONLYOFFICE conversion error {errorCode.Value}.");
                }

                if (endConvert && !string.IsNullOrWhiteSpace(fileUrl))
                {
                    return await DownloadConvertedPdfAsync(fileUrl, cancellationToken);
                }

                await Task.Delay(120, cancellationToken);
            }

            throw new TimeoutException("ONLYOFFICE PDF conversion timed out.");
        }
        finally
        {
            Close(session);
        }
    }

    private static (bool EndConvert, string? FileUrl, int? ErrorCode) ParseConversionResponse(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.StartsWith('<'))
        {
            var doc = System.Xml.Linq.XDocument.Parse(trimmed);
            var root = doc.Root;
            var errText = root?.Element("Error")?.Value;
            int? err = int.TryParse(errText, out var parsedErr) ? parsedErr : null;
            var endText = root?.Element("EndConvert")?.Value;
            var end = bool.TryParse(endText, out var parsedEnd) && parsedEnd;
            var url = root?.Element("FileUrl")?.Value;
            return (end, url, err);
        }

        using var jsonDoc = JsonDocument.Parse(trimmed);
        var obj = jsonDoc.RootElement;
        int? errorCode = obj.TryGetProperty("error", out var errProp) && errProp.ValueKind == JsonValueKind.Number
            ? errProp.GetInt32()
            : null;
        bool endConvert = obj.TryGetProperty("endConvert", out var endProp) &&
                          (endProp.ValueKind == JsonValueKind.True ||
                           (endProp.ValueKind == JsonValueKind.String && bool.TryParse(endProp.GetString(), out var b) && b));
        string? fileUrl = obj.TryGetProperty("fileUrl", out var urlProp) && urlProp.ValueKind == JsonValueKind.String
            ? urlProp.GetString()
            : null;
        return (endConvert, fileUrl, errorCode);
    }

    private async Task<byte[]> DownloadConvertedPdfAsync(string url, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            throw new InvalidDataException("ONLYOFFICE returned an invalid converted PDF URL.");
        }

        var server = new Uri(Server);
        if (uri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(uri.Host, server.Host, StringComparison.OrdinalIgnoreCase) ||
            uri.Port != server.Port)
        {
            throw new InvalidDataException("ONLYOFFICE returned a PDF URL outside the configured document server.");
        }

        using var response = await httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > MaxFileBytes)
        {
            throw new InvalidDataException("The converted PDF exceeds the 10 MB size limit.");
        }

        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (output.Length + read > MaxFileBytes)
            {
                throw new InvalidDataException("The converted PDF exceeds the 10 MB size limit.");
            }
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        var pdfBytes = output.ToArray();
        if (pdfBytes.Length < 4 || pdfBytes[0] != 0x25 || pdfBytes[1] != 0x50 || pdfBytes[2] != 0x44 || pdfBytes[3] != 0x46)
        {
            throw new InvalidDataException("The converted file is not a valid PDF document.");
        }
        return pdfBytes;
    }

    public async Task<byte[]> Fetch(string url, string title, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            throw new InvalidDataException("ONLYOFFICE returned an invalid document URL.");
        }

        var server = new Uri(Server);
        if (uri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(uri.Host, server.Host, StringComparison.OrdinalIgnoreCase) ||
            uri.Port != server.Port ||
            !uri.AbsolutePath.StartsWith("/cache/files/", StringComparison.Ordinal))
        {
            throw new InvalidDataException("ONLYOFFICE returned a document URL outside the configured document server.");
        }

        using var response = await httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > MaxFileBytes)
        {
            throw new InvalidDataException("The edited document exceeds the 10 MB size limit.");
        }

        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (output.Length + read > MaxFileBytes)
            {
                throw new InvalidDataException("The edited document exceeds the 10 MB size limit.");
            }
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        var bytes = output.ToArray();
        Validate(bytes, title);
        return bytes;
    }

    public static void Validate(byte[] bytes, string title)
    {
        if (bytes.Length == 0 || bytes.Length > MaxFileBytes)
        {
            throw new InvalidDataException("Word documents must be between 1 byte and 10 MB.");
        }

        var extension = Path.GetExtension(title);
        if (string.Equals(extension, ".docx", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                using var archive = new System.IO.Compression.ZipArchive(new MemoryStream(bytes), System.IO.Compression.ZipArchiveMode.Read);
                if (archive.GetEntry("[Content_Types].xml") is null || archive.GetEntry("word/document.xml") is null)
                {
                    throw new InvalidDataException("The selected file is not a valid DOCX document.");
                }
            }
            catch (InvalidDataException)
            {
                throw;
            }
            catch (Exception exception) when (exception is IOException or ArgumentException)
            {
                throw new InvalidDataException("The selected file is not a valid DOCX document.", exception);
            }
            return;
        }

        if (string.Equals(extension, ".doc", StringComparison.OrdinalIgnoreCase) &&
            bytes.Length >= 8 &&
            bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }))
        {
            return;
        }

        throw new InvalidDataException("Only valid .docx and .doc Word documents are supported.");
    }

    public static byte[] Blank()
    {
        using var stream = new MemoryStream();
        using (var archive = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        {
            static void AddEntry(System.IO.Compression.ZipArchive zip, string path, string xml)
            {
                using var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                writer.Write(xml);
            }

            AddEntry(
                archive,
                "[Content_Types].xml",
                """<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>""");
            AddEntry(
                archive,
                "_rels/.rels",
                """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>""");
            AddEntry(
                archive,
                "word/document.xml",
                """<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body><w:p/></w:body></w:document>""");
        }
        return stream.ToArray();
    }

    public byte[]? Recover(string key)
    {
        if (!drafts.TryGetValue(key, out var draft))
        {
            return null;
        }
        if (draft.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            drafts.TryRemove(key, out _);
            return null;
        }
        return draft.Bytes.ToArray();
    }

    public void Discard(string key) => drafts.TryRemove(key, out _);

    public void MarkChanged(Session session)
    {
        lock (session)
        {
            session.Changed = true;
            session.ExpiresAt = DateTimeOffset.UtcNow.Add(SessionLifetime);
        }
    }

    public void ResetDraft(Session session, string? key)
    {
        lock (session)
        {
            if (!string.IsNullOrEmpty(session.DraftKey))
            {
                drafts.TryRemove(session.DraftKey, out _);
            }
            session.DraftKey = key;
            session.Changed = false;
        }
    }

    public async Task<bool> Snapshot(Session session, string url)
    {
        var bytes = await Fetch(url, session.Title);
        SaveTemporaryDraft(session, bytes);
        return true;
    }

    public void Close(Session? session)
    {
        if (session is not null)
        {
            sessions.TryRemove(session.Id, out _);
        }
    }

    private void SaveTemporaryDraft(Session session, byte[] bytes)
    {
        lock (session)
        {
            session.Bytes = bytes;
            session.ExpiresAt = DateTimeOffset.UtcNow.Add(SessionLifetime);
            if (!string.IsNullOrEmpty(session.DraftKey) && session.Changed)
            {
                drafts[session.DraftKey] = new Draft(bytes.ToArray(), DateTimeOffset.UtcNow.Add(SessionLifetime));
                while (drafts.Count > MaxTemporaryDrafts)
                {
                    var oldest = drafts.MinBy(item => item.Value.ExpiresAt);
                    if (oldest.Key is null || !drafts.TryRemove(oldest.Key, out _))
                    {
                        break;
                    }
                }
            }
        }
    }

    private string CallbackBaseUrl()
    {
        var selectedEnv = configuration["Environment"] ?? configuration["ActiveEnvironment"];
        var envCallback = string.IsNullOrWhiteSpace(selectedEnv)
            ? null
            : configuration.GetSection("Environments")
                .GetChildren()
                .FirstOrDefault(section => string.Equals(section.Key, selectedEnv, StringComparison.OrdinalIgnoreCase))
                ?["CallbackBaseUrl"];

        var value = configuration["OnlyOffice:CallbackBaseUrl"];
        if (string.IsNullOrWhiteSpace(value))
        {
            value = envCallback;
        }
        if (string.IsNullOrWhiteSpace(value))
        {
            value = configuration["CallbackBaseUrl"];
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new InvalidOperationException("OnlyOffice:CallbackBaseUrl must be configured as an HTTPS URL.");
        }
        return uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
    }

    private string RequiredHttpsOrigin(string setting)
    {
        var value = configuration[$"OnlyOffice:{setting}"];
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new InvalidOperationException($"OnlyOffice:{setting} must be configured as an HTTPS URL.");
        }
        return uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
    }

    private string RequiredSecret(string setting)
    {
        var value = configuration[$"OnlyOffice:{setting}"];
        if (string.IsNullOrWhiteSpace(value) || value.Length < 32)
        {
            throw new InvalidOperationException($"OnlyOffice:{setting} must be provided as a secret of at least 32 characters.");
        }
        return value;
    }

    private string Sign(string value) => Base64Url(HMACSHA256.HashData(
        Encoding.UTF8.GetBytes(RequiredSecret("JwtSecret")),
        Encoding.UTF8.GetBytes(value)));

    private string CreateJwt<T>(T payload, string secret)
    {
        var header = Base64Url(Encoding.UTF8.GetBytes("{\"alg\":\"HS256\",\"typ\":\"JWT\"}"));
        var body = Base64Url(JsonSerializer.SerializeToUtf8Bytes(payload));
        var input = $"{header}.{body}";
        return $"{input}.{Base64Url(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.ASCII.GetBytes(input)))}";
    }

    private static bool TryReadJwtPayload(string token, string secret, out JsonElement payload)
    {
        payload = default;
        var parts = token.Split('.');
        if (parts.Length != 3 || !TryDecodeBase64Url(parts[0], out var headerBytes) ||
            !TryDecodeBase64Url(parts[1], out var payloadBytes) ||
            !TryDecodeBase64Url(parts[2], out var signature))
        {
            return false;
        }

        try
        {
            using var header = JsonDocument.Parse(headerBytes);
            if (!header.RootElement.TryGetProperty("alg", out var algorithm) ||
                algorithm.ValueKind != JsonValueKind.String ||
                algorithm.GetString() != "HS256")
            {
                return false;
            }

            var input = $"{parts[0]}.{parts[1]}";
            var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.ASCII.GetBytes(input));
            if (!CryptographicOperations.FixedTimeEquals(expected, signature))
            {
                return false;
            }

            using var body = JsonDocument.Parse(payloadBytes);
            payload = body.RootElement.TryGetProperty("payload", out var nested)
                ? nested.Clone()
                : body.RootElement.Clone();
            return payload.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string Base64Url(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool TryDecodeBase64Url(string value, out byte[] bytes)
    {
        bytes = Array.Empty<byte>();
        try
        {
            var base64 = value.Replace('-', '+').Replace('_', '/');
            base64 += new string('=', (4 - base64.Length % 4) % 4);
            bytes = Convert.FromBase64String(base64);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return leftBytes.Length == rightBytes.Length && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                var now = DateTimeOffset.UtcNow;
                foreach (var item in sessions)
                {
                    if (item.Value.ExpiresAt <= now)
                    {
                        sessions.TryRemove(item.Key, out _);
                    }
                }
                foreach (var item in drafts)
                {
                    if (item.Value.ExpiresAt <= now)
                    {
                        drafts.TryRemove(item.Key, out _);
                    }
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    public override void Dispose()
    {
        httpClient.Dispose();
        base.Dispose();
    }
}
