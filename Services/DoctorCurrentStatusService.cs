using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Booking.Models;
using SharedComponents.Rcl.Services;

namespace Booking.Services
{
    public class DoctorCurrentStatusService
    {
        private readonly HttpClient _http;
        private readonly TenantSessionState _session;
        
        // In-memory fallback dictionary keyed by dcode for offline/mock resiliency
        private static readonly Dictionary<long, DoctorCurrentStatusModel> _localCache = new();

        public DoctorCurrentStatusService(HttpClient http, TenantSessionState session)
        {
            _http = http;
            _session = session;
        }

        public async Task<List<DoctorCurrentStatusModel>> GetAllStatusesAsync()
        {
            try
            {
                var response = await _http.GetAsync("api/DoctorCurrentStatus/get");
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<List<DoctorCurrentStatusModel>>();
                    if (result != null)
                    {
                        foreach (var status in result)
                        {
                            _localCache[status.dcode] = status;
                        }
                        return result;
                    }

                    Console.WriteLine("[DoctorCurrentStatusService] Get returned an empty response body.");
                }
                else
                {
                    Console.WriteLine($"[DoctorCurrentStatusService] Get returned {(int)response.StatusCode}.");
                }
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] Get API call failed: {ex.Message}. Falling back to local cache.");
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] Get response was invalid: {ex.Message}. Falling back to local cache.");
            }
            catch (TaskCanceledException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] Get API call timed out: {ex.Message}. Falling back to local cache.");
            }

            return _localCache.Values.ToList();
        }

        public async Task<List<DoctorCurrentStatusModel>?> GetStatusesForDateRangeAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                var fromQuery = Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                var toQuery = Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                var response = await _http.GetAsync(
                    $"api/DoctorCurrentStatus/get?from_date={fromQuery}&to_date={toQuery}");
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[DoctorCurrentStatusService] GetByDateRange returned {(int)response.StatusCode}.");
                    return null;
                }

                var result = await response.Content.ReadFromJsonAsync<List<DoctorCurrentStatusModel>>();
                if (result == null)
                {
                    Console.WriteLine("[DoctorCurrentStatusService] GetByDateRange returned an empty response body.");
                    return null;
                }

                return result;
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] GetByDateRange API call failed: {ex.Message}");
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] GetByDateRange response was invalid: {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] GetByDateRange API call timed out: {ex.Message}");
            }

            return null;
        }

        public async Task<DoctorCurrentStatusModel?> GetStatusByDcodeAsync(long dcode)
        {
            try
            {
                var response = await _http.GetAsync($"api/DoctorCurrentStatus/get-by-dcode?dcode={dcode}");
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<DoctorCurrentStatusModel>();
                    if (result != null)
                    {
                        _localCache[dcode] = result;
                        return result;
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] GetByDcode API call failed: {ex.Message}. Using local cache.");
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] GetByDcode response was invalid: {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] GetByDcode API call timed out: {ex.Message}");
            }

            if (_localCache.TryGetValue(dcode, out var cached))
            {
                return cached;
            }

            return null;
        }

        public async Task<List<DoctorCurrentStatusModel>> SearchByStatusAsync(string status)
        {
            if (string.IsNullOrWhiteSpace(status)) return new List<DoctorCurrentStatusModel>();

            try
            {
                var query = Uri.EscapeDataString(status.Trim());
                var response = await _http.GetAsync($"api/DoctorCurrentStatus/search-by-status?status={query}");
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<List<DoctorCurrentStatusModel>>()
                           ?? new List<DoctorCurrentStatusModel>();
                }

                Console.WriteLine($"[DoctorCurrentStatusService] SearchByStatus returned {(int)response.StatusCode}.");
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] SearchByStatus API call failed: {ex.Message}");
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] SearchByStatus response was invalid: {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] SearchByStatus API call timed out: {ex.Message}");
            }

            return new List<DoctorCurrentStatusModel>();
        }

        public async Task<bool?> CheckLeaveAsync(long dcode, DateTime date)
        {
            if (dcode <= 0) return null;

            try
            {
                var dateQuery = Uri.EscapeDataString(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                var response = await _http.GetAsync($"api/DoctorCurrentStatus/check-leave?dcode={dcode}&date={dateQuery}");
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[DoctorCurrentStatusService] CheckLeave returned {(int)response.StatusCode}.");
                    return null;
                }

                var result = await response.Content.ReadFromJsonAsync<CheckLeaveResponse>();
                return result?.is_on_leave;
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] CheckLeave API call failed: {ex.Message}");
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] CheckLeave response was invalid: {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] CheckLeave API call timed out: {ex.Message}");
            }

            return null;
        }

        public async Task<List<DoctorCurrentStatusModel>?> GetLeaveStatusesAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                var fromQuery = Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                var toQuery = Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                var response = await _http.GetAsync(
                    $"api/DoctorCurrentStatus/get-leave?from_date={fromQuery}&to_date={toQuery}");
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[DoctorCurrentStatusService] GetLeave returned {(int)response.StatusCode}.");
                    return null;
                }

                var result = await response.Content.ReadFromJsonAsync<List<DoctorCurrentStatusModel>>();
                if (result == null)
                {
                    Console.WriteLine("[DoctorCurrentStatusService] GetLeave returned an empty response body.");
                    return null;
                }

                return result;
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] GetLeave API call failed: {ex.Message}");
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] GetLeave response was invalid: {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] GetLeave API call timed out: {ex.Message}");
            }

            return null;
        }

        public async Task<bool> SetStatusAsync(DoctorCurrentStatusModel statusModel)
        {
            if (statusModel == null || statusModel.dcode <= 0) return false;

            if (string.IsNullOrEmpty(statusModel.tenant_code) && !string.IsNullOrEmpty(_session.TenantCode))
            {
                statusModel.tenant_code = _session.TenantCode;
            }

            if (!statusModel.updated_by.HasValue && _session.UserCode > 0)
            {
                statusModel.updated_by = _session.UserCode;
            }

            statusModel.updated_at = DateTime.Now;

            try
            {
                var endpoint = statusModel.status_id > 0
                    ? "api/DoctorCurrentStatus/update"
                    : "api/DoctorCurrentStatus/set-status";
                var response = await _http.PostAsJsonAsync(endpoint, statusModel);
                if (response.IsSuccessStatusCode)
                {
                    _localCache[statusModel.dcode] = statusModel;
                    if (statusModel.status_id <= 0)
                    {
                        var savedStatus = await GetStatusByDcodeAsync(statusModel.dcode);
                        if (savedStatus?.status_id > 0)
                        {
                            statusModel.status_id = savedStatus.status_id;
                            statusModel.created_at = savedStatus.created_at;
                            statusModel.updated_at = savedStatus.updated_at;
                        }
                    }

                    return true;
                }

                Console.WriteLine($"[DoctorCurrentStatusService] SetStatus returned {(int)response.StatusCode}.");
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] SetStatus API call failed: {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] SetStatus API call timed out: {ex.Message}");
            }

            return false;
        }

        public async Task<bool> UpdateStatusAsync(DoctorCurrentStatusModel statusModel)
        {
            if (statusModel == null || statusModel.dcode <= 0 || statusModel.status_id <= 0) return false;

            if (string.IsNullOrEmpty(statusModel.tenant_code) && !string.IsNullOrEmpty(_session.TenantCode))
            {
                statusModel.tenant_code = _session.TenantCode;
            }

            if (!statusModel.updated_by.HasValue && _session.UserCode > 0)
            {
                statusModel.updated_by = _session.UserCode;
            }

            statusModel.updated_at = DateTime.Now;

            try
            {
                var response = await _http.PostAsJsonAsync("api/DoctorCurrentStatus/update", statusModel);
                if (response.IsSuccessStatusCode)
                {
                    _localCache[statusModel.dcode] = statusModel;
                    return true;
                }

                Console.WriteLine($"[DoctorCurrentStatusService] UpdateStatus returned {(int)response.StatusCode}.");
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] UpdateStatus API call failed: {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] UpdateStatus API call timed out: {ex.Message}");
            }

            return false;
        }

        public async Task<bool> DeleteStatusAsync(long statusId)
        {
            if (statusId <= 0) return false;

            try
            {
                var response = await _http.GetAsync($"api/DoctorCurrentStatus/delete?status_id={statusId}");
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[DoctorCurrentStatusService] DeleteStatus returned {(int)response.StatusCode}.");
                    return false;
                }

                var cachedDoctors = _localCache
                    .Where(entry => entry.Value.status_id == statusId)
                    .Select(entry => entry.Key)
                    .ToList();
                foreach (var dcode in cachedDoctors)
                {
                    _localCache.Remove(dcode);
                }

                return true;
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] DeleteStatus API call failed: {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                Console.WriteLine($"[DoctorCurrentStatusService] DeleteStatus API call timed out: {ex.Message}");
            }

            return false;
        }

        private sealed class CheckLeaveResponse
        {
            [JsonPropertyName("is_on_leave")]
            public bool? is_on_leave { get; set; }
        }
    }
}
