using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Booking.Models;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using SharedComponents.Rcl.Services;

namespace Booking.Services
{
    public class LabSettingService
    {
        private sealed class CachedLabSettingEntry
        {
            public string? TenantCode { get; set; }
            public int? BhCode { get; set; }
            public LabSettingModel? Setting { get; set; }
        }

        private readonly HttpClient _http;
        private readonly TenantSessionState? _session;
        private readonly ProtectedLocalStorage? _sessionStorage;
        private LabSettingModel? _cachedSetting = null;
        private string? _cachedTenantCode = null;
        private int? _cachedBhCode = null;

        // Backward compatibility static fallback properties (do not override database values)
        public static bool? ShowAllCustomersCache { get; set; }
        public static bool? IsSlotRequiredCache { get; set; }
        public static bool? CriticalValueIndicationCache { get; set; }
        public static bool? ShowPhysicalBillCache { get; set; }
        public static bool? PaymentRequiredOnlineRegCache { get; set; }
        public static bool? EnableComboRegistrationCache { get; set; }
        public static bool? AutoRouteBillingAfterRegisterCache { get; set; }

        public LabSettingService(HttpClient http, TenantSessionState? session = null, ProtectedLocalStorage? sessionStorage = null)
        {
            _http = http;
            _session = session;
            _sessionStorage = sessionStorage;
        }

        private static string GetStorageKey(int? bhCode) =>
            bhCode.HasValue && bhCode.Value > 0 ? $"CachedLabSetting_{bhCode.Value}" : "CachedLabSetting_default";

        private static bool? ParseFlexibleSettingBoolean(string? value)
        {
            if (bool.TryParse(value, out var booleanValue))
            {
                return booleanValue;
            }
            if (int.TryParse(value, out var numericValue))
            {
                return numericValue != 0;
            }
            return null;
        }

        public event Action? OnSettingsChanged;

        public void ClearCache()
        {
            var prevBh = _cachedBhCode;
            _cachedSetting = null;
            _cachedTenantCode = null;
            _cachedBhCode = null;
            if (_sessionStorage != null)
            {
                _ = Task.Run(async () =>
                {
                    try { await _sessionStorage.DeleteAsync("CachedLabSetting_default"); } catch { }
                    if (prevBh.HasValue && prevBh.Value > 0)
                    {
                        try { await _sessionStorage.DeleteAsync(GetStorageKey(prevBh)); } catch { }
                    }
                });
            }
            try { OnSettingsChanged?.Invoke(); } catch { }
        }

        public async Task<LabSettingModel?> GetLabSettingAsync(
            int? bhCode = null,
            bool forceRefresh = false,
            bool throwOnError = false)
        {
            var currentTenant = _session?.TenantCode;
            var normalizedBh = bhCode.HasValue && bhCode.Value > 0 ? bhCode : null;
            if (!forceRefresh && _cachedSetting != null && _cachedTenantCode == currentTenant && _cachedBhCode == normalizedBh)
            {
                return _cachedSetting;
            }

            if (!forceRefresh && _sessionStorage != null)
            {
                try
                {
                    var stored = await _sessionStorage.GetAsync<CachedLabSettingEntry>(GetStorageKey(normalizedBh));
                    if (stored.Success && stored.Value?.Setting != null &&
                        string.Equals(stored.Value.TenantCode, currentTenant, StringComparison.OrdinalIgnoreCase) &&
                        stored.Value.BhCode == normalizedBh)
                    {
                        _cachedSetting = stored.Value.Setting;
                        _cachedTenantCode = currentTenant;
                        _cachedBhCode = normalizedBh;
                        return _cachedSetting;
                    }
                }
                catch { }
            }

            try
            {
                var url = "api/LabSetting/get";
                if (bhCode.HasValue && bhCode.Value > 0)
                {
                    url += $"?bh_code={bhCode.Value}";
                }
                using var response = await _http.GetAsync(url);
                response.EnsureSuccessStatusCode();
                var responseJson = await response.Content.ReadAsStringAsync();

                using var document = System.Text.Json.JsonDocument.Parse(responseJson);
                var settingJson = document.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array
                    ? document.RootElement.EnumerateArray().FirstOrDefault()
                    : document.RootElement;
                System.Text.Json.JsonElement dataElement = default;
                var hasDataElement = false;
                if (settingJson.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    foreach (var property in settingJson.EnumerateObject())
                    {
                        if (!string.Equals(property.Name, "data", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }
                        dataElement = property.Value;
                        hasDataElement = true;
                        break;
                    }
                }
                if (hasDataElement)
                {
                    settingJson = dataElement.ValueKind == System.Text.Json.JsonValueKind.Array
                        ? dataElement.EnumerateArray().FirstOrDefault()
                        : dataElement;
                }

                var jsonOptions = new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var setting = settingJson.ValueKind == System.Text.Json.JsonValueKind.Object
                    ? System.Text.Json.JsonSerializer.Deserialize<LabSettingModel>(settingJson.GetRawText(), jsonOptions) ?? new LabSettingModel()
                    : new LabSettingModel();

                if (settingJson.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    foreach (var property in settingJson.EnumerateObject())
                    {
                        var normalizedName = new string(property.Name
                            .Where(char.IsLetterOrDigit)
                            .Select(char.ToLowerInvariant)
                            .ToArray());

                        bool? parsedBool = property.Value.ValueKind switch
                        {
                            System.Text.Json.JsonValueKind.True => true,
                            System.Text.Json.JsonValueKind.False => false,
                            System.Text.Json.JsonValueKind.Number when property.Value.TryGetInt32(out var number) => number != 0,
                            System.Text.Json.JsonValueKind.String => ParseFlexibleSettingBoolean(property.Value.GetString()),
                            _ => null
                        };

                        if (parsedBool.HasValue)
                        {
                            if (normalizedName is "opstatusorderstartwithbooking"
                                or "opstatusorderstartwithbooked"
                                or "opstatusorderstartswithbooking"
                                or "opstatusorderstartswithbooked")
                            {
                                setting.op_status_order_start_with_booking = parsedBool.Value;
                            }
                            else if (normalizedName is "testfilterbyshortnamerequired" or "testfilterbyshortname")
                            {
                                setting.test_filter_by_shortname_required = parsedBool.Value;
                            }
                            else if (normalizedName is "testfilterbynamerequired" or "testfilterbyfullname" or "testfilterbyfullnamerequired")
                            {
                                setting.test_filter_by_name_required = parsedBool.Value;
                            }
                        }
                    }
                }
                
                // Keep the tenant's saved database values if present; only default if null
                if (!setting.show_all_customers.HasValue) setting.show_all_customers = true;
                if (!setting.is_slot_required.HasValue) setting.is_slot_required = true;
                if (!setting.op_age_wise_split.HasValue) setting.op_age_wise_split = false;
                if (!setting.critical_value_indication.HasValue) setting.critical_value_indication = false;
                if (!setting.show_physical_bill.HasValue) setting.show_physical_bill = true;
                if (!setting.payment_required_online_reg.HasValue) setting.payment_required_online_reg = false;
                if (!setting.enable_combo_registration.HasValue) setting.enable_combo_registration = false;
                if (!setting.auto_route_billing_after_register.HasValue) setting.auto_route_billing_after_register = false;
                if (!setting.use_inventory_billno_sequence.HasValue) setting.use_inventory_billno_sequence = true;
                if (string.IsNullOrWhiteSpace(setting.inventory_bill_seq_mode)) setting.inventory_bill_seq_mode = "OLD";
                if (!setting.pharmacy_purchase_against_master.HasValue) setting.pharmacy_purchase_against_master = false;
                if (!setting.status_change_on_casesheet_save.HasValue) setting.status_change_on_casesheet_save = false;
                if (!setting.is_net_payable_required.HasValue) setting.is_net_payable_required = true;
                if (!setting.is_doctor_consumption_required.HasValue) setting.is_doctor_consumption_required = false;
                if (!setting.test_filter_by_shortname_required.HasValue) setting.test_filter_by_shortname_required = false;
                if (!setting.test_filter_by_name_required.HasValue) setting.test_filter_by_name_required = false;

                _cachedSetting = setting;
                _cachedTenantCode = currentTenant;
                _cachedBhCode = normalizedBh;
                if (_sessionStorage != null)
                {
                    try
                    {
                        await _sessionStorage.SetAsync(GetStorageKey(normalizedBh), new CachedLabSettingEntry
                        {
                            TenantCode = currentTenant,
                            BhCode = normalizedBh,
                            Setting = setting
                        });
                    }
                    catch { }
                }
                return setting;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching LabSetting: {ex.Message}");
                if (throwOnError)
                {
                    throw;
                }

                return new LabSettingModel
                {
                    show_all_customers = true,
                    is_slot_required = true,
                    op_age_wise_split = false,
                    critical_value_indication = false,
                    show_physical_bill = true,
                    payment_required_online_reg = false,
                    enable_combo_registration = false,
                    auto_route_billing_after_register = false,
                    pharmacy_purchase_against_master = false,
                    status_change_on_casesheet_save = false,
                    is_net_payable_required = true,
                    is_doctor_consumption_required = false,
                    test_filter_by_shortname_required = false,
                    test_filter_by_name_required = false
                };
            }
        }

        public async Task<bool> SaveLabSettingAsync(MultipartFormDataContent content, bool isUpdate = true)
        {
            try
            {
                ClearCache();
                var url = isUpdate ? "api/LabSetting/update" : "api/LabSetting/insert";
                using var response = await _http.PostAsync(url, content);
                var errStr = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[LabSettingService] Multipart Post to '{url}' ({response.StatusCode}): {errStr}");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving LabSetting: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> InsertLabSettingAsync(LabSettingModel model)
        {
            try
            {
                ClearCache();
                var jsonOptions = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(model, jsonOptions);
                Console.WriteLine($"[LabSettingService] Insert Payload:\n{jsonPayload}");

                var response = await _http.PostAsJsonAsync("api/LabSetting/insert", model);
                var errStr = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[LabSettingService] JSON Insert Response ({response.StatusCode}): {errStr}");
                if (response.IsSuccessStatusCode)
                {
                    _cachedSetting = model;
                    _cachedTenantCode = _session?.TenantCode;
                }
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error inserting LabSetting: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> UpdateLabSettingAsync(LabSettingModel model)
        {
            try
            {
                ClearCache();
                var jsonOptions = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
                var jsonPayload = System.Text.Json.JsonSerializer.Serialize(model, jsonOptions);
                Console.WriteLine($"[LabSettingService] Update Payload:\n{jsonPayload}");

                var response = await _http.PostAsJsonAsync("api/LabSetting/update", model);
                var errStr = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[LabSettingService] JSON Update Response ({response.StatusCode}): {errStr}");
                if (response.IsSuccessStatusCode)
                {
                    _cachedSetting = model;
                    _cachedTenantCode = _session?.TenantCode;
                }
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating LabSetting: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> SoftDeleteLabSettingAsync(Guid lsid)
        {
            try
            {
                ClearCache();
                var response = await _http.PostAsync($"api/LabSetting/delete?lsid={lsid}", null);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting LabSetting: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> RevertBranchSettingAsync(int bhCode)
        {
            try
            {
                ClearCache();
                var response = await _http.PostAsync($"api/LabSetting/delete-branch?bh_code={bhCode}", null);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reverting branch settings: {ex.Message}");
                return false;
            }
        }

        public async Task<LabSettingModel?> GetLabSettingsAsync()
        {
            return await GetLabSettingAsync();
        }
    }
}
