using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using medico_backend.Model;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using SharedComponents.Rcl.Services;

namespace Booking.Services
{
    /// <summary>
    /// Client service for Medical Certificate Category Master endpoints.
    /// Sends tenant_code in the request header on all calls.
    /// </summary>
    public class MedicalCategoryMasterService
    {
        private readonly IHttpClientFactory _clientFactory;
        private readonly TenantSessionState _tenantState;
        private readonly ProtectedLocalStorage _sessionStorage;

        public MedicalCategoryMasterService(
            IHttpClientFactory clientFactory,
            TenantSessionState tenantState,
            ProtectedLocalStorage sessionStorage)
        {
            _clientFactory = clientFactory;
            _tenantState = tenantState;
            _sessionStorage = sessionStorage;
        }

        private async Task<(string TenantCode, string AuthToken)> ResolveSessionHeadersAsync(string? explicitTenantCode = null)
        {
            var tenantCode = !string.IsNullOrWhiteSpace(explicitTenantCode)
                ? explicitTenantCode.Trim()
                : _tenantState.TenantCode?.Trim() ?? string.Empty;

            var authToken = _tenantState.AuthToken?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(tenantCode))
            {
                try
                {
                    var storedTenant = await _sessionStorage.GetAsync<string>("tenant_code");
                    if (storedTenant.Success && !string.IsNullOrWhiteSpace(storedTenant.Value))
                    {
                        tenantCode = storedTenant.Value.Trim();
                    }
                }
                catch
                {
                    // Session storage unavailable during prerendering
                }
            }

            if (string.IsNullOrWhiteSpace(authToken))
            {
                try
                {
                    var storedToken = await _sessionStorage.GetAsync<string>("authToken");
                    if (storedToken.Success && !string.IsNullOrWhiteSpace(storedToken.Value))
                    {
                        authToken = storedToken.Value.Trim();
                    }
                }
                catch
                {
                    // Session storage unavailable during prerendering
                }
            }

            return (tenantCode, authToken);
        }

        private async Task<HttpResponseMessage> SendAsync(
            HttpMethod method,
            string url,
            object? body = null,
            string? explicitTenantCode = null)
        {
            var client = _clientFactory.CreateClient("MedicoAPI");
            var (tenantCode, authToken) = await ResolveSessionHeadersAsync(explicitTenantCode);

            using var request = new HttpRequestMessage(method, url);
            if (!string.IsNullOrWhiteSpace(tenantCode))
            {
                request.Headers.Remove("tenant_code");
                request.Headers.Add("tenant_code", tenantCode);
            }

            if (!string.IsNullOrWhiteSpace(authToken) && !request.Headers.Contains("Authorization"))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
            }

            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            return await client.SendAsync(request);
        }

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private static bool TryGetDataElement(JsonElement root, out JsonElement dataElement)
        {
            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("data", out dataElement) || root.TryGetProperty("Data", out dataElement))
                {
                    return dataElement.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined;
                }
            }

            dataElement = root;
            return true;
        }

        public async Task<List<MedicalCategoryMasterModel>> GetCategoriesAsync(string? tenantCode = null)
        {
            var response = await SendAsync(HttpMethod.Get, "api/MedicalCertificate/category/get", explicitTenantCode: tenantCode);
            if (!response.IsSuccessStatusCode)
            {
                return new List<MedicalCategoryMasterModel>();
            }

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<MedicalCategoryMasterModel>();
            }

            using var doc = JsonDocument.Parse(json);
            if (!TryGetDataElement(doc.RootElement, out var dataElement) || dataElement.ValueKind != JsonValueKind.Array)
            {
                return new List<MedicalCategoryMasterModel>();
            }

            return JsonSerializer.Deserialize<List<MedicalCategoryMasterModel>>(dataElement.GetRawText(), JsonOptions)
                ?? new List<MedicalCategoryMasterModel>();
        }

        public async Task<MedicalCategoryMasterModel?> GetCategoryByIdAsync(int id, string? tenantCode = null)
        {
            var response = await SendAsync(HttpMethod.Get, $"api/MedicalCertificate/category/get-by-id/{id}", explicitTenantCode: tenantCode);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            using var doc = JsonDocument.Parse(json);
            if (!TryGetDataElement(doc.RootElement, out var dataElement))
            {
                return null;
            }

            if (dataElement.ValueKind == JsonValueKind.Array)
            {
                var list = JsonSerializer.Deserialize<List<MedicalCategoryMasterModel>>(dataElement.GetRawText(), JsonOptions);
                return list?.FirstOrDefault();
            }

            if (dataElement.ValueKind == JsonValueKind.Object)
            {
                return JsonSerializer.Deserialize<MedicalCategoryMasterModel>(dataElement.GetRawText(), JsonOptions);
            }

            return null;
        }

        public async Task<bool> InsertCategoryAsync(string categoryName, int userCode, string? tenantCode = null)
        {
            var payload = new
            {
                category_name = categoryName,
                usercode = userCode
            };

            var response = await SendAsync(HttpMethod.Post, "api/MedicalCertificate/category/insert", payload, tenantCode);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateCategoryAsync(MedicalCategoryMasterModel category, string? tenantCode = null)
        {
            var response = await SendAsync(HttpMethod.Post, "api/MedicalCertificate/category/update", category, tenantCode);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteCategoryAsync(int id, string? tenantCode = null)
        {
            var response = await SendAsync(HttpMethod.Get, $"api/MedicalCertificate/category/delete/{id}", explicitTenantCode: tenantCode);
            return response.IsSuccessStatusCode;
        }
    }
}
