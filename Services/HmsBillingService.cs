using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Booking.Models;
using Booking.Helpers;
using Medico_Backend.Model;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using SharedComponents.Rcl.Services;

namespace Booking.Services
{
    public class HmsBillingService
    {
        private sealed class CachedCounterTimingEntry
        {
            public string? TenantCode { get; set; }
            public string SessionDate { get; set; } = "";
            public List<CounterTimingDto> UnclosedShifts { get; set; } = new();
        }

        private readonly HttpClient _http;
        private readonly IHttpClientFactory? _clientFactory;
        private readonly TenantSessionState? _session;
        private readonly LabSettingService? _labSettingService;
        private readonly ToastService? _toastService;
        private readonly ProtectedLocalStorage? _sessionStorage;
        private List<CounterTimingDto>? _cachedRawUnclosedCounters = null;
        private string? _cachedRawTenantCode = null;
        private string? _cachedRawSessionDate = null;
        private static List<CounterTimingDto>? _lastKnownActiveShifts = null;
        private static DateTime _lastShiftFetchTime = DateTime.MinValue;
        private static DateTime _lastNetworkWarningTime = DateTime.MinValue;

        public HmsBillingService(HttpClient http, IHttpClientFactory? clientFactory = null, TenantSessionState? session = null, LabSettingService? labSettingService = null, ToastService? toastService = null, ProtectedLocalStorage? sessionStorage = null)
        {
            _http = http;
            _clientFactory = clientFactory;
            _session = session;
            _labSettingService = labSettingService;
            _toastService = toastService;
            _sessionStorage = sessionStorage;
        }

        public async Task ClearCounterCacheAsync()
        {
            _cachedRawUnclosedCounters = null;
            _cachedRawTenantCode = null;
            _cachedRawSessionDate = null;
            _lastKnownActiveShifts = null;
            _lastShiftFetchTime = DateTime.MinValue;
            if (_sessionStorage != null)
            {
                try { await _sessionStorage.DeleteAsync("CachedCounterTiming"); } catch { }
            }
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

        public async Task<string> SaveBillAsync(HmsBillModel bill)
        {
            try
            {
                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(bill, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                Console.WriteLine("--- BILL JSON PAYLOAD ---");
                Console.WriteLine(jsonPayload);
                Console.WriteLine("-------------------------");

                var response = await GetClient().PostAsJsonAsync("api/HmsBilling/save-bill", bill);
                var rawResponse = await response.Content.ReadAsStringAsync();
                
                Console.WriteLine($"--- API RESPONSE: {rawResponse} ---");
                
                return rawResponse;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving bill: {ex.Message}");
                return $"Error|{ex.Message}";
            }
        }

        public async Task<HmsBillModel?> GetBillAsync(Guid opId)
        {
            try
            {
                // First try standard get-bill endpoint
                var response = await GetClient().GetAsync($"api/HmsBilling/get-bill?op_id={opId}");
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<HmsBillModel>();
                }
                
                // Fallback to searching by op_id under a list endpoint if any, or return null
                var fallbackResponse = await GetClient().GetAsync($"api/HmsBilling/by-op?op_id={opId}");
                if (fallbackResponse.IsSuccessStatusCode)
                {
                    return await fallbackResponse.Content.ReadFromJsonAsync<HmsBillModel>();
                }
                
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching bill: {ex.Message}");
                return null;
            }
        }

        public async Task<HmsBillListResponse?> ListBillsAsync(HmsBillFilterRequest filter, string? tenantCode = null)
        {
            try
            {
                var sanitizedFilter = new HmsBillFilterRequest
                {
                    bhcode = filter.bhcode.HasValue && filter.bhcode.Value > 0 ? filter.bhcode.Value : null,
                    cntcode = filter.cntcode.HasValue && filter.cntcode.Value > 0 ? filter.cntcode.Value : null,
                    ip_id = filter.ip_id,
                    fromdate = filter.fromdate.HasValue ? filter.fromdate.Value.Date : null,
                    todate = filter.todate.HasValue ? filter.todate.Value.Date.AddDays(1).AddSeconds(-1) : null,
                    custid = filter.custid,
                    dcode = filter.dcode,
                    pendingonly = filter.pendingonly,
                    is_cancelled = filter.is_cancelled,
                    iscashbill = filter.iscashbill,
                    iscreditbill = filter.iscreditbill,
                    search = filter.search,
                    page = filter.page,
                    pagesize = filter.pagesize
                };

                Console.WriteLine($"[ListBillsAsync] Request: from={sanitizedFilter.fromdate:yyyy-MM-dd HH:mm:ss}, to={sanitizedFilter.todate:yyyy-MM-dd HH:mm:ss}, bh={sanitizedFilter.bhcode}, pending={sanitizedFilter.pendingonly}, search={sanitizedFilter.search}");

                var response = await GetClient(tenantCode).PostAsJsonAsync("api/HmsBilling/list-bills", sanitizedFilter);
                var rawResponse = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[ListBillsAsync] Response ({response.StatusCode}): {rawResponse}");

                if (response.IsSuccessStatusCode)
                {
                    return Newtonsoft.Json.JsonConvert.DeserializeObject<HmsBillListResponse>(rawResponse);
                }
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching bills list: {ex.Message}");
                return null;
            }
        }

        public async Task<HmsBillListResponse?> ListOpIpBillsAsync(
            HmsBillFilterRequest filter,
            string billType,
            string? tenantCode = null)
        {
            try
            {
                var sanitizedFilter = new
                {
                    bill_type = billType,
                    bhcode = filter.bhcode.HasValue && filter.bhcode.Value > 0 ? filter.bhcode.Value : 0,
                    cntcode = filter.cntcode.HasValue && filter.cntcode.Value > 0 ? filter.cntcode.Value : 0,
                    fromdate = filter.fromdate.HasValue ? filter.fromdate.Value.ToString("yyyy-MM-dd") : null,
                    todate = filter.todate.HasValue ? filter.todate.Value.ToString("yyyy-MM-dd") : null,
                    pendingonly = filter.pendingonly ?? false,
                    search = filter.search ?? "",
                    page = filter.page > 0 ? filter.page : 1,
                    pagesize = filter.pagesize > 0 ? filter.pagesize : 20
                };

                Console.WriteLine(
                    $"[ListOpIpBillsAsync] Request: type={billType}, from={sanitizedFilter.fromdate}, " +
                    $"to={sanitizedFilter.todate}, bh={sanitizedFilter.bhcode}, cnt={sanitizedFilter.cntcode}");

                var response = await GetClient(tenantCode)
                    .PostAsJsonAsync("api/Billing/list-op-ip-bills", sanitizedFilter);
                var rawResponse = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[ListOpIpBillsAsync] Response ({response.StatusCode}): {rawResponse}");

                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                var result = Newtonsoft.Json.JsonConvert.DeserializeObject<HmsBillListResponse>(rawResponse);
                if (result != null)
                {
                    return result;
                }

                var bills = Newtonsoft.Json.JsonConvert.DeserializeObject<List<HmsBillSummary>>(rawResponse);
                return bills == null
                    ? null
                    : new HmsBillListResponse
                    {
                        total = bills.Count,
                        page = sanitizedFilter.page,
                        pageSize = sanitizedFilter.pagesize,
                        data = bills
                    };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching OP/IP bills list: {ex.Message}");
                return null;
            }
        }

        public async Task<bool> AddPaymentAsync(HmsPaymentRequest request)
        {
            try
            {
                // Sanitize paymode codes: if 0, convert to null
                if (request.pmc1.HasValue && request.pmc1.Value == 0) request.pmc1 = null;
                if (request.pmc2.HasValue && request.pmc2.Value == 0) request.pmc2 = null;
                if (request.pmc3.HasValue && request.pmc3.Value == 0) request.pmc3 = null;

                // Zero out amount if corresponding pmc is null
                if (!request.pmc1.HasValue) request.pmc1_amount = null;
                if (!request.pmc2.HasValue) request.pmc2_amount = null;
                if (!request.pmc3.HasValue) request.pmc3_amount = null;

                // Ensure reference_no and bank_name are non-null strings
                request.reference_no ??= "";
                request.bank_name ??= "";

                var response = await GetClient().PostAsJsonAsync("api/HmsBilling/add-payment", request);
                if (!response.IsSuccessStatusCode)
                {
                    var errText = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"[AddPaymentAsync] Failed ({response.StatusCode}): {errText}");
                }
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding payment: {ex.Message}");
                return false;
            }
        }

        public async Task<HmsBillResponse?> GetBillByGuidAsync(string guid, string? tenantCode = null)
        {
            try
            {
                var response = await GetClient(tenantCode).GetAsync($"api/HmsBilling/get-bill/{guid}");
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<HmsBillResponse>();
                }
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching bill by guid: {ex.Message}");
                return null;
            }
        }

        public async Task<string?> GetVisitBillingStatusAsync(Guid? opId, Guid? ipId, string status)
        {
            try
            {
                var opIdValue = opId.HasValue && opId.Value != Guid.Empty
                    ? Uri.EscapeDataString(opId.Value.ToString())
                    : "";
                var ipIdValue = ipId.HasValue && ipId.Value != Guid.Empty
                    ? Uri.EscapeDataString(ipId.Value.ToString())
                    : "";
                var statusValue = Uri.EscapeDataString((status ?? "").Trim().ToLowerInvariant());
                var url = $"api/CaseSheet/visit-billing-status?op_id={opIdValue}";
                if (!string.IsNullOrEmpty(ipIdValue))
                {
                    url += $"&ip_id={ipIdValue}";
                }
                url += $"&status={statusValue}";

                var response = await GetClient().GetAsync(url);
                var responseBody = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[HmsBillingService] Visit billing status request failed ({response.StatusCode}): {responseBody}");
                    return null;
                }

                return responseBody;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching visit billing status: {ex.Message}");
                return null;
            }
        }

        public async Task<string> UpdateBillAsync(HmsBillModel model)
        {
            try
            {
                model.reference_no ??= string.Empty;
                var response = await GetClient().PostAsJsonAsync("api/HmsBilling/update-bill", model);
                var rawResponse = await response.Content.ReadAsStringAsync();
                
                Console.WriteLine($"--- API RESPONSE (UPDATE): {rawResponse} ---");
                
                return rawResponse;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating bill: {ex.Message}");
                return $"Error|{ex.Message}";
            }
        }

        public async Task<string> CancelBillAsync(string requestguid, int usercode, string reason)
        {
            try
            {
                var payload = new { requestguid, usercode, reason };
                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(
                    payload,
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                Console.WriteLine("--- CANCEL BILL JSON PAYLOAD ---");
                Console.WriteLine(jsonPayload);
                Console.WriteLine("--------------------------------");

                var response = await GetClient().PostAsJsonAsync("api/HmsBilling/cancel-bill", payload);
                var rawResponse = await response.Content.ReadAsStringAsync();
                
                Console.WriteLine($"--- API RESPONSE (CANCEL): {rawResponse} ---");
                
                if (!response.IsSuccessStatusCode)
                {
                    return $"Error|{response.StatusCode}: {rawResponse}";
                }

                return rawResponse;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error cancelling bill: {ex.Message}");
                return $"Error|{ex.Message}";
            }
        }

        public async Task<LabSettingModel?> GetLabSettingInternalAsync()
        {
            if (_labSettingService != null)
            {
                try
                {
                    return await _labSettingService.GetLabSettingAsync();
                }
                catch { }
            }
            return null;
        }

        public static bool TryParseShiftEndTime(string? timeStr, out TimeSpan timeSpan)
        {
            timeSpan = TimeSpan.Zero;
            if (string.IsNullOrWhiteSpace(timeStr)) return false;
            timeStr = timeStr.Trim();

            if (TimeSpan.TryParse(timeStr, out timeSpan))
            {
                return true;
            }

            if (TimeOnly.TryParse(timeStr, out var timeOnly))
            {
                timeSpan = timeOnly.ToTimeSpan();
                return true;
            }

            if (DateTime.TryParse(timeStr, out var parsedDt))
            {
                timeSpan = parsedDt.TimeOfDay;
                return true;
            }

            return false;
        }

        private static string BuildCounterTimingGetEndpoint(string? dateStr = null)
        {
            var effectiveDate = string.IsNullOrWhiteSpace(dateStr)
                ? DateTime.UtcNow.ToIndianTime().ToString("yyyy-MM-dd")
                : dateStr;
            return $"api/CounterTiming/get?from_date={effectiveDate}&to_date={effectiveDate}";
        }

        public async Task<List<CounterTimingDto>> GetAllRawUnclosedCountersAsync()
        {
            try
            {
                var client = GetClient();
                var rawJson = await client.GetStringAsync(BuildCounterTimingGetEndpoint());
                if (!string.IsNullOrWhiteSpace(rawJson))
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(rawJson);
                    var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    List<CounterTimingDto>? list = null;
                    if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        list = System.Text.Json.JsonSerializer.Deserialize<List<CounterTimingDto>>(rawJson, options);
                    }
                    else if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        if (doc.RootElement.TryGetProperty("data", out var dataProp))
                            list = System.Text.Json.JsonSerializer.Deserialize<List<CounterTimingDto>>(dataProp.GetRawText(), options);
                        else if (doc.RootElement.TryGetProperty("value", out var valProp))
                            list = System.Text.Json.JsonSerializer.Deserialize<List<CounterTimingDto>>(valProp.GetRawText(), options);
                    }

                    if (list != null)
                    {
                        return list.Where(s => s.todate == null).ToList();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetAllRawUnclosedCountersAsync] Error: {ex.Message}");
            }
            return new List<CounterTimingDto>();
        }

        public async Task<bool> ForceCloseCounterShiftAsync(Guid cnttid, DateTime? todate = null, string closeType = "AUTO")
        {
            try
            {
                var client = GetClient();
                var effectiveToDate = todate ?? DateTime.UtcNow;

                // 1. Fetch raw counter record to preserve metadata
                var rawJson = await client.GetStringAsync(BuildCounterTimingGetEndpoint());
                if (!string.IsNullOrWhiteSpace(rawJson))
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(rawJson);
                    var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    List<CounterTimingDto>? list = null;
                    if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        list = System.Text.Json.JsonSerializer.Deserialize<List<CounterTimingDto>>(rawJson, options);
                    }
                    else if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        if (doc.RootElement.TryGetProperty("data", out var dataProp))
                            list = System.Text.Json.JsonSerializer.Deserialize<List<CounterTimingDto>>(dataProp.GetRawText(), options);
                        else if (doc.RootElement.TryGetProperty("value", out var valProp))
                            list = System.Text.Json.JsonSerializer.Deserialize<List<CounterTimingDto>>(valProp.GetRawText(), options);
                    }

                    var target = list?.FirstOrDefault(s => s.cnttid == cnttid);
                    if (target != null)
                    {
                        var updateModel = new CounterTimingModel
                        {
                            cnttid = target.cnttid.ToString(),
                            bhcode = target.bhcode,
                            cntcode = target.cntcode,
                            shiftsno = target.shiftsno ?? 1,
                            counterdate = target.counterdate ?? target.fromdate ?? DateTime.UtcNow.Date,
                            fromdate = target.fromdate ?? target.counterdate ?? DateTime.UtcNow,
                            todate = effectiveToDate,
                            shift_mode = target.shift_mode,
                            planned_to = target.planned_to,
                            close_type = closeType,
                            tenant_code = target.tenant_code ?? _session?.TenantCode,
                            usercode = target.usercode ?? 1,
                            computercode = target.computercode ?? 1,
                            entereddate = target.entereddate ?? target.fromdate ?? DateTime.UtcNow,
                            ibsdate = target.ibsdate ?? DateTime.UtcNow
                        };

                        var updateResp = await client.PostAsJsonAsync("api/CounterTiming/update", updateModel);
                        var updateRaw = await updateResp.Content.ReadAsStringAsync();
                        Console.WriteLine($"[ForceCloseCounterShiftAsync] Update status: {updateResp.StatusCode}, response: {updateRaw}");
                        if (updateResp.IsSuccessStatusCode)
                        {
                            Console.WriteLine($"[ForceCloseCounterShiftAsync] Successfully closed shift {cnttid} via api/CounterTiming/update (todate={effectiveToDate:o})");
                            await ClearCounterCacheAsync();
                            return true;
                        }
                    }
                }

                // 2. Direct delete fallback if update not possible or shift needs freeing
                var delResp = await client.GetAsync($"api/CounterTiming/delete?cnttid={cnttid}");
                if (delResp.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[ForceCloseCounterShiftAsync] Successfully freed counter for shift {cnttid} via api/CounterTiming/delete");
                    await ClearCounterCacheAsync();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ForceCloseCounterShiftAsync] Exception: {ex.Message}");
            }
            return false;
        }

        public async Task<bool> DeleteCounterTimingAsync(Guid cnttid)
        {
            try
            {
                var client = GetClient();
                var delResp = await client.GetAsync($"api/CounterTiming/delete?cnttid={cnttid}");
                if (delResp.IsSuccessStatusCode)
                {
                    await ClearCounterCacheAsync();
                }
                return delResp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DeleteCounterTimingAsync] Error: {ex.Message}");
                return false;
            }
        }

        public async Task<string> OpenShiftAsync(OpenShiftRequest request)
        {
            try
            {
                var setting = await GetLabSettingInternalAsync();
                var nowIndian = DateTime.UtcNow.ToIndianTime();

                if (setting != null && string.Equals(setting.shift_timing_mode, "FIXED", StringComparison.OrdinalIgnoreCase))
                {
                    request.shift_mode = "FIXED";
                    if (TryParseShiftEndTime(setting.shift_end_time, out var endTime))
                    {
                        var fixedEndDateTime = nowIndian.Date.Add(endTime);
                        // If opened before today's fixed shift end time -> ends at the fixed time
                        if (nowIndian < fixedEndDateTime)
                        {
                            request.planned_to = fixedEndDateTime.ToUtcFromIndianTime();
                        }
                        else
                        {
                            // Newly created shift opened after the fixed time -> ends at 12:00 AM (midnight)
                            var midnight = nowIndian.Date.AddDays(1).Date;
                            request.planned_to = midnight.ToUtcFromIndianTime();
                        }
                    }
                    else
                    {
                        // If no fixed timing is set, the shift should close at 12:00 AM midnight
                        var midnight = nowIndian.Date.AddDays(1).Date;
                        request.planned_to = midnight.ToUtcFromIndianTime();
                    }
                }
                else
                {
                    // Variable shift mode -> ends at 12:00 AM midnight (or when manually closed)
                    request.shift_mode = "VARIABLE";
                    var midnight = nowIndian.Date.AddDays(1).Date;
                    request.planned_to = midnight.ToUtcFromIndianTime();
                }

                // Clean up any stale unclosed shift for this specific counter before opening new shift
                try
                {
                    var unclosed = await GetAllRawUnclosedCountersAsync();
                    var existingForCounter = unclosed.Where(s => s.cntcode == request.cntcode && (request.bhcode == 0 || s.bhcode == request.bhcode || s.bhcode == null)).ToList();
                    foreach (var oldShift in existingForCounter)
                    {
                        Console.WriteLine($"[OpenShiftAsync] Proactively clearing old shift {oldShift.cnttid} on Counter {request.cntcode}");
                        var closed = await ForceCloseCounterShiftAsync(oldShift.cnttid, oldShift.planned_to ?? DateTime.UtcNow, "AUTO");
                        if (!closed)
                        {
                            await DeleteCounterTimingAsync(oldShift.cnttid);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[OpenShiftAsync] Pre-close check notice: {ex.Message}");
                }

                var client = GetClient();
                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(request, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                Console.WriteLine("--- OPEN SHIFT JSON PAYLOAD ---");
                Console.WriteLine(jsonPayload);

                var response = await client.PostAsJsonAsync("api/HmsBilling/counter/open-shift", request);
                var rawResponse = await response.Content.ReadAsStringAsync();
                Console.WriteLine("--- OPEN SHIFT API RESPONSE ---");
                Console.WriteLine(rawResponse);

                // If backend returned active shift conflict, force-close the blocker and retry
                if (rawResponse.Contains("operational", StringComparison.OrdinalIgnoreCase) ||
                    rawResponse.Contains("active shift counter", StringComparison.OrdinalIgnoreCase) ||
                    rawResponse.Contains("already open", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("[OpenShiftAsync] Backend indicated active shift conflict. Forcing cleanup of blocking shift and re-attempting open...");
                    try
                    {
                        var unclosedAfter = await GetAllRawUnclosedCountersAsync();
                        var blockers = unclosedAfter.Where(s => s.cntcode == request.cntcode).ToList();
                        foreach (var blocker in blockers)
                        {
                            var closed = await ForceCloseCounterShiftAsync(blocker.cnttid, DateTime.UtcNow, "AUTO");
                            if (!closed)
                            {
                                await DeleteCounterTimingAsync(blocker.cnttid);
                            }
                        }

                        var retryResponse = await client.PostAsJsonAsync("api/HmsBilling/counter/open-shift", request);
                        var retryRaw = await retryResponse.Content.ReadAsStringAsync();
                        Console.WriteLine("--- OPEN SHIFT RETRY API RESPONSE ---");
                        Console.WriteLine(retryRaw);
                        if (retryResponse.IsSuccessStatusCode)
                        {
                            await ClearCounterCacheAsync();
                        }
                        return retryRaw;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[OpenShiftAsync] Retry cleanup notice: {ex.Message}");
                    }
                }

                if (response.IsSuccessStatusCode)
                {
                    await ClearCounterCacheAsync();
                }
                return rawResponse;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error opening shift: {ex.Message}");
                return $"Error|{ex.Message}";
            }
        }

        public async Task<string> CloseShiftAsync(CloseShiftRequest request)
        {
            try
            {
                LabSettingModel? labSetting = await GetLabSettingInternalAsync();

                bool isFixedMode = string.Equals(labSetting?.shift_timing_mode, "FIXED", StringComparison.OrdinalIgnoreCase)
                                   || string.Equals(request.close_type, "FIXED", StringComparison.OrdinalIgnoreCase);

                if (isFixedMode && !string.Equals(request.close_type, "AUTO", StringComparison.OrdinalIgnoreCase))
                {
                    return "{\"message\": \"The fixed timing shift cannot be closed manually. It will close automatically at the configured time or at midnight (12:00 AM).\", \"status\": \"warning\"}";
                }

                if (string.IsNullOrWhiteSpace(request.close_type))
                {
                    request.close_type = !string.IsNullOrWhiteSpace(labSetting?.shift_timing_mode)
                        ? labSetting.shift_timing_mode
                        : "VARIABLE";
                }

                if (!request.todate.HasValue)
                {
                    request.todate = DateTime.UtcNow;
                }

                var client = GetClient();
                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(request, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                Console.WriteLine("--- CLOSE SHIFT JSON PAYLOAD ---");
                Console.WriteLine(jsonPayload);

                var response = await client.PostAsJsonAsync("api/HmsBilling/counter/close-shift", request);
                var rawResponse = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"--- CLOSE SHIFT API RESPONSE ({response.StatusCode}): {rawResponse} ---");

                if (response.IsSuccessStatusCode)
                {
                    await ClearCounterCacheAsync();
                    return rawResponse;
                }

                // If backend close-shift rejected (in variable mode), fallback to direct counter update
                if (Guid.TryParse(request.cnttid, out var parsedGuid))
                {
                    Console.WriteLine($"[CloseShiftAsync] Standard close-shift returned {response.StatusCode}. Attempting direct counter close fallback for {parsedGuid}...");
                    var closed = await ForceCloseCounterShiftAsync(parsedGuid, request.todate, request.close_type ?? "MANUAL");
                    if (closed)
                    {
                        return "{\"message\": \"Counter shift safely shut down.\", \"status\": \"success\"}";
                    }
                }

                return rawResponse;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error closing shift: {ex.Message}");
                if (Guid.TryParse(request.cnttid, out var parsedGuid))
                {
                    try
                    {
                        var closed = await ForceCloseCounterShiftAsync(parsedGuid, request.todate, request.close_type ?? "MANUAL");
                        if (closed)
                        {
                            return "{\"message\": \"Counter shift safely shut down.\", \"status\": \"success\"}";
                        }
                    }
                    catch { }
                }
                return $"Error|{ex.Message}";
            }
        }

        public async Task<BillNoListResponse?> ListBillNoConfigsAsync(BillNoListRequest request)
        {
            try
            {
                var response = await GetClient().PostAsJsonAsync("api/HmsBilling/billno/list", request);
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<BillNoListResponse>();
                }
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching bill no configs list: {ex.Message}");
                return null;
            }
        }

        public async Task<BillNoConfig?> GetBillNoConfigAsync(int bncode)
        {
            try
            {
                var response = await GetClient().GetAsync($"api/HmsBilling/billno/{bncode}");
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<BillNoConfig>();
                }
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching bill no config: {ex.Message}");
                return null;
            }
        }

        public async Task<string> CreateBillNoConfigAsync(BillNoConfig model)
        {
            try
            {
                var response = await GetClient().PostAsJsonAsync("api/HmsBilling/billno/create", model);
                var rawResponse = await response.Content.ReadAsStringAsync();
                return rawResponse;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating bill no config: {ex.Message}");
                return $"Error|{ex.Message}";
            }
        }

        public async Task<BackendSaveResult> CreateBillNoConfigWithResultAsync(BillNoConfig model)
        {
            using var response = await GetClient().PostAsJsonAsync("api/HmsBilling/billno/create", model);
            return await BackendSaveResult.FromResponseAsync(response);
        }

        public async Task<string> UpdateBillNoConfigAsync(BillNoConfig model)
        {
            try
            {
                var response = await GetClient().PostAsJsonAsync("api/HmsBilling/billno/update", model);
                var rawResponse = await response.Content.ReadAsStringAsync();
                return rawResponse;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating bill no config: {ex.Message}");
                return $"Error|{ex.Message}";
            }
        }

        public async Task<BackendSaveResult> UpdateBillNoConfigWithResultAsync(BillNoConfig model)
        {
            using var response = await GetClient().PostAsJsonAsync("api/HmsBilling/billno/update", model);
            return await BackendSaveResult.FromResponseAsync(response);
        }

        public async Task<string> DeleteBillNoConfigAsync(int bncode, int usercode)
        {
            try
            {
                var payload = new BillNoDeleteRequest { bncode = bncode, usercode = usercode };
                var response = await GetClient().PostAsJsonAsync("api/HmsBilling/billno/delete", payload);
                var rawResponse = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"--- BillNo Delete Response (bncode={bncode}) ---");
                Console.WriteLine(rawResponse);
                Console.WriteLine("------------------------------------------------");
                return rawResponse;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting bill no config: {ex.Message}");
                return $"Error|{ex.Message}";
            }
        }

        public async Task<List<CounterTimingDto>> GetOpenCountersAsync(bool returnAllUnclosed = false, string? tenantCode = null, bool forceRefresh = false)
        {
            bool requestFailed = false;
            bool networkConnectionErrorOccurred = false;
            try
            {
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                var todayIstStr = DateTime.UtcNow.ToIndianTime().ToString("yyyy-MM-dd");

                List<CounterTimingDto>? cachedUnclosed = null;
                if (!forceRefresh)
                {
                    if (_cachedRawUnclosedCounters != null &&
                        string.Equals(_cachedRawTenantCode, effectiveTenant, StringComparison.OrdinalIgnoreCase) &&
                        _cachedRawSessionDate == todayIstStr)
                    {
                        cachedUnclosed = _cachedRawUnclosedCounters;
                    }
                    else if (_sessionStorage != null)
                    {
                        try
                        {
                            var stored = await _sessionStorage.GetAsync<CachedCounterTimingEntry>("CachedCounterTiming");
                            if (stored.Success && stored.Value?.UnclosedShifts != null &&
                                string.Equals(stored.Value.TenantCode, effectiveTenant, StringComparison.OrdinalIgnoreCase) &&
                                stored.Value.SessionDate == todayIstStr)
                            {
                                cachedUnclosed = stored.Value.UnclosedShifts;
                                _cachedRawUnclosedCounters = cachedUnclosed;
                                _cachedRawTenantCode = effectiveTenant;
                                _cachedRawSessionDate = todayIstStr;
                            }
                        }
                        catch { }
                    }
                }

                if (cachedUnclosed != null)
                {
                    if (returnAllUnclosed)
                    {
                        return cachedUnclosed;
                    }

                    LabSettingModel? cachedSetting = await GetLabSettingInternalAsync();
                    var cachedNowUtc = DateTime.UtcNow;
                    var cachedNowIndian = cachedNowUtc.ToIndianTime();
                    var filteredActive = new List<CounterTimingDto>();
                    foreach (var shift in cachedUnclosed)
                    {
                        if (!IsShiftExpired(shift, cachedSetting, cachedNowIndian, cachedNowUtc))
                        {
                            filteredActive.Add(shift);
                        }
                    }

                    _lastKnownActiveShifts = filteredActive;
                    _lastShiftFetchTime = DateTime.UtcNow;
                    return filteredActive;
                }

                var client = GetClient(effectiveTenant);

                List<CounterTimingDto>? rawCounters = null;
                var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                try
                {
                    var response = await client.GetAsync(BuildCounterTimingGetEndpoint(todayIstStr));
                    if (response.IsSuccessStatusCode)
                    {
                        var rawJson = await response.Content.ReadAsStringAsync();
                        if (!string.IsNullOrWhiteSpace(rawJson))
                        {
                            using var doc = System.Text.Json.JsonDocument.Parse(rawJson);
                            if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array)
                            {
                                rawCounters = System.Text.Json.JsonSerializer.Deserialize<List<CounterTimingDto>>(rawJson, options);
                            }
                            else if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                            {
                                if (doc.RootElement.TryGetProperty("data", out var dataProp))
                                    rawCounters = System.Text.Json.JsonSerializer.Deserialize<List<CounterTimingDto>>(dataProp.GetRawText(), options);
                                else if (doc.RootElement.TryGetProperty("value", out var valProp))
                                    rawCounters = System.Text.Json.JsonSerializer.Deserialize<List<CounterTimingDto>>(valProp.GetRawText(), options);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    requestFailed = true;
                    networkConnectionErrorOccurred = IsNetworkConnectionFailure(ex);
                    Console.WriteLine($"[GetOpenCountersAsync] Error fetching from api/CounterTiming/get: {ex.Message}");
                }

                if (requestFailed)
                {
                    if (networkConnectionErrorOccurred)
                    {
                        ShowNetworkConnectionWarning("Network connection error: Unable to connect to server. Please check your network connection.");
                    }

                    // Return cached active shifts if available so transient network errors do not falsely indicate counters are closed
                    if (_lastKnownActiveShifts != null && (DateTime.UtcNow - _lastShiftFetchTime).TotalHours < 12)
                    {
                        return _lastKnownActiveShifts;
                    }

                    return new List<CounterTimingDto>();
                }

                if (rawCounters != null)
                {
                    var unclosedShifts = rawCounters.Where(s => s.todate == null).ToList();

                    _cachedRawUnclosedCounters = unclosedShifts;
                    _cachedRawTenantCode = effectiveTenant;
                    _cachedRawSessionDate = todayIstStr;
                    if (_sessionStorage != null)
                    {
                        try
                        {
                            await _sessionStorage.SetAsync("CachedCounterTiming", new CachedCounterTimingEntry
                            {
                                TenantCode = effectiveTenant,
                                SessionDate = todayIstStr,
                                UnclosedShifts = unclosedShifts
                            });
                        }
                        catch { }
                    }

                    if (returnAllUnclosed)
                    {
                        return unclosedShifts;
                    }

                    LabSettingModel? labSetting = await GetLabSettingInternalAsync();

                    var nowUtc = DateTime.UtcNow;
                    var nowIndian = nowUtc.ToIndianTime();

                    var activeShifts = new List<CounterTimingDto>();

                    foreach (var shift in unclosedShifts)
                    {
                        bool isExpired = IsShiftExpired(shift, labSetting, nowIndian, nowUtc);
                        if (!isExpired)
                        {
                            activeShifts.Add(shift);
                        }
                    }

                    _lastKnownActiveShifts = activeShifts;
                    _lastShiftFetchTime = DateTime.UtcNow;

                    return activeShifts;
                }

                _lastKnownActiveShifts = new List<CounterTimingDto>();
                _lastShiftFetchTime = DateTime.UtcNow;
                return new List<CounterTimingDto>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching open counters: {ex.Message}");
                if (IsNetworkConnectionFailure(ex))
                {
                    ShowNetworkConnectionWarning("Network connection error: Please check your network connection.");
                }
                return _lastKnownActiveShifts ?? new List<CounterTimingDto>();
            }
        }

        private static bool IsNetworkConnectionFailure(Exception exception)
        {
            for (Exception? current = exception; current != null; current = current.InnerException)
            {
                if (current is HttpRequestException || current is System.Net.Sockets.SocketException)
                    return true;
            }

            return false;
        }

        private void ShowNetworkConnectionWarning(string message)
        {
            if ((DateTime.UtcNow - _lastNetworkWarningTime).TotalSeconds <= 15)
                return;

            _lastNetworkWarningTime = DateTime.UtcNow;
            _toastService?.ShowWarning(message);
        }

        public static bool IsShiftExpired(CounterTimingDto shift, LabSettingModel? setting, DateTime nowIndian, DateTime nowUtc)
        {
            if (shift == null) return true;
            if (shift.todate != null) return true;

            var shiftFromIndian = (shift.fromdate ?? shift.counterdate ?? nowIndian).ToIndianTime();
            var shiftOpenDateIndian = shiftFromIndian.Date;

            // 0. If the shift date is strictly in the past, it has expired (a past day's shift is never open today)
            if (shiftOpenDateIndian < nowIndian.Date)
            {
                return true;
            }

            // 1. Check if planned_to is set on shift record
            if (shift.planned_to.HasValue)
            {
                var planned = shift.planned_to.Value;
                var plannedUtc = planned.Kind == DateTimeKind.Utc ? planned : DateTime.SpecifyKind(planned, DateTimeKind.Utc);
                var plannedIndian = planned.ToIndianTime();

                if (nowUtc >= plannedUtc || nowIndian >= plannedIndian)
                {
                    return true;
                }
            }

            // 2. Check if LabSetting or shift is configured in FIXED mode
            string shiftMode = shift.shift_mode ?? setting?.shift_timing_mode ?? "VARIABLE";
            if (string.Equals(shiftMode, "FIXED", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(setting?.shift_timing_mode, "FIXED", StringComparison.OrdinalIgnoreCase))
            {
                string? endTimeStr = setting?.shift_end_time;
                if (TryParseShiftEndTime(endTimeStr, out var endTime))
                {
                    var fixedEndDateTime = shiftOpenDateIndian.Add(endTime);

                    if (shiftFromIndian < fixedEndDateTime)
                    {
                        // Shift opened before fixed end time -> ends at the fixed time
                        if (nowIndian >= fixedEndDateTime)
                        {
                            return true;
                        }
                    }
                    else
                    {
                        // Shift opened at or after fixed end time -> ends at 12:00 AM midnight
                        var midnight = shiftOpenDateIndian.AddDays(1).Date;
                        if (nowIndian >= midnight)
                        {
                            return true;
                        }
                    }
                }
                else
                {
                    // If no fixed timing is set, the shift should close at 12:00 AM midnight
                    var midnight = shiftOpenDateIndian.AddDays(1).Date;
                    if (nowIndian >= midnight)
                    {
                        return true;
                    }
                }
            }
            else
            {
                // 3. Variable mode: ends at 12:00 AM midnight of the shift day
                var universalMidnight = shiftOpenDateIndian.AddDays(1).Date;
                if (nowIndian >= universalMidnight)
                {
                    return true;
                }
            }

            return false;
        }

        public async Task<CounterTimingDto?> GetOpenShiftAsync(int bhcode, int cntcode)
        {
            try
            {
                var openCounters = await GetOpenCountersAsync();
                return openCounters.FirstOrDefault(s => s.cntcode == cntcode && (bhcode == 0 || s.bhcode == null || s.bhcode == 0 || s.bhcode == bhcode));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching open shift for BH {bhcode}, Cnt {cntcode}: {ex.Message}");
                return null;
            }
        }

        public async Task<List<UnbilledChargeSummary>> GetUnbilledChargesByVisitAsync(string? opvisitid = null, Guid? ip_id = null)
        {
            try
            {
                var queryParams = new List<string>();
                if (ip_id.HasValue && ip_id.Value != Guid.Empty)
                {
                    queryParams.Add($"ip_id={ip_id.Value}");
                }
                if (!string.IsNullOrEmpty(opvisitid))
                {
                    queryParams.Add($"opvisitid={Uri.EscapeDataString(opvisitid)}");
                }

                var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";
                var rawJson = await GetClient().GetStringAsync($"api/UnbilledCharges/by-visit{queryString}");
                return ParseUnbilledChargeSummaryList(rawJson);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching unbilled charges: {ex.Message}");
                return new List<UnbilledChargeSummary>();
            }
        }

        public async Task<List<UnbilledChargeSummary>> GetUnlinkedOtUnbilledChargesByCustomerAsync(decimal custid)
        {
            if (custid <= 0)
            {
                return new List<UnbilledChargeSummary>();
            }

            var customerId = Uri.EscapeDataString(custid.ToString(System.Globalization.CultureInfo.InvariantCulture));
            var rawJson = await GetClient().GetStringAsync(
                $"api/UnbilledCharges/by-customer?custid={customerId}&only_unlinked_ot=true");
            return ParseUnbilledChargeSummaryList(rawJson);
        }

        public async Task<List<UnbilledChargeSummary>> GetAllUnbilledChargesAsync(
            string? op_id = null,
            string? ip_id = null,
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            try
            {
                var queryParams = new List<string>();
                if (!string.IsNullOrEmpty(ip_id))
                {
                    queryParams.Add($"ip_id={Uri.EscapeDataString(ip_id)}");
                }
                if (!string.IsNullOrEmpty(op_id))
                {
                    queryParams.Add($"op_id={Uri.EscapeDataString(op_id)}");
                }
                if (fromDate.HasValue)
                {
                    queryParams.Add($"from_date={fromDate.Value:yyyy-MM-dd}");
                    queryParams.Add($"to_date={(toDate ?? fromDate.Value):yyyy-MM-dd}");
                }

                var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";
                var rawJson = await GetClient().GetStringAsync($"api/UnbilledCharges/get-all{queryString}");
                return ParseUnbilledChargeSummaryList(rawJson);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching all unbilled charges: {ex.Message}");
                return new List<UnbilledChargeSummary>();
            }
        }

        public async Task<string> AddUnbilledConsultationAsync(AddUnbilledConsultationRequest request)
        {
            try
            {
                var response = await GetClient().PostAsJsonAsync("api/UnbilledCharges/add-consultation", request);
                var rawResponse = await response.Content.ReadAsStringAsync();
                return rawResponse;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding unbilled consultation: {ex.Message}");
                return $"Error|{ex.Message}";
            }
        }

        public async Task<List<UnbilledChargeSummary>> GetIpRoomRentSummaryAsync(Guid ipId)
        {
            try
            {
                var rawJson = await GetClient().GetStringAsync($"api/UnbilledCharges/ip-room-rent-summary?ip_id={ipId}");
                return ParseUnbilledChargeSummaryList(rawJson);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching IP room rent summary: {ex.Message}");
                return new List<UnbilledChargeSummary>();
            }
        }

        public async Task<bool> UpdateUnbilledChargeAsync(UpdateUnbilledChargeRequest request)
        {
            try
            {
                if (request == null || string.IsNullOrWhiteSpace(request.unbilledid))
                {
                    Console.WriteLine("[UpdateUnbilledCharge] Error: unbilledid is missing or request is null.");
                    return false;
                }

                var options = new System.Text.Json.JsonSerializerOptions 
                { 
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                    WriteIndented = true
                };

                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(request, options);

                Console.WriteLine("=================================================");
                Console.WriteLine($"[UpdateUnbilledCharge] Calling POST api/UnbilledCharges/update");
                Console.WriteLine($"[UpdateUnbilledCharge] Payload:\n{jsonPayload}");
                Console.WriteLine("=================================================");

                var content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json");
                var response = await GetClient().PostAsync("api/UnbilledCharges/update", content);
                var responseBody = await response.Content.ReadAsStringAsync();

                Console.WriteLine($"[UpdateUnbilledCharge] Response Status: {(int)response.StatusCode} ({response.StatusCode})");
                Console.WriteLine($"[UpdateUnbilledCharge] Response Body: {responseBody}");
                Console.WriteLine("=================================================");

                if (response.IsSuccessStatusCode)
                {
                    return true;
                }

                // Fallback to PUT if POST is not allowed
                if (response.StatusCode == System.Net.HttpStatusCode.MethodNotAllowed || 
                    response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    var putContent = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json");
                    var putResponse = await GetClient().PutAsync("api/UnbilledCharges/update", putContent);
                    var putResponseBody = await putResponse.Content.ReadAsStringAsync();
                    Console.WriteLine($"[UpdateUnbilledCharge] PUT Response Status: {(int)putResponse.StatusCode} ({putResponse.StatusCode})");
                    Console.WriteLine($"[UpdateUnbilledCharge] PUT Response Body: {putResponseBody}");
                    if (putResponse.IsSuccessStatusCode) return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UpdateUnbilledCharge] Error updating unbilled charge: {ex.Message}");
                return false;
            }
        }

        public async Task<DiscardUnbilledResult?> DiscardUnbilledChargesAsync(List<string> unbilledIds)
        {
            try
            {
                if (unbilledIds == null || unbilledIds.Count == 0)
                {
                    Console.WriteLine("[DiscardUnbilledCharges] No unbilled IDs provided.");
                    return new DiscardUnbilledResult();
                }

                var request = new DiscardUnbilledChargesRequest
                {
                    unbilledids = unbilledIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList()
                };

                if (request.unbilledids.Count == 0)
                {
                    return new DiscardUnbilledResult();
                }

                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(request);

                Console.WriteLine("=================================================");
                Console.WriteLine($"[DiscardUnbilledCharges] Calling POST api/UnbilledCharges/discard");
                Console.WriteLine($"[DiscardUnbilledCharges] Payload: {jsonPayload}");
                Console.WriteLine("=================================================");

                var content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json");
                var response = await GetClient().PostAsync("api/UnbilledCharges/discard", content);
                var responseBody = await response.Content.ReadAsStringAsync();

                Console.WriteLine($"[DiscardUnbilledCharges] Response Status: {(int)response.StatusCode} ({response.StatusCode})");
                Console.WriteLine($"[DiscardUnbilledCharges] Response Body: {responseBody}");
                Console.WriteLine("=================================================");

                if (response.IsSuccessStatusCode && !string.IsNullOrWhiteSpace(responseBody))
                {
                    var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                    // 1. Try parsing wrapper { message: "...", result: { ... } }
                    try
                    {
                        var wrapped = System.Text.Json.JsonSerializer.Deserialize<DiscardUnbilledResponse>(responseBody, options);
                        if (wrapped?.result != null && (wrapped.result.requested > 0 || wrapped.result.discarded > 0 || (wrapped.result.discarded_ids != null && wrapped.result.discarded_ids.Any()) || (wrapped.result.skipped != null && wrapped.result.skipped.Any())))
                        {
                            return wrapped.result;
                        }

                        // Also try Newtonsoft if System.Text.Json was empty
                        var nWrapped = Newtonsoft.Json.JsonConvert.DeserializeObject<DiscardUnbilledResponse>(responseBody);
                        if (nWrapped?.result != null && (nWrapped.result.requested > 0 || nWrapped.result.discarded > 0 || (nWrapped.result.discarded_ids != null && nWrapped.result.discarded_ids.Any())))
                        {
                            return nWrapped.result;
                        }
                    }
                    catch { }

                    // 2. Try parsing direct DiscardUnbilledResult { requested: 1, discarded: 1, ... }
                    try
                    {
                        var direct = System.Text.Json.JsonSerializer.Deserialize<DiscardUnbilledResult>(responseBody, options);
                        if (direct != null && (direct.requested > 0 || direct.discarded > 0 || (direct.discarded_ids != null && direct.discarded_ids.Any())))
                        {
                            return direct;
                        }
                    }
                    catch { }

                    // 3. Fallback: If 200 OK and response contains "Discarded", construct successful result
                    if (responseBody.Contains("Discarded", StringComparison.OrdinalIgnoreCase))
                    {
                        return new DiscardUnbilledResult
                        {
                            requested = request.unbilledids.Count,
                            discarded = request.unbilledids.Count,
                            discarded_ids = request.unbilledids
                        };
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DiscardUnbilledCharges] Error discarding unbilled charges: {ex.Message}");
                return null;
            }
        }

        public async Task<DiscardUnbilledResult?> DiscardUnbilledChargeAsync(string unbilledId)
        {
            if (string.IsNullOrWhiteSpace(unbilledId)) return null;
            return await DiscardUnbilledChargesAsync(new List<string> { unbilledId });
        }

        private List<UnbilledChargeSummary> ParseUnbilledChargeSummaryList(string? rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson))
                return new List<UnbilledChargeSummary>();

            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(rawJson);
                var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    return System.Text.Json.JsonSerializer.Deserialize<List<UnbilledChargeSummary>>(rawJson, options) ?? new();
                }
                else if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    if (doc.RootElement.TryGetProperty("value", out var valueProp) && valueProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        return System.Text.Json.JsonSerializer.Deserialize<List<UnbilledChargeSummary>>(valueProp.GetRawText(), options) ?? new();
                    }
                    if (doc.RootElement.TryGetProperty("data", out var dataProp) && dataProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        return System.Text.Json.JsonSerializer.Deserialize<List<UnbilledChargeSummary>>(dataProp.GetRawText(), options) ?? new();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing unbilled charges JSON: {ex.Message}");
            }
            return new List<UnbilledChargeSummary>();
        }

        public async Task<BillingSummaryCombinedResponse?> GetBillingSummaryCombinedAsync(int custId, string? opNo = null, string? ipNo = null)
        {
            try
            {
                var queryParams = new List<string> { $"custid={custId}" };
                if (!string.IsNullOrWhiteSpace(opNo))
                {
                    queryParams.Add($"op_no={Uri.EscapeDataString(opNo.Trim())}");
                }
                if (!string.IsNullOrWhiteSpace(ipNo))
                {
                    queryParams.Add($"ip_no={Uri.EscapeDataString(ipNo.Trim())}");
                }

                string url = $"api/BillingSummary/combined?{string.Join("&", queryParams)}";
                Console.WriteLine($"[HmsBillingService] Calling: {url}");

                var client = GetClient();
                var response = await client.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var rawJson = await response.Content.ReadAsStringAsync();
                    return System.Text.Json.JsonSerializer.Deserialize<BillingSummaryCombinedResponse>(rawJson, options);
                }
                else
                {
                    var err = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"[HmsBillingService] GetBillingSummaryCombinedAsync failed ({response.StatusCode}): {err}");
                }
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[HmsBillingService] Error fetching combined billing summary: {ex.Message}");
                return null;
            }
        }

        public async Task<(bool Success, string Message, string RawResponse)> AutoBillOpAsync(AutoBillOpRequest request, string? tenantCode = null, string? authToken = null)
        {
            try
            {
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                var effectiveAuth = !string.IsNullOrWhiteSpace(authToken) ? authToken : _session?.AuthToken;
                var client = GetClient(effectiveTenant);

                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(
                    request,
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                Console.WriteLine(
                    $"[AutoBillOpAsync] POST api/HmsBilling/auto-bill-op | Tenant: {effectiveTenant} | Payload:{Environment.NewLine}{jsonPayload}");

                using var reqMsg = new HttpRequestMessage(HttpMethod.Post, "api/HmsBilling/auto-bill-op");
                reqMsg.Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json");

                if (!string.IsNullOrEmpty(effectiveTenant))
                {
                    reqMsg.Headers.Remove("tenant_code");
                    reqMsg.Headers.Remove("tenantcode");
                    reqMsg.Headers.Remove("tenant-code");
                    reqMsg.Headers.TryAddWithoutValidation("tenant_code", effectiveTenant);
                    reqMsg.Headers.TryAddWithoutValidation("tenantcode", effectiveTenant);
                    reqMsg.Headers.TryAddWithoutValidation("tenant-code", effectiveTenant);
                }

                if (!string.IsNullOrEmpty(effectiveAuth))
                {
                    reqMsg.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", effectiveAuth);
                }

                var response = await client.SendAsync(reqMsg);
                var rawResponse = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[AutoBillOpAsync] Response Status: {(int)response.StatusCode} ({response.StatusCode}) | Body: {rawResponse}");

                string message = string.Empty;
                bool isSuccess = response.IsSuccessStatusCode;

                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(rawResponse);
                    var root = doc.RootElement;
                    if (root.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        if (root.TryGetProperty("message", out var msgProp) && msgProp.ValueKind == System.Text.Json.JsonValueKind.String)
                        {
                            message = msgProp.GetString() ?? "";
                        }
                        else if (root.TryGetProperty("error", out var errProp) && errProp.ValueKind == System.Text.Json.JsonValueKind.String)
                        {
                            message = errProp.GetString() ?? "";
                        }
                        else if (root.TryGetProperty("msg", out var mProp) && mProp.ValueKind == System.Text.Json.JsonValueKind.String)
                        {
                            message = mProp.GetString() ?? "";
                        }

                        if (root.TryGetProperty("success", out var succProp))
                        {
                            if (succProp.ValueKind == System.Text.Json.JsonValueKind.False) isSuccess = false;
                            else if (succProp.ValueKind == System.Text.Json.JsonValueKind.True) isSuccess = true;
                        }
                        else if (root.TryGetProperty("status", out var statProp) && statProp.ValueKind == System.Text.Json.JsonValueKind.String)
                        {
                            var statStr = statProp.GetString() ?? "";
                            if (string.Equals(statStr, "error", StringComparison.OrdinalIgnoreCase) || string.Equals(statStr, "fail", StringComparison.OrdinalIgnoreCase))
                                isSuccess = false;
                            else if (string.Equals(statStr, "success", StringComparison.OrdinalIgnoreCase))
                                isSuccess = true;
                        }
                    }
                }
                catch
                {
                    message = rawResponse;
                }

                if (string.IsNullOrWhiteSpace(message))
                {
                    message = isSuccess ? "Auto bill generated successfully and moved to cash counter!" : $"Failed with HTTP {(int)response.StatusCode}: {response.ReasonPhrase}";
                }

                return (isSuccess, message, rawResponse);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AutoBillOpAsync] Error: {ex.Message}");
                return (false, $"Error: {ex.Message}", string.Empty);
            }
        }

        public async Task<HmsPayModeCollectionResponse?> GetPayModeCollectionReportAsync(
            DateTime fromDate, 
            DateTime toDate, 
            int? bhCode = null, 
            int? cntCode = null, 
            string? tenantCode = null, 
            string? authToken = null)
        {
            try
            {
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                var effectiveAuth = !string.IsNullOrWhiteSpace(authToken) ? authToken : _session?.AuthToken;
                var client = GetClient(effectiveTenant);

                string fromStr = fromDate.ToString("yyyy-MM-dd");
                string toStr = toDate.ToString("yyyy-MM-dd");
                var queryParams = new List<string>
                {
                    $"fromdate={fromStr}",
                    $"todate={toStr}"
                };
                if (bhCode.HasValue && bhCode.Value > 0)
                {
                    queryParams.Add($"bhcode={bhCode.Value}");
                }
                if (cntCode.HasValue && cntCode.Value > 0)
                {
                    queryParams.Add($"cntcode={cntCode.Value}");
                }

                string url = $"api/HmsBilling/reports/paymode-collection?{string.Join("&", queryParams)}";
                Console.WriteLine($"[HmsBillingService] Calling paymode collection: {url}");

                var baseAddress = client.BaseAddress?.ToString().TrimEnd('/') ?? "";
                var fullUrl = !string.IsNullOrEmpty(baseAddress) ? $"{baseAddress}/{url.TrimStart('/')}" : url;
                Console.WriteLine($"[HmsBillingService] Calling paymode collection on {fullUrl}");

                using var reqMsg = new HttpRequestMessage(HttpMethod.Get, fullUrl);
                if (!string.IsNullOrEmpty(effectiveTenant))
                {
                    reqMsg.Headers.TryAddWithoutValidation("tenant_code", effectiveTenant);
                    reqMsg.Headers.TryAddWithoutValidation("tenantcode", effectiveTenant);
                    reqMsg.Headers.TryAddWithoutValidation("tenant-code", effectiveTenant);
                }
                if (!string.IsNullOrEmpty(effectiveAuth))
                {
                    reqMsg.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", effectiveAuth);
                }

                using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(15));
                var response = await client.SendAsync(reqMsg, cts.Token);
                string? rawJson = null;
                if (response.IsSuccessStatusCode)
                {
                    rawJson = await response.Content.ReadAsStringAsync();
                }
                else
                {
                    Console.WriteLine($"[HmsBillingService] Paymode request to {fullUrl} returned {response.StatusCode}");
                }

                if (response != null && response.IsSuccessStatusCode && !string.IsNullOrWhiteSpace(rawJson))
                {
                    var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var result = System.Text.Json.JsonSerializer.Deserialize<HmsPayModeCollectionResponse>(rawJson, options);
                    if (result != null)
                    {
                        if (result.grand_total <= 0)
                        {
                            if (result.by_paymode != null && result.by_paymode.Any())
                            {
                                result.grand_total = result.by_paymode.Sum(b => b.total);
                            }
                            else if (result.items != null && result.items.Any())
                            {
                                result.grand_total = result.items.Sum(i => i.total_collected);
                            }
                        }

                        if (result.net_total <= 0 && result.grand_total > 0)
                        {
                            result.net_total = result.grand_total - result.advance_refunded;
                        }

                        if (result.total_receipts <= 0)
                        {
                            if (result.details != null && result.details.Any())
                            {
                                result.total_receipts = result.details.Sum(d => d.receipt_count);
                            }
                            else if (result.items != null && result.items.Any())
                            {
                                result.total_receipts = result.items.Sum(i => i.receipt_count);
                            }
                        }

                        // Synchronize items from by_paymode if items is empty
                        if ((result.items == null || !result.items.Any()) && result.by_paymode != null && result.by_paymode.Any())
                        {
                            double effectiveTotal = result.net_total > 0 ? result.net_total : result.grand_total;
                            result.items = result.by_paymode.Select(bp => new HmsPayModeCollectionRow
                            {
                                paymode_name = bp.paymode,
                                total_collected = bp.total,
                                receipt_count = result.details?.Where(d => string.Equals(d.paymode, bp.paymode, StringComparison.OrdinalIgnoreCase)).Sum(d => d.receipt_count) ?? 0,
                                bill_count = result.details?.Where(d => string.Equals(d.paymode, bp.paymode, StringComparison.OrdinalIgnoreCase)).Sum(d => d.bill_count) ?? 0,
                                percentage = effectiveTotal > 0 ? Math.Round((bp.total / effectiveTotal) * 100, 2) : 0
                            }).ToList();
                        }
                        else if (result.items != null && result.items.Any())
                        {
                            double effectiveTotal = result.net_total > 0 ? result.net_total : result.grand_total;
                            if (effectiveTotal > 0)
                            {
                                foreach (var item in result.items)
                                {
                                    if (item.percentage <= 0 && item.total_collected > 0)
                                    {
                                        item.percentage = Math.Round((item.total_collected / effectiveTotal) * 100, 2);
                                    }
                                }
                            }
                        }
                        return result;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[HmsBillingService] Error fetching paymode collection report: {ex.Message}");
            }
            return null;
        }

        public async Task<HmsOpCategoryCollectionResponse?> GetOpCategoryCollectionReportAsync(
            DateTime fromDate,
            DateTime toDate,
            int? bhCode = null,
            int? cntCode = null,
            int? dCode = null,
            string? tenantCode = null,
            string? authToken = null)
        {
            try
            {
                var effectiveTenant = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
                var effectiveAuth = !string.IsNullOrWhiteSpace(authToken) ? authToken : _session?.AuthToken;
                var client = GetClient(effectiveTenant);

                string fromStr = fromDate.ToString("yyyy-MM-dd");
                string toStr = toDate.ToString("yyyy-MM-dd");
                var queryParams = new List<string>
                {
                    $"fromdate={fromStr}",
                    $"todate={toStr}"
                };
                if (bhCode.HasValue && bhCode.Value > 0)
                {
                    queryParams.Add($"bhcode={bhCode.Value}");
                }
                if (cntCode.HasValue && cntCode.Value > 0)
                {
                    queryParams.Add($"cntcode={cntCode.Value}");
                }
                if (dCode.HasValue && dCode.Value > 0)
                {
                    queryParams.Add($"dcode={dCode.Value}");
                }

                string url = $"api/HmsBilling/reports/op-category-collection?{string.Join("&", queryParams)}";
                Console.WriteLine($"[HmsBillingService] Calling op category collection: {url}");

                var baseAddress = client.BaseAddress?.ToString().TrimEnd('/') ?? "";
                var fullUrl = !string.IsNullOrEmpty(baseAddress) ? $"{baseAddress}/{url.TrimStart('/')}" : url;
                Console.WriteLine($"[HmsBillingService] Calling op category collection on {fullUrl}");

                using var reqMsg = new HttpRequestMessage(HttpMethod.Get, fullUrl);
                if (!string.IsNullOrEmpty(effectiveTenant))
                {
                    reqMsg.Headers.TryAddWithoutValidation("tenant_code", effectiveTenant);
                    reqMsg.Headers.TryAddWithoutValidation("tenantcode", effectiveTenant);
                    reqMsg.Headers.TryAddWithoutValidation("tenant-code", effectiveTenant);
                }
                if (!string.IsNullOrEmpty(effectiveAuth))
                {
                    reqMsg.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", effectiveAuth);
                }

                using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(15));
                var response = await client.SendAsync(reqMsg, cts.Token);
                string? rawJson = null;
                if (response.IsSuccessStatusCode)
                {
                    rawJson = await response.Content.ReadAsStringAsync();
                }
                else
                {
                    Console.WriteLine($"[HmsBillingService] OP category collection request to {fullUrl} returned {response.StatusCode}");
                }

                if (response != null && response.IsSuccessStatusCode && !string.IsNullOrWhiteSpace(rawJson))
                {
                    var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var result = System.Text.Json.JsonSerializer.Deserialize<HmsOpCategoryCollectionResponse>(rawJson, options);
                    if (result != null)
                    {
                        if (result.total_visits <= 0 && result.visits != null && result.visits.Any())
                        {
                            result.total_visits = result.visits.Count;
                        }
                        if (result.total_net <= 0 && result.categories != null && result.categories.Any())
                        {
                            result.total_net = result.categories.Sum(c => c.net_amount);
                        }
                        if (result.total_collected <= 0 && result.categories != null && result.categories.Any())
                        {
                            result.total_collected = result.categories.Sum(c => c.collected_amount);
                        }
                        if (result.total_due <= 0 && result.categories != null && result.categories.Any())
                        {
                            result.total_due = result.categories.Sum(c => c.due_amount);
                        }
                        if (result.total_gross <= 0 && result.categories != null && result.categories.Any())
                        {
                            result.total_gross = result.categories.Sum(c => c.gross_amount > 0 ? c.gross_amount : c.gross);
                        }
                        if (result.total_discount <= 0 && result.categories != null && result.categories.Any())
                        {
                            result.total_discount = result.categories.Sum(c => c.discount_amount > 0 ? c.discount_amount : c.discount);
                        }
                        return result;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[HmsBillingService] Error fetching op category collection report: {ex.Message}");
            }
            return null;
        }
    }
}

