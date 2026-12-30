using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Booking.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SharedComponents.Rcl.Services;

namespace Booking.Services
{
    public class HmsEstimateService
    {
        private readonly IHttpClientFactory _clientFactory;
        private readonly TenantSessionState? _session;

        public HmsEstimateService(IHttpClientFactory clientFactory, TenantSessionState? session = null)
        {
            _clientFactory = clientFactory;
            _session = session;
        }

        private HttpClient GetClient(string? tenantCode = null)
        {
            var client = _clientFactory.CreateClient("DoctorApi");
            var tCode = !string.IsNullOrWhiteSpace(tenantCode) ? tenantCode : _session?.TenantCode;
            if (!string.IsNullOrWhiteSpace(tCode))
            {
                client.DefaultRequestHeaders.Remove("tenant_code");
                client.DefaultRequestHeaders.Add("tenant_code", tCode);
                client.DefaultRequestHeaders.Remove("tenantcode");
                client.DefaultRequestHeaders.Add("tenantcode", tCode);
            }
            if (!string.IsNullOrWhiteSpace(_session?.AuthToken))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _session.AuthToken);
            }
            return client;
        }

        public async Task<(bool Success, HmsEstimateMaster? Data, string Message)> SaveEstimateAsync(
            SaveHmsEstimateRequest request,
            string? tenantCode = null)
        {
            try
            {
                var action = request.estimateid.HasValue && request.estimateid.Value > 0 ? "UPDATE" : "INSERT";
                var outgoingPayload = new
                {
                    request.estimateid,
                    request.custid,
                    request.ip_id,
                    request.patient_name,
                    request.gender,
                    request.ageyears,
                    request.mobileno,
                    request.dcode,
                    request.validdays,
                    request.discountper,
                    request.discountamount,
                    request.specialdiscount,
                    request.ourdispercentage,
                    request.ourdiscount,
                    request.referral_concession_reason,
                    request.remarks,
                    request.enteredbhcode,
                    request.usercode,
                    request.computercode,
                    items = request.items.Select(i => new
                    {
                        i.sno,
                        i.charge_type,
                        i.item_name,
                        i.tcode,
                        i.item_ref_id,
                        i.unit_rate,
                        i.qty,
                        amount = Math.Round(i.unit_rate * i.qty, 2),
                        i.discount,
                        discount_per = i.discountper,
                        i.gst_per,
                        i.ttid
                    }).ToList()
                };

                var payloadJson = System.Text.Json.JsonSerializer.Serialize(outgoingPayload, new JsonSerializerOptions { WriteIndented = true });
                Console.WriteLine($"[HmsEstimateService] {action} POST api/HmsEstimate/save-estimate Payload:{Environment.NewLine}{payloadJson}");

                using var response = await GetClient(tenantCode).PostAsJsonAsync("api/HmsEstimate/save-estimate", outgoingPayload);
                var raw = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (false, null, ExtractMessage(raw) ?? $"Failed to save estimate ({(int)response.StatusCode}).");
                }

                var master = ParseEstimateObject(raw);
                return (true, master, ExtractMessage(raw) ?? "Estimate saved successfully.");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<HmsEstimateMaster?> GetEstimateByIdAsync(long estimateId, string? tenantCode = null)
        {
            try
            {
                using var response = await GetClient(tenantCode).GetAsync($"api/HmsEstimate/get-estimate/{estimateId}");
                var raw = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode || string.IsNullOrWhiteSpace(raw))
                {
                    return null;
                }
                return ParseEstimateObject(raw);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[HmsEstimateService] GetEstimateByIdAsync error: {ex.Message}");
                return null;
            }
        }

        public async Task<HmsEstimateListResponse> ListEstimatesAsync(
            HmsEstimateFilterRequest filter,
            string? tenantCode = null)
        {
            try
            {
                var payload = new
                {
                    ip_id = filter.ip_id,
                    custid = filter.custid,
                    status = string.IsNullOrWhiteSpace(filter.status) || string.Equals(filter.status, "ALL", StringComparison.OrdinalIgnoreCase)
                        ? null
                        : filter.status,
                    search = string.IsNullOrWhiteSpace(filter.search) ? null : filter.search.Trim(),
                    fromdate = filter.fromdate?.ToString("yyyy-MM-dd"),
                    todate = filter.todate?.ToString("yyyy-MM-dd"),
                    page = filter.page,
                    pagesize = filter.pagesize
                };

                using var response = await GetClient(tenantCode).PostAsJsonAsync("api/HmsEstimate/list-estimates", payload);
                var raw = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode || string.IsNullOrWhiteSpace(raw))
                {
                    return new HmsEstimateListResponse();
                }

                var token = JToken.Parse(raw);
                var result = new HmsEstimateListResponse
                {
                    page = filter.page,
                    pagesize = filter.pagesize
                };

                if (token is JArray arr)
                {
                    result.data = arr.ToObject<List<HmsEstimateMaster>>() ?? new();
                    result.total = result.data.Count;
                }
                else if (token is JObject obj)
                {
                    var dataToken = obj["data"] ?? obj["estimates"] ?? obj["items"] ?? obj["value"];
                    if (dataToken is JArray dataArr)
                    {
                        result.data = dataArr.ToObject<List<HmsEstimateMaster>>() ?? new();
                    }
                    result.total = (obj["total"] ?? obj["totalCount"] ?? obj["total_count"])?.Value<int?>() ?? result.data.Count;
                    result.page = (obj["page"])?.Value<int?>() ?? filter.page;
                    result.pagesize = (obj["pageSize"] ?? obj["pagesize"])?.Value<int?>() ?? filter.pagesize;
                }

                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[HmsEstimateService] ListEstimatesAsync error: {ex.Message}");
                return new HmsEstimateListResponse();
            }
        }

        public async Task<(bool Success, string Message)> CancelEstimateAsync(
            CancelHmsEstimateRequest request,
            string? tenantCode = null)
        {
            try
            {
                using var response = await GetClient(tenantCode).PostAsJsonAsync("api/HmsEstimate/cancel-estimate", request);
                var raw = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    return (false, ExtractMessage(raw) ?? $"Cancel failed ({(int)response.StatusCode}).");
                }
                return (true, ExtractMessage(raw) ?? "Estimate cancelled successfully.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool Success, string? RequestGuid, string Message)> ConvertEstimateAsync(
            ConvertHmsEstimateRequest request,
            string? tenantCode = null)
        {
            try
            {
                using var response = await GetClient(tenantCode).PostAsJsonAsync("api/HmsEstimate/mark-converted", request);
                var raw = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    return (false, null, ExtractMessage(raw) ?? $"Conversion failed ({(int)response.StatusCode}).");
                }

                string? requestGuid = null;
                try
                {
                    var obj = JObject.Parse(raw);
                    requestGuid = obj["requestguid"]?.Value<string>()
                        ?? obj["data"]?["requestguid"]?.Value<string>()
                        ?? obj["bill"]?["requestguid"]?.Value<string>();
                }
                catch { }

                return (true, requestGuid, ExtractMessage(raw) ?? "Estimate converted to bill successfully.");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<List<HmsEstimateLogItem>> GetEstimateLogsAsync(
            long? estimateId = null,
            string? tenantCode = null)
        {
            try
            {
                var url = estimateId.HasValue && estimateId.Value > 0
                    ? $"api/HmsEstimate/logs?estimateid={estimateId.Value}"
                    : "api/HmsEstimate/logs";
                using var response = await GetClient(tenantCode).GetAsync(url);
                var raw = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode || string.IsNullOrWhiteSpace(raw))
                {
                    return new List<HmsEstimateLogItem>();
                }

                var token = JToken.Parse(raw);
                JArray? arr = token as JArray;
                if (arr == null && token is JObject obj)
                {
                    arr = (obj["data"] ?? obj["logs"] ?? obj["items"] ?? obj["value"]) as JArray;
                }

                var list = new List<HmsEstimateLogItem>();
                if (arr != null)
                {
                    foreach (var el in arr.OfType<JObject>())
                    {
                        var item = new HmsEstimateLogItem
                        {
                            logid = (el["logid"] ?? el["id"] ?? el["log_id"])?.Value<long?>(),
                            estimateid = (el["estimateid"] ?? el["estimate_id"])?.Value<long?>(),
                            action = (el["action"] ?? el["event_type"] ?? el["activity"] ?? el["log_type"])?.Value<string>(),
                            details = (el["details"] ?? el["message"] ?? el["description"] ?? el["changes"])?.ToString(),
                            remarks = (el["remarks"] ?? el["reason"])?.Value<string>(),
                            old_status = el["old_status"]?.Value<string>(),
                            new_status = el["new_status"]?.Value<string>(),
                            usercode = (el["usercode"] ?? el["user_code"])?.Value<int?>(),
                            username = (el["username"] ?? el["user_name"] ?? el["created_by"])?.Value<string>(),
                            created_at = ParseNullableDate(
                                el["created_at"] ?? el["createddate"] ?? el["created_date"] ??
                                el["logdate"] ?? el["log_date"] ?? el["logged_at"] ??
                                el["entereddate"] ?? el["entered_date"] ?? el["action_date"] ??
                                el["actiondate"] ?? el["changed_at"] ?? el["changeddate"] ??
                                el["modifieddate"] ?? el["ibsdate"] ?? el["timestamp"] ?? el["date"]),
                            raw_json = el.ToString(Formatting.None)
                        };
                        list.Add(item);
                    }
                }
                return list;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[HmsEstimateService] GetEstimateLogsAsync error: {ex.Message}");
                return new List<HmsEstimateLogItem>();
            }
        }

        public async Task<(bool Success, string? Base64, string Message)> GetEstimateReportAsync(
            long estimateId,
            bool isLetterhead = true,
            string format = "",
            string? tenantCode = null)
        {
            try
            {
                var url = $"api/Report/getestimatebill?estimateid={estimateId}&isletterhead={isLetterhead.ToString().ToLowerInvariant()}&format={Uri.EscapeDataString(format ?? string.Empty)}";
                using var response = await GetClient(tenantCode).GetAsync(url);
                var raw = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (false, null, ExtractMessage(raw) ?? $"Failed to load estimate report ({(int)response.StatusCode}).");
                }

                var cleaned = raw.Trim().Trim('"');
                if (string.IsNullOrWhiteSpace(cleaned))
                {
                    return (false, null, "Report response was empty.");
                }
                return (true, cleaned, "Report loaded.");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        private static HmsEstimateMaster? ParseEstimateObject(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            var token = JToken.Parse(raw);
            if (token is JObject obj)
            {
                var inner = obj["data"] as JObject ?? obj["estimate"] as JObject ?? obj;
                return inner.ToObject<HmsEstimateMaster>();
            }
            return null;
        }

        private static string? ExtractMessage(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            try
            {
                var token = JToken.Parse(raw);
                if (token is JObject obj)
                {
                    return (obj["message"] ?? obj["error"] ?? obj["title"])?.Value<string>();
                }
            }
            catch { }
            return raw.Length > 200 ? raw.Substring(0, 200) : raw;
        }

        private static DateTime? ParseNullableDate(JToken? token)
        {
            if (token == null || token.Type == JTokenType.Null) return null;
            if (token.Type == JTokenType.Date) return token.Value<DateTime>();
            if (DateTime.TryParse(token.ToString(), out var dt)) return dt;
            return null;
        }
    }
}
