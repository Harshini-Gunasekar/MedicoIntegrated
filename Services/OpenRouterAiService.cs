using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace Booking.Services
{
    public class OpenRouterAiService
    {
        private readonly IHttpClientFactory _clientFactory;
        private readonly IConfiguration _config;

        public OpenRouterAiService(IHttpClientFactory clientFactory, IConfiguration config)
        {
            _clientFactory = clientFactory;
            _config = config;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_config["GoogleAI_key"]) ||
            !string.IsNullOrWhiteSpace(_config["OpenRouter:ApiKey"]);

        public async Task<string?> GenerateMedicalJsonAsync(string prompt, string? audioBase64 = null, string audioFormat = "webm")
        {
            var googleKey = _config["GoogleAI_key"];
            if (!string.IsNullOrWhiteSpace(googleKey))
            {
                var googleModel = _config["GoogleAI_Model"];
                if (string.IsNullOrWhiteSpace(googleModel)) googleModel = "gemini-3.5-flash-lite";

                if (!string.IsNullOrWhiteSpace(audioBase64))
                {
                    var gAudio = await SendGoogleGeminiRequestAsync(googleKey, googleModel, prompt, audioBase64, $"audio/{audioFormat}");
                    if (!string.IsNullOrWhiteSpace(gAudio))
                        return gAudio;
                }

                var gText = await SendGoogleGeminiRequestAsync(googleKey, googleModel, prompt, null, null);
                if (!string.IsNullOrWhiteSpace(gText))
                    return gText;
            }

            var apiKey = _config["OpenRouter:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey)) return null;

            var model = _config["OpenRouter:Model"];
            if (string.IsNullOrWhiteSpace(model)) model = "openrouter/free";

            // Try audio + prompt first if audio is available; fall back to text-only if audio format is rejected
            if (!string.IsNullOrWhiteSpace(audioBase64))
            {
                var audioResult = await SendChatRequestAsync(apiKey, model, prompt, audioBase64, audioFormat);
                if (!string.IsNullOrWhiteSpace(audioResult))
                    return audioResult;
            }

            return await SendChatRequestAsync(apiKey, model, prompt, null, audioFormat);
        }

        private async Task<string?> SendGoogleGeminiRequestAsync(string apiKey, string model, string prompt, string? audioBase64, string? mimeType)
        {
            try
            {
                var client = _clientFactory.CreateClient("OpenRouter");
                var parts = new List<object> { new { text = prompt } };
                if (!string.IsNullOrWhiteSpace(audioBase64) && !string.IsNullOrWhiteSpace(mimeType))
                {
                    parts.Add(new
                    {
                        inline_data = new
                        {
                            mime_type = mimeType,
                            data = audioBase64
                        }
                    });
                }

                var payload = new
                {
                    contents = new[]
                    {
                        new { parts }
                    },
                    generationConfig = new
                    {
                        temperature = 0.1,
                        responseMimeType = "application/json"
                    }
                };

                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent?key={Uri.EscapeDataString(apiKey)}";
                var json = JsonSerializer.Serialize(payload);
                using var req = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };

                using var res = await client.SendAsync(req);
                if (!res.IsSuccessStatusCode)
                {
                    var errBody = await res.Content.ReadAsStringAsync();
                    Console.WriteLine($"[GoogleAI] HTTP {(int)res.StatusCode}: {errBody}");
                    return null;
                }

                var body = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("candidates", out var candidates) &&
                    candidates.ValueKind == JsonValueKind.Array &&
                    candidates.GetArrayLength() > 0)
                {
                    var content = candidates[0].GetProperty("content");
                    if (content.TryGetProperty("parts", out var respParts) &&
                        respParts.ValueKind == JsonValueKind.Array &&
                        respParts.GetArrayLength() > 0 &&
                        respParts[0].TryGetProperty("text", out var textProp) &&
                        textProp.ValueKind == JsonValueKind.String)
                    {
                        return textProp.GetString();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GoogleAI] Error: {ex.Message}");
            }

            return null;
        }

        private async Task<string?> SendChatRequestAsync(string apiKey, string model, string prompt, string? audioBase64, string audioFormat)
        {
            try
            {
                var client = _clientFactory.CreateClient("OpenRouter");
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

                object userContent = string.IsNullOrWhiteSpace(audioBase64)
                    ? prompt
                    : new object[]
                    {
                        new { type = "text", text = prompt },
                        new
                        {
                            type = "input_audio",
                            input_audio = new
                            {
                                data = audioBase64,
                                format = audioFormat
                            }
                        }
                    };

                var payload = new
                {
                    model,
                    temperature = 0.1,
                    messages = new object[]
                    {
                        new
                        {
                            role = "system",
                            content = "You are an expert clinical medical scribe for an Indian General Physician clinic. Return ONLY valid JSON with no markdown fences."
                        },
                        new
                        {
                            role = "user",
                            content = userContent
                        }
                    }
                };

                var json = JsonSerializer.Serialize(payload);
                using var req = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };
                req.Headers.TryAddWithoutValidation("HTTP-Referer", "https://localhost:7002");
                req.Headers.TryAddWithoutValidation("X-Title", "Medico Consultation");

                using var res = await client.SendAsync(req);
                if (!res.IsSuccessStatusCode)
                {
                    var errBody = await res.Content.ReadAsStringAsync();
                    Console.WriteLine($"[OpenRouterAiService] HTTP {(int)res.StatusCode}: {errBody}");
                    return null;
                }

                var body = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("choices", out var choices) &&
                    choices.ValueKind == JsonValueKind.Array &&
                    choices.GetArrayLength() > 0)
                {
                    var msg = choices[0].GetProperty("message");
                    if (msg.TryGetProperty("content", out var contentProp) && contentProp.ValueKind == JsonValueKind.String)
                    {
                        return contentProp.GetString();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[OpenRouterAiService] Error: {ex.Message}");
            }

            return null;
        }
    }
}
