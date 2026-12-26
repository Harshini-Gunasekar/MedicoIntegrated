using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Booking.Models;
using medico_backend.Model;

using SharedComponents.Rcl.Services;

namespace Booking.Services
{
    public class CaseSheetService
    {
        private readonly HttpClient _http;
        private readonly IHttpClientFactory? _clientFactory;
        private readonly TenantSessionState? _session;

        private static readonly TimeSpan PharmacyCacheTtl = TimeSpan.FromMinutes(5);
        private static readonly ConcurrentDictionary<string, (DateTime ExpiresAt, List<item_master> Data)> _itemsCache = new(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, (DateTime ExpiresAt, List<stock_master> Data)> _stocksCache = new(StringComparer.OrdinalIgnoreCase);

        public CaseSheetService(HttpClient http, IHttpClientFactory? clientFactory = null, TenantSessionState? session = null)
        {
            _http = http;
            _clientFactory = clientFactory;
            _session = session;
        }

        private HttpClient GetClient(string? tenantCode = null)
        {
            var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
            if (_clientFactory != null)
            {
                var client = _clientFactory.CreateClient("DoctorApi");
                client.DefaultRequestHeaders.Remove("tenantcode");
                client.DefaultRequestHeaders.Remove("tenant_code");
                client.DefaultRequestHeaders.Remove("tenant-code");
                if (!string.IsNullOrEmpty(effectiveTenant))
                {
                    client.DefaultRequestHeaders.Add("tenantcode", effectiveTenant);
                    client.DefaultRequestHeaders.Add("tenant_code", effectiveTenant);
                    client.DefaultRequestHeaders.Add("tenant-code", effectiveTenant);
                }
                if (!string.IsNullOrEmpty(_session?.AuthToken))
                {
                    client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _session.AuthToken);
                }
                return client;
            }
            return _http;
        }

        public async Task<string> SaveCaseSheetAsync(SaveCaseSheetRequest request)
        {
            var originalFollowUpDate = request.followup_date;
            try
            {
                if (request.followup_date.HasValue)
                {
                    var istZone = GetIstTimeZone();
                    var istTime = DateTime.SpecifyKind(request.followup_date.Value, DateTimeKind.Unspecified);
                    request.followup_date = TimeZoneInfo.ConvertTimeToUtc(istTime, istZone);
                }

                var jsonOptions = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(request, jsonOptions);
                Console.WriteLine("--- SAVE CASE SHEET PAYLOAD ---");
                Console.WriteLine(jsonPayload);
                Console.WriteLine("-------------------------------");

                var client = GetClient();
                var response = await client.PostAsJsonAsync("api/CaseSheet/save", request);
                var rawResponse = await response.Content.ReadAsStringAsync();

                Console.WriteLine("--- SAVE CASE SHEET RESPONSE ---");
                Console.WriteLine($"Status: {(int)response.StatusCode} | {rawResponse}");
                Console.WriteLine("--------------------------------");

                if (!response.IsSuccessStatusCode)
                {
                    return $"Error|HTTP {(int)response.StatusCode}: {rawResponse}";
                }

                return string.IsNullOrWhiteSpace(rawResponse) ? "OK" : rawResponse;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving case sheet: {ex.Message}");
                return $"Error|{ex.Message}";
            }
            finally
            {
                request.followup_date = originalFollowUpDate;
            }
        }

        public async Task<bool> FinalizeCaseSheetAsync(FinalizeCaseSheetRequest request)
        {
            try
            {
                var jsonOptions = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(request, jsonOptions);
                Console.WriteLine("--- FINALIZE CASE SHEET PAYLOAD ---");
                Console.WriteLine(jsonPayload);
                Console.WriteLine("------------------------------------");

                var client = GetClient();
                var response = await client.PostAsJsonAsync("api/CaseSheet/finalize", request);
                var rawResponse = await response.Content.ReadAsStringAsync();

                Console.WriteLine("--- FINALIZE CASE SHEET RESPONSE ---");
                Console.WriteLine($"Status: {(int)response.StatusCode} | {rawResponse}");
                Console.WriteLine("-------------------------------------");

                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error finalizing case sheet: {ex.Message}");
                return false;
            }
        }

        public async Task<CaseSheetViewModel?> GetCaseSheetByVisitAsync(Guid? opId = null, Guid? ipId = null)
        {
            try
            {
                return await GetCaseSheetByVisitStrictAsync(opId, ipId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting case sheet by visit: {ex.Message}");
                return null;
            }
        }

        public async Task<CaseSheetViewModel?> GetClinicalSummaryByOpAsync(Guid opId)
        {
            if (opId == Guid.Empty)
            {
                throw new ArgumentException("A valid OP ID is required to load the clinical summary.", nameof(opId));
            }

            var response = await GetClient().GetAsync(
                $"api/CaseSheet/clinical-summary?op_id={Uri.EscapeDataString(opId.ToString())}");
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();

            var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var vm = await response.Content.ReadFromJsonAsync<CaseSheetViewModel>(options);
            if (vm != null)
            {
                AdjustViewModelDatesToIst(vm);
            }
            return vm;
        }

        public async Task<CaseSheetViewModel?> GetCaseSheetByVisitStrictAsync(Guid? opId = null, Guid? ipId = null)
        {
            var queryParams = new List<string>();
            if (ipId.HasValue && ipId.Value != Guid.Empty)
            {
                queryParams.Add($"ip_id={ipId.Value}");
            }
            else if (opId.HasValue && opId.Value != Guid.Empty)
            {
                queryParams.Add($"op_id={opId.Value}");
            }

            var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";
            var response = await _http.GetAsync($"api/CaseSheet/by-visit{queryString}");
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();

            var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var vm = await response.Content.ReadFromJsonAsync<CaseSheetViewModel>(options);
            if (vm != null)
            {
                AdjustViewModelDatesToIst(vm);
            }
            return vm;
        }

        public async Task<CaseSheetPrescriptionViewModel?> GetPrescriptionByVisitAsync(Guid? opId = null, Guid? ipId = null)
        {
            try
            {
                var queryParams = new List<string>();
                if (ipId.HasValue && ipId.Value != Guid.Empty)
                {
                    queryParams.Add($"ip_id={ipId.Value}");
                }
                else if (opId.HasValue && opId.Value != Guid.Empty)
                {
                    queryParams.Add($"op_id={opId.Value}");
                }

                var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";
                var url = $"api/CaseSheet/prescription{queryString}";
                var response = await _http.GetAsync(url);
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return null;
                }
                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<CaseSheetPrescriptionViewModel>();
                if (result != null)
                {
                    AdjustPrescriptionDatesToIst(result);
                }
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting prescription by visit: {ex.Message}");
                return null;
            }
        }

        public async Task<CaseSheetInvestigationViewModel?> GetInvestigationByVisitAsync(Guid? opId = null, Guid? ipId = null)
        {
            try
            {
                var queryParams = new List<string>();
                if (ipId.HasValue && ipId.Value != Guid.Empty)
                {
                    queryParams.Add($"ip_id={ipId.Value}");
                }
                else if (opId.HasValue && opId.Value != Guid.Empty)
                {
                    queryParams.Add($"op_id={opId.Value}");
                }
                else
                {
                    return null;
                }

                var url = $"api/CaseSheet/investigation?{string.Join("&", queryParams)}";
                var response = await _http.GetAsync(url);
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return null;
                }
                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<CaseSheetInvestigationViewModel>();
                AdjustInvestigationDatesToIst(result);
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting investigation by visit: {ex.Message}");
                return null;
            }
        }

        public async Task<List<CaseSheetPrescriptionViewModel>> GetAllPrescriptionsByVisitAsync(Guid? opId = null, Guid? ipId = null)
        {
            var list = new List<CaseSheetPrescriptionViewModel>();
            try
            {
                var queryParams = new List<string>();
                if (ipId.HasValue && ipId.Value != Guid.Empty)
                {
                    queryParams.Add($"ip_id={ipId.Value}");
                }
                else if (opId.HasValue && opId.Value != Guid.Empty)
                {
                    queryParams.Add($"op_id={opId.Value}");
                }

                var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";

                // 1. Check if dedicated all-prescriptions endpoint is supported
                try
                {
                    var allResponse = await _http.GetAsync($"api/CaseSheet/prescription/all{queryString}");
                    if (allResponse.IsSuccessStatusCode)
                    {
                        var allItems = await allResponse.Content.ReadFromJsonAsync<List<CaseSheetPrescriptionViewModel>>();
                        if (allItems != null && allItems.Count > 0)
                        {
                            foreach (var it in allItems) AdjustPrescriptionDatesToIst(it);
                            return allItems;
                        }
                    }
                }
                catch
                {
                    // Ignore and fallback
                }

                // 2. Fallback to single prescription endpoint
                var single = await GetPrescriptionByVisitAsync(opId, ipId);
                if (single != null && (!string.IsNullOrEmpty(single.pr_code) || (single.items != null && single.items.Any())))
                {
                    list.Add(single);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting all prescriptions: {ex.Message}");
            }
            return list;
        }

        public async Task<LastVisitPrescriptionViewModel?> GetLastVisitPrescriptionAsync(decimal custId, Guid? excludeOpId = null, string? tenantCode = null)
        {
            try
            {
                var client = GetClient(tenantCode);
                var url = $"api/CaseSheet/prescription/last-visit?custid={custId}";
                if (excludeOpId.HasValue && excludeOpId.Value != Guid.Empty)
                {
                    url += $"&exclude_op_id={excludeOpId.Value}";
                }

                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                if (!string.IsNullOrWhiteSpace(effectiveTenant))
                {
                    request.Headers.Remove("tenant_code");
                    request.Headers.Add("tenant_code", effectiveTenant);
                }

                var response = await client.SendAsync(request);
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return null;
                }
                response.EnsureSuccessStatusCode();

                var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var vm = await response.Content.ReadFromJsonAsync<LastVisitPrescriptionViewModel>(options);
                if (vm != null)
                {
                    if (vm.visit_date.HasValue)
                        vm.visit_date = ConvertToIst(vm.visit_date.Value);

                    if (vm.prescription_list != null)
                    {
                        foreach (var rx in vm.prescription_list)
                        {
                            AdjustPrescriptionDatesToIst(rx);
                        }
                    }
                }
                return vm;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting last visit prescription: {ex.Message}");
                return null;
            }
        }

        public async Task<List<CaseSheetViewModel>> GetPatientHistoryAsync(decimal custid, int pageNo = 1, int pageSize = 10)
        {
            try
            {
                // The history endpoint might return a list of view models directly or a paginated wrapper.
                // We'll attempt to deserialize as a list, and if that fails, try a paginated wrapper or return empty.
                var response = await _http.GetAsync($"api/CaseSheet/history?custid={custid}&pageNo={pageNo}&pageSize={pageSize}");
                if (response.IsSuccessStatusCode)
                {
                    try
                    {
                        var list = await response.Content.ReadFromJsonAsync<List<CaseSheetViewModel>>();
                        if (list != null)
                        {
                            foreach (var item in list)
                            {
                                AdjustViewModelDatesToIst(item);
                            }
                        }
                        return list ?? new List<CaseSheetViewModel>();
                    }
                    catch
                    {
                        // Fallback in case of wrapper
                        var wrapper = await response.Content.ReadFromJsonAsync<HistoryResponseWrapper>();
                        var wrapperItems = wrapper?.items ?? wrapper?.value ?? wrapper?.data;
                        if (wrapperItems != null)
                        {
                            foreach (var item in wrapperItems)
                            {
                                AdjustViewModelDatesToIst(item);
                            }
                        }
                        return wrapperItems ?? new List<CaseSheetViewModel>();
                    }
                }
                return new List<CaseSheetViewModel>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting patient history: {ex.Message}");
                return new List<CaseSheetViewModel>();
            }
        }

        public async Task<List<IcdSearchResult>> SearchIcd10Async(string query, int limit = 10)
        {
            try
            {
                var response = await _http.GetFromJsonAsync<List<IcdSearchResult>>($"api/CaseSheet/icd-search?query={Uri.EscapeDataString(query)}&limit={limit}");
                return response ?? new List<IcdSearchResult>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error searching ICD-10 codes: {ex.Message}");
                return new List<IcdSearchResult>();
            }
        }

        public async Task<List<IcdItem>> GetAllIcd10Async()
        {
            try
            {
                var response = await _http.GetFromJsonAsync<List<IcdItem>>("api/CaseSheet/getall");
                return response ?? new List<IcdItem>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting all ICD-10 codes: {ex.Message}");
                return new List<IcdItem>();
            }
        }

        public async Task<List<PrescriptionTemplateViewModel>> GetPrescriptionTemplatesAsync(int dcode, string? search = null, string? tenantCode = null)
        {
            var client = GetClient(tenantCode);
            var url = $"api/CaseSheet/prescription/template/list?dcode={dcode}";
            if (!string.IsNullOrWhiteSpace(search))
            {
                url += $"&search={Uri.EscapeDataString(search.Trim())}";
            }

            using var response = await client.GetAsync(url);
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
            {
                return new List<PrescriptionTemplateViewModel>();
            }
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return DeserializeApiResponse<List<PrescriptionTemplateViewModel>>(json, "data", "templates", "items")
                ?? new List<PrescriptionTemplateViewModel>();
        }

        public async Task<PrescriptionTemplateViewModel?> GetPrescriptionTemplateAsync(string templateId, string? tenantCode = null)
        {
            if (string.IsNullOrWhiteSpace(templateId))
            {
                throw new ArgumentException("A template ID is required.", nameof(templateId));
            }

            var client = GetClient(tenantCode);
            var url = $"api/CaseSheet/prescription/template/get?template_id={Uri.EscapeDataString(templateId)}";
            using var response = await client.GetAsync(url);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return DeserializeApiResponse<PrescriptionTemplateViewModel>(json, "data", "template");
        }

        public async Task<string?> SavePrescriptionTemplateAsync(SavePrescriptionTemplateRequest request, string? tenantCode = null)
        {
            ArgumentNullException.ThrowIfNull(request);
            var client = GetClient(tenantCode);
            using var response = await client.PostAsJsonAsync("api/CaseSheet/prescription/template/save", request);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();
            if (!string.IsNullOrWhiteSpace(request.template_id))
            {
                return request.template_id;
            }
            if (string.IsNullOrWhiteSpace(responseJson))
            {
                return null;
            }

            try
            {
                using var document = System.Text.Json.JsonDocument.Parse(responseJson);
                var payload = document.RootElement;
                while (payload.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    System.Text.Json.JsonElement? nestedPayload = null;
                    foreach (var property in payload.EnumerateObject())
                    {
                        if (string.Equals(property.Name, "template_id", StringComparison.OrdinalIgnoreCase))
                        {
                            return property.Value.ToString();
                        }
                        if (string.Equals(property.Name, "data", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(property.Name, "template", StringComparison.OrdinalIgnoreCase))
                        {
                            nestedPayload = property.Value;
                            break;
                        }
                    }

                    if (!nestedPayload.HasValue)
                    {
                        break;
                    }
                    payload = nestedPayload.Value;
                }
            }
            catch (System.Text.Json.JsonException)
            {
                return null;
            }

            return null;
        }

        public async Task<List<PrescriptionVisitHistoryViewModel>> GetPrescriptionHistoryAsync(
            decimal custId,
            int pageNo = 1,
            int pageSize = 10,
            string? tenantCode = null)
        {
            try
            {
                var client = GetClient(tenantCode);
                var url = $"api/CaseSheet/prescription/history?custid={Uri.EscapeDataString(custId.ToString(System.Globalization.CultureInfo.InvariantCulture))}&pageNo={Math.Max(pageNo, 1)}&pageSize={Math.Max(pageSize, 1)}";
                using var response = await client.GetAsync(url);
                if (response.StatusCode == System.Net.HttpStatusCode.NoContent || !response.IsSuccessStatusCode)
                {
                    if (!response.IsSuccessStatusCode && response.StatusCode != System.Net.HttpStatusCode.NoContent)
                    {
                        var errBody = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"[GetPrescriptionHistoryAsync] HTTP {(int)response.StatusCode}: {errBody}");
                    }
                    return new List<PrescriptionVisitHistoryViewModel>();
                }

                var json = await response.Content.ReadAsStringAsync();
                return DeserializeApiResponse<List<PrescriptionVisitHistoryViewModel>>(json, "data", "history", "visits")
                    ?? new List<PrescriptionVisitHistoryViewModel>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetPrescriptionHistoryAsync] Error: {ex.Message}");
                return new List<PrescriptionVisitHistoryViewModel>();
            }
        }

        private static T? DeserializeApiResponse<T>(string json, params string[] payloadProperties)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return default;
            }

            using var document = System.Text.Json.JsonDocument.Parse(json);
            var payload = document.RootElement;
            while (payload.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                System.Text.Json.JsonElement? nestedPayload = null;
                foreach (var property in payload.EnumerateObject())
                {
                    if (payloadProperties.Any(name => string.Equals(name, property.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        nestedPayload = property.Value;
                        break;
                    }
                }
                if (!nestedPayload.HasValue)
                {
                    break;
                }
                payload = nestedPayload.Value;
            }

            return System.Text.Json.JsonSerializer.Deserialize<T>(
                payload.GetRawText(),
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<List<item_master>> GetAllItemsAsync(string? tenantCode = null)
        {
            try
            {
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                var cacheKey = effectiveTenant ?? "__default__";
                if (_itemsCache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > DateTime.UtcNow && cached.Data.Count > 0)
                {
                    return cached.Data;
                }
                List<HttpClient> clientsToTry = new();
                if (_clientFactory != null)
                {
                    try
                    {
                        var invClient = _clientFactory.CreateClient("InventoryApi");
                        invClient.DefaultRequestHeaders.Remove("tenantcode");
                        invClient.DefaultRequestHeaders.Remove("tenant_code");
                        if (!string.IsNullOrEmpty(effectiveTenant))
                        {
                            invClient.DefaultRequestHeaders.Add("tenantcode", effectiveTenant);
                            invClient.DefaultRequestHeaders.Add("tenant_code", effectiveTenant);
                        }
                        if (!string.IsNullOrEmpty(_session?.AuthToken))
                        {
                            invClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _session.AuthToken);
                        }
                        clientsToTry.Add(invClient);
                    }
                    catch { }
                }
                clientsToTry.Add(GetClient(effectiveTenant));
                if (!clientsToTry.Contains(_http))
                {
                    clientsToTry.Add(_http);
                }
                
                string[] endpoints = new[] { "ItemMaster/getallitems", "api/ItemMaster/getallitems", "api/ItemMaster/getallitem", "Item/getallitems" };
                string? rawJson = null;

                foreach (var client in clientsToTry)
                {
                    foreach (var ep in endpoints)
                    {
                        try
                        {
                            var response = await client.GetAsync(ep);
                            if (response.IsSuccessStatusCode)
                            {
                                var text = await response.Content.ReadAsStringAsync();
                                if (!string.IsNullOrWhiteSpace(text) && (text.TrimStart().StartsWith("[") || text.TrimStart().StartsWith("{")))
                                {
                                    rawJson = text;
                                    break;
                                }
                            }
                        }
                        catch { }
                    }
                    if (!string.IsNullOrWhiteSpace(rawJson)) break;
                }

                if (string.IsNullOrWhiteSpace(rawJson))
                {
                    return new List<item_master>();
                }
                
                var options = new System.Text.Json.JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                };
                
                List<item_master> items = new();
                if (rawJson.TrimStart().StartsWith("{"))
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(rawJson);
                    var root = doc.RootElement;
                    if (root.TryGetProperty("data", out var dataProp) && dataProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        items = System.Text.Json.JsonSerializer.Deserialize<List<item_master>>(dataProp.GetRawText(), options) ?? new();
                    }
                    else if (root.TryGetProperty("value", out var valProp) && valProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        items = System.Text.Json.JsonSerializer.Deserialize<List<item_master>>(valProp.GetRawText(), options) ?? new();
                    }
                    else
                    {
                        foreach (var prop in root.EnumerateObject())
                        {
                            if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
                            {
                                items = System.Text.Json.JsonSerializer.Deserialize<List<item_master>>(prop.Value.GetRawText(), options) ?? new();
                                if (items.Count > 0) break;
                            }
                        }

                    }
                }
                else
                {
                    items = System.Text.Json.JsonSerializer.Deserialize<List<item_master>>(rawJson, options) ?? new();
                }

                List<item_master> finalItems;
                if (!string.IsNullOrWhiteSpace(effectiveTenant))
                {
                    var tenantFiltered = items.Where(x => !x.deleted && (string.IsNullOrWhiteSpace(x.tenantcode) || x.tenantcode.Equals(effectiveTenant, StringComparison.OrdinalIgnoreCase))).ToList();
                    finalItems = tenantFiltered.Count > 0 ? tenantFiltered : items.Where(x => !x.deleted).ToList();
                }
                else
                {
                    finalItems = items.Where(x => !x.deleted).ToList();
                }

                if (finalItems.Count > 0)
                {
                    _itemsCache[effectiveTenant ?? "__default__"] = (DateTime.UtcNow.Add(PharmacyCacheTtl), finalItems);
                }
                return finalItems;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting all items: {ex.Message}");
                return new List<item_master>();
            }
        }

        public async Task<List<UomMasterModel>> GetAllUomsAsync(string? tenantCode = null)
        {
            try
            {
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                
                // Try named clients in priority order
                List<HttpClient> clientsToTry = new();
                if (_clientFactory != null)
                {
                    try
                    {
                        var invClient = _clientFactory.CreateClient("InventoryApi");
                        if (!string.IsNullOrEmpty(effectiveTenant))
                        {
                            invClient.DefaultRequestHeaders.Remove("tenantcode");
                            invClient.DefaultRequestHeaders.Remove("tenant_code");
                            invClient.DefaultRequestHeaders.Add("tenantcode", effectiveTenant);
                            invClient.DefaultRequestHeaders.Add("tenant_code", effectiveTenant);
                        }
                        if (!string.IsNullOrEmpty(_session?.AuthToken))
                        {
                            invClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _session.AuthToken);
                        }
                        clientsToTry.Add(invClient);
                    }
                    catch { }

                    try
                    {
                        var docClient = _clientFactory.CreateClient("DoctorApi");
                        if (!string.IsNullOrEmpty(effectiveTenant))
                        {
                            docClient.DefaultRequestHeaders.Remove("tenantcode");
                            docClient.DefaultRequestHeaders.Remove("tenant_code");
                            docClient.DefaultRequestHeaders.Add("tenantcode", effectiveTenant);
                            docClient.DefaultRequestHeaders.Add("tenant_code", effectiveTenant);
                        }
                        if (!string.IsNullOrEmpty(_session?.AuthToken))
                        {
                            docClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _session.AuthToken);
                        }
                        clientsToTry.Add(docClient);
                    }
                    catch { }
                }
                clientsToTry.Add(GetClient(effectiveTenant));
                if (!clientsToTry.Contains(_http))
                {
                    clientsToTry.Add(_http);
                }

                // Strictly call ItemMaster/getalluom or api/ItemMaster/getalluom
                string[] endpoints = new[] { "ItemMaster/getalluom", "api/ItemMaster/getalluom", "getalluom" };
                var options = new System.Text.Json.JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                };

                foreach (var client in clientsToTry)
                {
                    foreach (var ep in endpoints)
                    {
                        try
                        {
                            var response = await client.GetAsync(ep);
                            if (response.IsSuccessStatusCode)
                            {
                                var rawJson = await response.Content.ReadAsStringAsync();
                                if (!string.IsNullOrWhiteSpace(rawJson) && (rawJson.TrimStart().StartsWith("[") || rawJson.TrimStart().StartsWith("{")))
                                {
                                    List<UomMasterModel> list = new();
                                    if (rawJson.TrimStart().StartsWith("{"))
                                    {
                                        using var doc = System.Text.Json.JsonDocument.Parse(rawJson);
                                        var root = doc.RootElement;
                                        if (root.TryGetProperty("data", out var dataProp) && dataProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                                        {
                                            list = System.Text.Json.JsonSerializer.Deserialize<List<UomMasterModel>>(dataProp.GetRawText(), options) ?? new();
                                        }
                                        else if (root.TryGetProperty("value", out var valProp) && valProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                                        {
                                            list = System.Text.Json.JsonSerializer.Deserialize<List<UomMasterModel>>(valProp.GetRawText(), options) ?? new();
                                        }
                                        else if (root.TryGetProperty("Value", out var valCapProp) && valCapProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                                        {
                                            list = System.Text.Json.JsonSerializer.Deserialize<List<UomMasterModel>>(valCapProp.GetRawText(), options) ?? new();
                                        }
                                        else
                                        {
                                            foreach (var prop in root.EnumerateObject())
                                             {
                                                if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
                                                {
                                                    list = System.Text.Json.JsonSerializer.Deserialize<List<UomMasterModel>>(prop.Value.GetRawText(), options) ?? new();
                                                    if (list.Count > 0) break;
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        list = System.Text.Json.JsonSerializer.Deserialize<List<UomMasterModel>>(rawJson, options) ?? new();
                                    }

                                    if (list != null && list.Count > 0)
                                    {
                                        var valid = list.Where(u => !u.deleted && (!string.IsNullOrWhiteSpace(u.shortname) || !string.IsNullOrWhiteSpace(u.name))).ToList();
                                        if (valid.Count > 0) return valid;

                                        var anyValid = list.Where(u => !string.IsNullOrWhiteSpace(u.shortname) || !string.IsNullOrWhiteSpace(u.name)).ToList();
                                        if (anyValid.Count > 0) return anyValid;

                                        return list;
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting all UOMs: {ex.Message}");
            }
            return new List<UomMasterModel>();
        }

        public async Task<List<category_master>> GetAllCategoriesAsync(string? tenantCode = null)
        {
            try
            {
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                
                List<HttpClient> clientsToTry = new();
                if (_clientFactory != null)
                {
                    try
                    {
                        var invClient = _clientFactory.CreateClient("InventoryApi");
                        if (!string.IsNullOrEmpty(effectiveTenant))
                        {
                            invClient.DefaultRequestHeaders.Remove("tenantcode");
                            invClient.DefaultRequestHeaders.Remove("tenant_code");
                            invClient.DefaultRequestHeaders.Add("tenantcode", effectiveTenant);
                            invClient.DefaultRequestHeaders.Add("tenant_code", effectiveTenant);
                        }
                        if (!string.IsNullOrEmpty(_session?.AuthToken))
                        {
                            invClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _session.AuthToken);
                        }
                        clientsToTry.Add(invClient);
                    }
                    catch { }

                    try
                    {
                        var docClient = _clientFactory.CreateClient("DoctorApi");
                        if (!string.IsNullOrEmpty(effectiveTenant))
                        {
                            docClient.DefaultRequestHeaders.Remove("tenantcode");
                            docClient.DefaultRequestHeaders.Remove("tenant_code");
                            docClient.DefaultRequestHeaders.Add("tenantcode", effectiveTenant);
                            docClient.DefaultRequestHeaders.Add("tenant_code", effectiveTenant);
                        }
                        if (!string.IsNullOrEmpty(_session?.AuthToken))
                        {
                            docClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _session.AuthToken);
                        }
                        clientsToTry.Add(docClient);
                    }
                    catch { }
                }
                clientsToTry.Add(GetClient(effectiveTenant));
                if (!clientsToTry.Contains(_http))
                {
                    clientsToTry.Add(_http);
                }

                string[] endpoints = new[] { "ItemMaster/getcategory", "api/ItemMaster/getcategory", "getcategory" };
                var options = new System.Text.Json.JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                };

                foreach (var client in clientsToTry)
                {
                    foreach (var ep in endpoints)
                    {
                        try
                        {
                            var response = await client.GetAsync(ep);
                            if (response.IsSuccessStatusCode)
                            {
                                var rawJson = await response.Content.ReadAsStringAsync();
                                if (!string.IsNullOrWhiteSpace(rawJson) && (rawJson.TrimStart().StartsWith("[") || rawJson.TrimStart().StartsWith("{")))
                                {
                                    List<category_master> list = new();
                                    if (rawJson.TrimStart().StartsWith("{"))
                                    {
                                        using var doc = System.Text.Json.JsonDocument.Parse(rawJson);
                                        var root = doc.RootElement;
                                        if (root.TryGetProperty("data", out var dataProp) && dataProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                                        {
                                            list = System.Text.Json.JsonSerializer.Deserialize<List<category_master>>(dataProp.GetRawText(), options) ?? new();
                                        }
                                        else if (root.TryGetProperty("value", out var valProp) && valProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                                        {
                                            list = System.Text.Json.JsonSerializer.Deserialize<List<category_master>>(valProp.GetRawText(), options) ?? new();
                                        }
                                        else if (root.TryGetProperty("Value", out var valCapProp) && valCapProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                                        {
                                            list = System.Text.Json.JsonSerializer.Deserialize<List<category_master>>(valCapProp.GetRawText(), options) ?? new();
                                        }
                                        else
                                        {
                                            foreach (var prop in root.EnumerateObject())
                                            {
                                                if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
                                                {
                                                    list = System.Text.Json.JsonSerializer.Deserialize<List<category_master>>(prop.Value.GetRawText(), options) ?? new();
                                                    if (list.Count > 0) break;
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        list = System.Text.Json.JsonSerializer.Deserialize<List<category_master>>(rawJson, options) ?? new();
                                    }

                                    if (list != null && list.Count > 0)
                                    {
                                        return list.Where(c => !c.deleted).ToList();
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting all categories: {ex.Message}");
            }
            return new List<category_master>();
        }

        public async Task<List<parent_category_master>> GetAllParentCategoriesAsync(string? tenantCode = null)
        {
            try
            {
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                
                List<HttpClient> clientsToTry = new();
                if (_clientFactory != null)
                {
                    try
                    {
                        var invClient = _clientFactory.CreateClient("InventoryApi");
                        if (!string.IsNullOrEmpty(effectiveTenant))
                        {
                            invClient.DefaultRequestHeaders.Remove("tenantcode");
                            invClient.DefaultRequestHeaders.Remove("tenant_code");
                            invClient.DefaultRequestHeaders.Add("tenantcode", effectiveTenant);
                            invClient.DefaultRequestHeaders.Add("tenant_code", effectiveTenant);
                        }
                        if (!string.IsNullOrEmpty(_session?.AuthToken))
                        {
                            invClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _session.AuthToken);
                        }
                        clientsToTry.Add(invClient);
                    }
                    catch { }

                    try
                    {
                        var docClient = _clientFactory.CreateClient("DoctorApi");
                        if (!string.IsNullOrEmpty(effectiveTenant))
                        {
                            docClient.DefaultRequestHeaders.Remove("tenantcode");
                            docClient.DefaultRequestHeaders.Remove("tenant_code");
                            docClient.DefaultRequestHeaders.Add("tenantcode", effectiveTenant);
                            docClient.DefaultRequestHeaders.Add("tenant_code", effectiveTenant);
                        }
                        if (!string.IsNullOrEmpty(_session?.AuthToken))
                        {
                            docClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _session.AuthToken);
                        }
                        clientsToTry.Add(docClient);
                    }
                    catch { }
                }
                clientsToTry.Add(GetClient(effectiveTenant));
                if (!clientsToTry.Contains(_http))
                {
                    clientsToTry.Add(_http);
                }

                string[] endpoints = new[] { "ItemMaster/getparentcategory", "api/ItemMaster/getparentcategory", "getparentcategory" };
                var options = new System.Text.Json.JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                };

                foreach (var client in clientsToTry)
                {
                    foreach (var ep in endpoints)
                    {
                        try
                        {
                            var response = await client.GetAsync(ep);
                            if (response.IsSuccessStatusCode)
                            {
                                var rawJson = await response.Content.ReadAsStringAsync();
                                if (!string.IsNullOrWhiteSpace(rawJson) && (rawJson.TrimStart().StartsWith("[") || rawJson.TrimStart().StartsWith("{")))
                                {
                                    List<parent_category_master> list = new();
                                    if (rawJson.TrimStart().StartsWith("{"))
                                    {
                                        using var doc = System.Text.Json.JsonDocument.Parse(rawJson);
                                        var root = doc.RootElement;
                                        if (root.TryGetProperty("data", out var dataProp) && dataProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                                        {
                                            list = System.Text.Json.JsonSerializer.Deserialize<List<parent_category_master>>(dataProp.GetRawText(), options) ?? new();
                                        }
                                        else if (root.TryGetProperty("value", out var valProp) && valProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                                        {
                                            list = System.Text.Json.JsonSerializer.Deserialize<List<parent_category_master>>(valProp.GetRawText(), options) ?? new();
                                        }
                                        else if (root.TryGetProperty("Value", out var valCapProp) && valCapProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                                        {
                                            list = System.Text.Json.JsonSerializer.Deserialize<List<parent_category_master>>(valCapProp.GetRawText(), options) ?? new();
                                        }
                                        else
                                        {
                                            foreach (var prop in root.EnumerateObject())
                                            {
                                                if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
                                                {
                                                    list = System.Text.Json.JsonSerializer.Deserialize<List<parent_category_master>>(prop.Value.GetRawText(), options) ?? new();
                                                    if (list.Count > 0) break;
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        list = System.Text.Json.JsonSerializer.Deserialize<List<parent_category_master>>(rawJson, options) ?? new();
                                    }

                                    if (list != null && list.Count > 0)
                                    {
                                        return list.Where(c => !c.deleted).ToList();
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting all parent categories: {ex.Message}");
            }
            return new List<parent_category_master>();
        }

        public async Task<List<stock_master>> GetAllStocksAsync(string? tenantCode = null)
        {
            try
            {
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                var cacheKey = effectiveTenant ?? "__default__";
                if (_stocksCache.TryGetValue(cacheKey, out var cachedStocks) && cachedStocks.ExpiresAt > DateTime.UtcNow && cachedStocks.Data.Count > 0)
                {
                    return cachedStocks.Data;
                }
                var client = GetClient(effectiveTenant);
                
                string[] endpoints = new[] { "api/ItemMaster/getallstocks?isexpiry=false&instock=true", "ItemMaster/getallstocks?isexpiry=false&instock=true", "Stock/getallstocks?isexpiry=false&instock=true" };
                string? rawJson = null;

                foreach (var ep in endpoints)
                {
                    try
                    {
                        var response = await client.GetAsync(ep);
                        if (response.IsSuccessStatusCode)
                        {
                            var text = await response.Content.ReadAsStringAsync();
                            if (!string.IsNullOrWhiteSpace(text) && text.TrimStart().StartsWith("[") || text.TrimStart().StartsWith("{"))
                            {
                                rawJson = text;
                                break;
                            }
                        }
                    }
                    catch { }
                }

                if (string.IsNullOrWhiteSpace(rawJson))
                {
                    return new List<stock_master>();
                }
                
                var options = new System.Text.Json.JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                };
                
                List<stock_master> stocks = new();
                if (rawJson.TrimStart().StartsWith("{"))
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(rawJson);
                    var root = doc.RootElement;
                    if (root.TryGetProperty("data", out var dataProp) && dataProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        stocks = System.Text.Json.JsonSerializer.Deserialize<List<stock_master>>(dataProp.GetRawText(), options) ?? new();
                    }
                    else
                    {
                        foreach (var prop in root.EnumerateObject())
                        {
                            if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
                            {
                                stocks = System.Text.Json.JsonSerializer.Deserialize<List<stock_master>>(prop.Value.GetRawText(), options) ?? new();
                                break;
                            }
                        }
                    }
                }
                else
                {
                    stocks = System.Text.Json.JsonSerializer.Deserialize<List<stock_master>>(rawJson, options) ?? new();
                }

                List<stock_master> finalStocks;
                if (!string.IsNullOrWhiteSpace(effectiveTenant))
                {
                    var tenantFiltered = stocks.Where(x => !x.deleted && (string.IsNullOrWhiteSpace(x.tenantcode) || x.tenantcode.Equals(effectiveTenant, StringComparison.OrdinalIgnoreCase))).ToList();
                    finalStocks = tenantFiltered.Count > 0 ? tenantFiltered : stocks.Where(x => !x.deleted).ToList();
                }
                else
                {
                    finalStocks = stocks.Where(x => !x.deleted).ToList();
                }

                if (finalStocks.Count > 0)
                {
                    _stocksCache[effectiveTenant ?? "__default__"] = (DateTime.UtcNow.Add(PharmacyCacheTtl), finalStocks);
                }
                return finalStocks;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting all stocks: {ex.Message}");
                return new List<stock_master>();
            }
        }

        public async Task<List<warehouse_master>> GetAllWarehousesAsync(string? tenantCode = null)
        {
            var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
            var client = GetClient(effectiveTenant);
            string[] endpoints = new[] { "api/ItemMaster/getallwarehouse", "ItemMaster/getallwarehouse" };

            foreach (var endpoint in endpoints)
            {
                try
                {
                    using var response = await client.GetAsync(endpoint);
                    if (!response.IsSuccessStatusCode)
                    {
                        continue;
                    }

                    var rawJson = await response.Content.ReadAsStringAsync();
                    if (string.IsNullOrWhiteSpace(rawJson))
                    {
                        continue;
                    }

                    var options = new System.Text.Json.JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    };
                    List<warehouse_master> warehouses = new();
                    using (var document = System.Text.Json.JsonDocument.Parse(rawJson))
                    {
                        var root = document.RootElement;
                        if (root.ValueKind == System.Text.Json.JsonValueKind.Array)
                        {
                            warehouses = System.Text.Json.JsonSerializer.Deserialize<List<warehouse_master>>(rawJson, options) ?? new();
                        }
                        else if (root.ValueKind == System.Text.Json.JsonValueKind.Object)
                        {
                            foreach (var property in root.EnumerateObject())
                            {
                                if (property.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
                                {
                                    warehouses = System.Text.Json.JsonSerializer.Deserialize<List<warehouse_master>>(property.Value.GetRawText(), options) ?? new();
                                    break;
                                }
                            }
                        }
                    }

                    var activeWarehouses = warehouses.Where(x => !x.isdeleted).ToList();
                    if (!string.IsNullOrWhiteSpace(effectiveTenant))
                    {
                        var tenantWarehouses = activeWarehouses
                            .Where(x => string.IsNullOrWhiteSpace(x.tenantcode) || x.tenantcode.Equals(effectiveTenant, StringComparison.OrdinalIgnoreCase))
                            .ToList();
                        if (tenantWarehouses.Count > 0)
                        {
                            return tenantWarehouses;
                        }
                    }

                    return activeWarehouses;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error getting all warehouses from {endpoint}: {ex.Message}");
                }
            }

            return new List<warehouse_master>();
        }

        public async Task<List<OpCaseSheetDoctorNoteModel>> GetDoctorNotesAsync(
            Guid? opId,
            Guid? ipId,
            decimal custId,
            int dcode)
        {
            var query = string.Join("&", new[]
            {
                $"op_id={Uri.EscapeDataString(opId?.ToString() ?? string.Empty)}",
                $"ip_id={Uri.EscapeDataString(ipId?.ToString() ?? string.Empty)}",
                $"custid={Uri.EscapeDataString(custId.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
                $"dcode={dcode.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
            });

            using var response = await GetClient().GetAsync($"api/CaseSheet/doctor-notes/list?{query}");
            var responseBody = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to load doctor notes ({(int)response.StatusCode}): {responseBody}",
                    null,
                    response.StatusCode);
            }

            return System.Text.Json.JsonSerializer.Deserialize<List<OpCaseSheetDoctorNoteModel>>(
                       responseBody,
                       new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                   ?? throw new InvalidDataException("The doctor notes response was empty.");
        }

        public async Task<OpCaseSheetDoctorNoteModel> GetDoctorNoteAsync(Guid noteId)
        {
            if (noteId == Guid.Empty)
            {
                throw new ArgumentException("A valid doctor note ID is required.", nameof(noteId));
            }

            using var response = await GetClient().GetAsync($"api/CaseSheet/doctor-notes/{Uri.EscapeDataString(noteId.ToString())}");
            var responseBody = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to load doctor note ({(int)response.StatusCode}): {responseBody}",
                    null,
                    response.StatusCode);
            }

            return System.Text.Json.JsonSerializer.Deserialize<OpCaseSheetDoctorNoteModel>(
                       responseBody,
                       new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                   ?? throw new InvalidDataException("The doctor note response was empty.");
        }

        public async Task SaveDoctorNoteAsync(SaveDoctorNoteRequest request)
        {
            using var response = await GetClient().PostAsJsonAsync("api/CaseSheet/doctor-notes/save", request);
            var responseBody = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to save doctor note ({(int)response.StatusCode}): {responseBody}",
                    null,
                    response.StatusCode);
            }
        }

        public async Task<CaseSheetReferralViewModel?> GetCaseSheetReferralAsync(Guid opId)
        {
            if (opId == Guid.Empty) return null;

            using var response = await GetClient().GetAsync(
                $"api/CaseSheet/referral/get?op_id={Uri.EscapeDataString(opId.ToString())}");
            var responseBody = await response.Content.ReadAsStringAsync();
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent ||
                response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to load case-sheet referral ({(int)response.StatusCode}): {responseBody}",
                    null,
                    response.StatusCode);
            }

            if (string.IsNullOrWhiteSpace(responseBody)) return null;

            return System.Text.Json.JsonSerializer.Deserialize<CaseSheetReferralViewModel>(
                responseBody,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<CaseSheetReferralViewModel?> GetCaseSheetReferralByIpAsync(Guid ipId)
        {
            if (ipId == Guid.Empty) return null;

            using var response = await GetClient().GetAsync(
                $"api/CaseSheet/referral/get?ip_id={Uri.EscapeDataString(ipId.ToString())}");
            var responseBody = await response.Content.ReadAsStringAsync();
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent ||
                response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to load case-sheet referral ({(int)response.StatusCode}): {responseBody}",
                    null,
                    response.StatusCode);
            }
            if (string.IsNullOrWhiteSpace(responseBody)) return null;

            return System.Text.Json.JsonSerializer.Deserialize<CaseSheetReferralViewModel>(
                responseBody,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<CaseSheetReferralViewModel?> SaveCaseSheetReferralAsync(SaveCaseSheetReferralRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            using var response = await GetClient().PostAsJsonAsync("api/CaseSheet/referral/save", request);
            var responseBody = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to save case-sheet referral ({(int)response.StatusCode}): {responseBody}",
                    null,
                    response.StatusCode);
            }
            if (string.IsNullOrWhiteSpace(responseBody)) return null;

            return System.Text.Json.JsonSerializer.Deserialize<CaseSheetReferralViewModel>(
                responseBody,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<CaseSheetReferralViewModel?> UpdateCaseSheetReferralAsync(SaveCaseSheetReferralRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            using var response = await GetClient().PostAsJsonAsync("api/CaseSheet/referral/update", request);
            var responseBody = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to update case-sheet referral ({(int)response.StatusCode}): {responseBody}",
                    null,
                    response.StatusCode);
            }
            if (string.IsNullOrWhiteSpace(responseBody)) return null;

            return System.Text.Json.JsonSerializer.Deserialize<CaseSheetReferralViewModel>(
                responseBody,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task DeleteDoctorNoteAsync(Guid noteId, int userCode)
        {
            if (noteId == Guid.Empty)
            {
                throw new ArgumentException("A valid doctor note ID is required.", nameof(noteId));
            }

            if (userCode <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(userCode), "A valid user code is required.");
            }

            var url = $"api/CaseSheet/doctor-notes/delete?note_id={Uri.EscapeDataString(noteId.ToString())}&usercode={userCode.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
            using var response = await GetClient().PostAsync(url, content: null);
            var responseBody = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to delete doctor note ({(int)response.StatusCode}): {responseBody}",
                    null,
                    response.StatusCode);
            }
        }

        public async Task<bool> UpdateInvestigationResultAsync(UpdateInvestigationResultRequest request)
        {
            try
            {
                var jsonOptions = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(request, jsonOptions);
                Console.WriteLine("--- UPDATE INVESTIGATION RESULT PAYLOAD ---");
                Console.WriteLine(jsonPayload);
                Console.WriteLine("-------------------------------------------");

                var response = await _http.PostAsJsonAsync("api/CaseSheet/investigation/result", request);
                var rawResponse = await response.Content.ReadAsStringAsync();

                Console.WriteLine("--- UPDATE INVESTIGATION RESULT RESPONSE ---");
                Console.WriteLine(rawResponse);
                Console.WriteLine("--------------------------------------------");

                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating investigation result: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteInvestigationAsync(Guid invId, string? tenantCode = null)
        {
            try
            {
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                var clients = new List<HttpClient>();
                clients.Add(GetClient(effectiveTenant));
                if (!clients.Contains(_http))
                {
                    clients.Add(_http);
                }

                var candidates = new List<string>
                {
                    $"api/CaseSheet/investigation/delete?inv_id={invId}",
                    $"api/CaseSheet/investigation?inv_id={invId}",
                    $"api/CaseSheet/investigation/delete?id={invId}",
                    $"api/OpInvestigation/delete?inv_id={invId}"
                };

                foreach (var client in clients)
                {
                    foreach (var url in candidates)
                    {
                        try
                        {
                            var getResp = await client.GetAsync(url);
                            if (getResp.IsSuccessStatusCode) return true;

                            var delReq = new HttpRequestMessage(HttpMethod.Delete, url);
                            var delResp = await client.SendAsync(delReq);
                            if (delResp.IsSuccessStatusCode) return true;

                            var postResp = await client.PostAsync(url, null);
                            if (postResp.IsSuccessStatusCode) return true;
                        }
                        catch { }
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting investigation: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeletePrescriptionAsync(string prCode, Guid? opId = null, Guid? ipId = null, string? tenantCode = null)
        {
            try
            {
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                var clients = new List<HttpClient>();
                clients.Add(GetClient(effectiveTenant));
                if (!clients.Contains(_http))
                {
                    clients.Add(_http);
                }

                var cleanCode = Uri.EscapeDataString(prCode.Trim());
                var candidates = new List<string>
                {
                    $"api/CaseSheet/prescription/delete?pr_code={cleanCode}",
                    $"api/CaseSheet/prescription/delete?prcode={cleanCode}",
                    $"api/CaseSheet/prescription?pr_code={cleanCode}",
                    $"api/CaseSheet/prescription?prcode={cleanCode}",
                    $"api/CaseSheet/prescription/delete?id={cleanCode}",
                    $"api/OpPrescription/delete?pr_code={cleanCode}",
                    $"api/OpPrescription/delete?prcode={cleanCode}",
                    $"api/Prescription/delete?pr_code={cleanCode}"
                };

                if (opId.HasValue && opId.Value != Guid.Empty)
                {
                    candidates.Add($"api/CaseSheet/prescription/delete?op_id={opId.Value}");
                    candidates.Add($"api/CaseSheet/prescription?op_id={opId.Value}");
                }
                if (ipId.HasValue && ipId.Value != Guid.Empty)
                {
                    candidates.Add($"api/CaseSheet/prescription/delete?ip_id={ipId.Value}");
                    candidates.Add($"api/CaseSheet/prescription?ip_id={ipId.Value}");
                }

                foreach (var client in clients)
                {
                    foreach (var url in candidates)
                    {
                        try
                        {
                            var getResp = await client.GetAsync(url);
                            if (getResp.IsSuccessStatusCode)
                            {
                                Console.WriteLine($"[DeletePrescriptionAsync] Success with GET on {url}");
                                return true;
                            }

                            var delReq = new HttpRequestMessage(HttpMethod.Delete, url);
                            var delResp = await client.SendAsync(delReq);
                            if (delResp.IsSuccessStatusCode)
                            {
                                Console.WriteLine($"[DeletePrescriptionAsync] Success with DELETE on {url}");
                                return true;
                            }

                            var postResp = await client.PostAsync(url, null);
                            if (postResp.IsSuccessStatusCode)
                            {
                                Console.WriteLine($"[DeletePrescriptionAsync] Success with POST on {url}");
                                return true;
                            }
                        }
                        catch { }
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting prescription: {ex.Message}");
                return false;
            }
        }

        private static TimeZoneInfo GetIstTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
            }
            catch
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
            }
        }

        private static DateTime? ConvertToIst(DateTime? utcDateTime)
        {
            if (!utcDateTime.HasValue) return null;
            var utc = DateTime.SpecifyKind(utcDateTime.Value, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTime(utc, GetIstTimeZone());
        }

        private static DateTime ConvertToIst(DateTime utcDateTime)
        {
            var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTime(utc, GetIstTimeZone());
        }

        private void AdjustViewModelDatesToIst(CaseSheetViewModel? vm)
        {
            if (vm == null) return;
            
            if (vm.visit_date.HasValue)
                vm.visit_date = ConvertToIst(vm.visit_date.Value);
            
            if (vm.followup_date.HasValue)
                vm.followup_date = ConvertToIst(vm.followup_date.Value);
            
            if (vm.diagnosis_list != null)
            {
                foreach (var diag in vm.diagnosis_list)
                {
                    diag.visit_date = ConvertToIst(diag.visit_date);
                }
            }

            if (vm.prescription != null)
            {
                if (vm.prescription.pr_date.HasValue)
                    vm.prescription.pr_date = ConvertToIst(vm.prescription.pr_date.Value);
            }

            if (vm.investigation != null)
            {
                AdjustInvestigationDatesToIst(vm.investigation);
            }
        }

        private void AdjustInvestigationDatesToIst(CaseSheetInvestigationViewModel? investigation)
        {
            if (investigation == null) return;

            if (investigation.inv_date.HasValue)
                investigation.inv_date = ConvertToIst(investigation.inv_date.Value);

            if (investigation.tests != null)
            {
                foreach (var test in investigation.tests)
                {
                    if (test.result_date.HasValue)
                        test.result_date = ConvertToIst(test.result_date.Value);
                }
            }
        }

        private void AdjustPrescriptionDatesToIst(CaseSheetPrescriptionViewModel? vm)
        {
            if (vm == null) return;
            if (vm.pr_date.HasValue)
                vm.pr_date = ConvertToIst(vm.pr_date.Value);
        }

        // Helper class to deserialize paginated histories if wrapped
        private class HistoryResponseWrapper
        {
            public List<CaseSheetViewModel>? items { get; set; }
            public List<CaseSheetViewModel>? value { get; set; }
            public List<CaseSheetViewModel>? data { get; set; }
            public int totalCount { get; set; }
            public int Count { get; set; }
        }
    }
}
