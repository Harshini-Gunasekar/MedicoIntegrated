using Booking.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Booking.Services;
using Booking.Handlers;
using Booking.Models;

var builder = WebApplication.CreateBuilder(args);

// Load Active Environment Settings (Test / Live) from appsettings.json
var selectedEnv = builder.Configuration["Environment"] ?? builder.Configuration["ActiveEnvironment"] ?? "Test";
var envSection = builder.Configuration.GetSection("Environments").GetChildren()
    .FirstOrDefault(c => string.Equals(c.Key, selectedEnv, StringComparison.OrdinalIgnoreCase));

if (envSection != null)
{
    var envDict = new Dictionary<string, string?>();
    foreach (var child in envSection.GetChildren())
    {
        envDict[child.Key] = child.Value;
    }

    if (!string.IsNullOrEmpty(envSection["ApiBaseUrl"]))
    {
        envDict["ApiSettings:MedicoApiUrl"] = envSection["ApiBaseUrl"];
        envDict["MedicoAi:ApiBaseUrl"] = envSection["ApiBaseUrl"];
    }

    builder.Configuration.AddInMemoryCollection(envDict);
}

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DetailedErrors = true;
        options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(60);
        options.DisconnectedCircuitMaxRetained = 2000;
    })
    .AddHubOptions(options =>
    {
        options.MaximumReceiveMessageSize = 10 * 1024 * 1024;
        options.ClientTimeoutInterval = TimeSpan.FromMinutes(2);
        options.KeepAliveInterval = TimeSpan.FromSeconds(10);
        options.HandshakeTimeout = TimeSpan.FromSeconds(30);
    });

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<JwtAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthenticationStateProvider>());

builder.Services.AddScoped<TenantHeaderHandler>();
builder.Services.AddScoped<UniIdentityRouteHandler>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddHttpClient("DoctorApi", client => 
{
    var baseUrl = builder.Configuration["ApiBaseUrl"];
    if (string.IsNullOrEmpty(baseUrl)) throw new InvalidOperationException("ApiBaseUrl is not configured in appsettings.json");
    client.BaseAddress = new Uri(baseUrl);
})
.AddHttpMessageHandler<TenantHeaderHandler>()
.AddHttpMessageHandler<UniIdentityRouteHandler>();

builder.Services.AddHttpClient("LabCareUrl", client => 
{
    var baseUrl = builder.Configuration["LabCareUrl"];
    if (string.IsNullOrEmpty(baseUrl)) throw new InvalidOperationException("LabCareUrl is not configured in appsettings.json");
    client.BaseAddress = new Uri(baseUrl);
})
.AddHttpMessageHandler<TenantHeaderHandler>();

builder.Services.AddHttpClient("LabCareApi", client => 
{
    var baseUrl = builder.Configuration["LabCareUrl"];
    if (string.IsNullOrEmpty(baseUrl)) throw new InvalidOperationException("LabCareUrl is not configured in appsettings.json");
    client.BaseAddress = new Uri(baseUrl);
})
.AddHttpMessageHandler<TenantHeaderHandler>();

builder.Services.AddHttpClient("RidoUrl", client => 
{
    var baseUrl = builder.Configuration["RidoUrl"];
    if (string.IsNullOrEmpty(baseUrl)) throw new InvalidOperationException("RidoUrl is not configured in appsettings.json");
    client.BaseAddress = new Uri(baseUrl);
});

builder.Services.AddHttpClient("UserRightUrl", client => 
{
    var baseUrl = builder.Configuration["UserRightUrl"];
    if (string.IsNullOrEmpty(baseUrl)) throw new InvalidOperationException("UserRightUrl is not configured in appsettings.json");
    client.BaseAddress = new Uri(baseUrl);
});

builder.Services.AddHttpClient("InventoryApi", client => 
{
    var baseUrl = builder.Configuration["ApiBaseUrl"];
    if (string.IsNullOrEmpty(baseUrl)) throw new InvalidOperationException("ApiBaseUrl is not configured in appsettings.json");
    if (!baseUrl.EndsWith("/"))
    {
        baseUrl += "/";
    }
    client.BaseAddress = new Uri(baseUrl + "api/");
})
.AddHttpMessageHandler<TenantHeaderHandler>()
.AddHttpMessageHandler<UniIdentityRouteHandler>();

builder.Services.AddHttpClient("Medico", client => 
{
    var baseUrl = builder.Configuration["ApiBaseUrl"];
    if (string.IsNullOrEmpty(baseUrl)) throw new InvalidOperationException("ApiBaseUrl is not configured in appsettings.json");
    if (!baseUrl.EndsWith("/")) baseUrl += "/";
    client.BaseAddress = new Uri(baseUrl);
})
.AddHttpMessageHandler<TenantHeaderHandler>()
.AddHttpMessageHandler<UniIdentityRouteHandler>();

builder.Services.AddHttpClient("MedicoAPI", client => 
{
    var baseUrl = builder.Configuration["ApiBaseUrl"];
    if (string.IsNullOrEmpty(baseUrl)) throw new InvalidOperationException("ApiBaseUrl is not configured in appsettings.json");
    if (!baseUrl.EndsWith("/")) baseUrl += "/";
    client.BaseAddress = new Uri(baseUrl);
})
.AddHttpMessageHandler<TenantHeaderHandler>()
.AddHttpMessageHandler<UniIdentityRouteHandler>();

builder.Services.AddScoped(sp => 
{
    var tenantHandler = sp.GetRequiredService<TenantHeaderHandler>();
    var routeHandler = sp.GetRequiredService<UniIdentityRouteHandler>();
    
    var httpClientHandler = new HttpClientHandler();
    routeHandler.InnerHandler = httpClientHandler;
    tenantHandler.InnerHandler = routeHandler;
    
    var client = new HttpClient(tenantHandler, disposeHandler: false);
    var baseUrl = builder.Configuration["ApiBaseUrl"];
    if (string.IsNullOrEmpty(baseUrl)) throw new InvalidOperationException("ApiBaseUrl is not configured in appsettings.json");
    client.BaseAddress = new Uri(baseUrl);
    return client;
});
builder.Services.AddScoped<Booking.Services.DoctorService>();
builder.Services.AddScoped<Booking.Services.DoctorProfileService>();
builder.Services.AddScoped<Booking.Services.LabResultService>();
builder.Services.AddScoped<Booking.Services.SlotService>();
builder.Services.AddScoped<Booking.Services.OpChargeSlabService>();
builder.Services.AddScoped<Booking.Services.DoctorAppointmentSlotTypeService>();
builder.Services.AddScoped<Booking.Services.DoctorTypeMasterService>();
builder.Services.AddScoped<Booking.Services.DoctorSpecialtyMasterService>();
builder.Services.AddScoped<Booking.Services.OpCaseSheetMasterService>();
builder.Services.AddScoped<Booking.Services.DoctorGroupMasterService>();
builder.Services.AddScoped<Booking.Services.ReimbursementCompanyMasterService>();
builder.Services.AddScoped<Booking.Services.ReportMethodService>();
builder.Services.AddScoped<Booking.Services.UomMasterService>();
builder.Services.AddScoped<Booking.Services.GroupMasterService>();
builder.Services.AddScoped<Booking.Services.PaymodeMasterService>();
builder.Services.AddScoped<Booking.Services.SampleMasterService>();
builder.Services.AddScoped<Booking.Services.TestTypeMasterService>();
builder.Services.AddScoped<Booking.Services.TestMasterService>();
builder.Services.AddScoped<Booking.Services.ToastService>();
builder.Services.AddScoped<Booking.Services.NotificationService>();
builder.Services.AddScoped<Booking.Services.AppointmentBookingService>();
builder.Services.AddScoped<Booking.Services.CaseSheetService>();
builder.Services.AddScoped<Booking.Services.VitalsService>();
builder.Services.AddScoped<Booking.Services.HmsBillingService>();
builder.Services.AddScoped<Booking.Services.HmsEstimateService>();
builder.Services.AddScoped<Booking.Services.BillingStateService>();
builder.Services.AddScoped<Booking.Services.WalkinStateService>();
builder.Services.AddScoped<Booking.Services.HmsDueCollectionService>();
builder.Services.AddScoped<Booking.Services.PharmacyDueCollectionService>();
builder.Services.AddScoped<Booking.Services.CounterMasterService>();
builder.Services.AddScoped<Booking.Services.FeetypeService>();
builder.Services.AddScoped<Booking.Services.TestFeeService>();
builder.Services.AddScoped<Booking.Services.AreaMasterService>();
builder.Services.AddScoped<Booking.Services.CountryMasterService>();
builder.Services.AddScoped<Booking.Services.StateMasterService>();
builder.Services.AddScoped<Booking.Services.CityMasterService>();
builder.Services.AddScoped<Booking.Services.OpStatusMasterService>();
builder.Services.AddScoped<Booking.Services.PrefixMasterService>();
builder.Services.AddScoped<Booking.Services.MasterTenantServices>();
builder.Services.AddScoped<SharedComponents.Rcl.Services.NotificationService>();
builder.Services.AddScoped<SharedComponents.Rcl.Services.TenantSessionState>();
builder.Services.AddScoped<Booking.Services.RoomTypeMasterService>();
builder.Services.AddScoped<Booking.Services.WardMasterService>();
builder.Services.AddScoped<Booking.Services.BedMasterService>();
builder.Services.AddScoped<Booking.Services.BedTransferService>();
builder.Services.AddScoped<Booking.Services.BedStatusService>();
builder.Services.AddScoped<Booking.Services.NurseMasterService>();
builder.Services.AddScoped<Booking.Services.NurseNotesMasterService>();
builder.Services.AddScoped<Booking.Services.BlockMasterService>();
builder.Services.AddScoped<Booking.Services.MedicalCategoryMasterService>();
builder.Services.AddScoped<Booking.Services.IpRegistrationService>();
builder.Services.AddScoped<Booking.Services.DischargeSummaryService>();
builder.Services.AddScoped<Booking.Services.NurseNotesService>();
builder.Services.AddScoped<Booking.Services.LabSettingService>();
builder.Services.AddScoped<Booking.Services.FloorMasterService>();
builder.Services.AddScoped<Booking.Services.OGScreenService>();
builder.Services.AddScoped<Booking.Services.DashboardService>();
builder.Services.AddScoped<Booking.Services.ReportService>();
builder.Services.AddScoped<Booking.Services.AppointmentPreBookingService>();
builder.Services.AddScoped<Booking.Services.DoctorCurrentStatusService>();
builder.Services.AddScoped<Booking.Services.OtService>();
builder.Services.AddScoped<Booking.Services.RoleMasterService>();
builder.Services.AddScoped<MedicoAi.Services.UserSessionState>();
builder.Services.AddScoped<MedicoAi.Services.MedicoApiService>();
builder.Services.AddScoped<MedicoAi.Services.VitalsSignalRService>();
builder.Services.AddScoped<MedicoAi.Services.OllamaAiService>();
builder.Services.AddHttpClient("OpenRouter", client =>
{
    client.BaseAddress = new Uri("https://openrouter.ai/api/v1/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddScoped<Booking.Services.OpenRouterAiService>();
builder.Services.AddSingleton<Booking.Services.NetworkInfoService>();
builder.Services.AddScoped<LabCare.Services.TestService>(sp =>
{
    var client = sp.GetRequiredService<IHttpClientFactory>().CreateClient("DoctorApi");
    var session = sp.GetRequiredService<SharedComponents.Rcl.Services.TenantSessionState>();
    return new LabCare.Services.TestService(client, session);
});
builder.Services.AddScoped<LabCare.Services.GroupService>(sp =>
{
    var client = sp.GetRequiredService<IHttpClientFactory>().CreateClient("LabCareUrl");
    var session = sp.GetRequiredService<SharedComponents.Rcl.Services.TenantSessionState>();
    return new LabCare.Services.GroupService(client, session);
});
builder.Services.AddScoped<LabCare.Services.UserService>(sp =>
{
    var client = sp.GetRequiredService<IHttpClientFactory>().CreateClient("LabCareUrl");
    var session = sp.GetRequiredService<SharedComponents.Rcl.Services.TenantSessionState>();
    return new LabCare.Services.UserService(client, session);
});

// Register Health Check and Multi-API dependencies
builder.Services.AddControllers();
builder.Services.AddSingleton<Booking.Services.OfficeBridge>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Booking.Services.OfficeBridge>());
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var baseUrl = config["ApiBaseUrl"] ?? config["BaseUrl"] ?? "";
    var uniIdentityUrl = config["RidoUrl"] ?? config["UniIdentityBaseUrl"] ?? "";
    var ridoUrl = config["UserRightUrl"] ?? config["RidoBaseUrl"] ?? uniIdentityUrl;
    var labCareUrl = config["LabCareUrl"] ?? "";
    var barcodeUrl = config["BarcodeApiUrl"] ?? "";
    var medicoUrl = config["MedicoApiUrl"] ?? baseUrl;

    return new HealthAppSettings
    {
        BaseUrl = baseUrl,
        ApiBaseUrl = baseUrl,
        UniIdentityBaseUrl = uniIdentityUrl,
        RidoBaseUrl = ridoUrl,
        UserRightUrl = config["UserRightUrl"] ?? ridoUrl,
        LabCareUrl = labCareUrl,
        BarcodeApiUrl = barcodeUrl,
        MedicoApiUrl = medicoUrl,
        App = "Medico Web"
    };
});
builder.Services.AddScoped<HealthService>();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();
app.MapControllers();
app.MapGet("/office/document/{id:guid}/{signature}/{title}", (
    Guid id,
    string signature,
    string title,
    Booking.Services.OfficeBridge bridge) => bridge.ServeDocument(id, signature, title));
app.MapPost("/office/callback/{id:guid}", (
    Guid id,
    HttpRequest request,
    Booking.Services.OfficeBridge bridge,
    CancellationToken cancellationToken) => bridge.HandleCallbackAsync(id, request, cancellationToken));
app.MapPost("/api/voice/parse", async (HttpRequest request, Booking.Services.OpenRouterAiService openRouter) =>
{
    if (!openRouter.IsConfigured) return Results.Ok(new { ok = false, json = (string?)null });
    var form = await request.ReadFormAsync();
    var transcript = form["transcript"].ToString();
    string? audioBase64 = null;
    var file = form.Files.GetFile("audio");
    if (file != null && file.Length > 0 && file.Length <= 15 * 1024 * 1024)
    {
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        audioBase64 = Convert.ToBase64String(ms.ToArray());
    }

    var prompt = Booking.Components.Pages.Consultation.ConsultationSpeechParser.BuildMedicalPrompt(transcript, !string.IsNullOrWhiteSpace(audioBase64));
    var json = await openRouter.GenerateMedicalJsonAsync(prompt, audioBase64, "webm");
    return Results.Ok(new { ok = !string.IsNullOrWhiteSpace(json), json });
}).DisableAntiforgery();
app.MapMethods("/health/ping", new[] { "GET", "HEAD" }, () => Results.NoContent());
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
