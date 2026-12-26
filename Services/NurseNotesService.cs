using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using medico_backend.Model;
using static medico_backend.Model.IpBedsideChartModel;

namespace Booking.Services
{
    public class NurseNotesService
    {
        private readonly HttpClient _http;
        private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        public NurseNotesService(HttpClient http)
        {
            _http = http;
        }

        // ══════════════════════════════════════════════════════════════════════
        // 1. TEMPERATURE
        // ══════════════════════════════════════════════════════════════════════
        public async Task<(bool Success, string Message)> AddTemperatureAsync(AddTemperatureRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/temperature/add");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Temperature record added successfully."));
            }
            catch (Exception ex)
            {
                return (false, $"Error adding temperature: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateTemperatureAsync(UpdateTemperatureRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/temperature/update");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Temperature record updated successfully."));
            }
            catch (Exception ex)
            {
                return (false, $"Error updating temperature: {ex.Message}");
            }
        }

        public async Task<List<NurseTemperatureModel>> GetTemperaturesAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/temperature/{ipId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return new();

                var raw = await response.Content.ReadAsStringAsync();
                return DeserializeList<NurseTemperatureModel>(raw);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetTemperaturesAsync error: {ex.Message}");
                return new();
            }
        }

        public async Task<(bool Success, string Message)> DeleteTemperatureAsync(Guid tempId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/temperature/delete?temp_id={tempId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Temperature record deleted."));
            }
            catch (Exception ex)
            {
                return (false, $"Error deleting temperature: {ex.Message}");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 2. INPUT / OUTPUT
        // ══════════════════════════════════════════════════════════════════════
        public async Task<(bool Success, string Message)> AddInputOutputAsync(AddInputOutputRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/input-output/add");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Input/Output record added."));
            }
            catch (Exception ex)
            {
                return (false, $"Error adding input/output: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateInputOutputAsync(UpdateInputOutputRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/input-output/update");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Input/Output record updated."));
            }
            catch (Exception ex)
            {
                return (false, $"Error updating input/output: {ex.Message}");
            }
        }

        public async Task<List<NurseInputOutputModel>> GetInputOutputsAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/input-output/{ipId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return new();

                var raw = await response.Content.ReadAsStringAsync();
                return DeserializeList<NurseInputOutputModel>(raw);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetInputOutputsAsync error: {ex.Message}");
                return new();
            }
        }

        public async Task<(bool Success, string Message)> DeleteInputOutputAsync(Guid ioId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/input-output/delete?io_id={ioId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Input/Output record deleted."));
            }
            catch (Exception ex)
            {
                return (false, $"Error deleting input/output: {ex.Message}");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 3. SERVICE
        // ══════════════════════════════════════════════════════════════════════
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // DIABETIC CHART
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public async Task<(bool Success, string Message)> AddDiabeticAsync(AddDiabeticRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/diabetic/add");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Diabetic record added successfully."));
            }
            catch (Exception ex)
            {
                return (false, $"Error adding diabetic record: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateDiabeticAsync(UpdateDiabeticRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/diabetic/update");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Diabetic record updated successfully."));
            }
            catch (Exception ex)
            {
                return (false, $"Error updating diabetic record: {ex.Message}");
            }
        }

        public async Task<List<NurseDiabeticModel>> GetDiabeticsAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/diabetic/{ipId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return new();

                var raw = await response.Content.ReadAsStringAsync();
                return DeserializeList<NurseDiabeticModel>(raw);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetDiabeticsAsync error: {ex.Message}");
                return new();
            }
        }

        public async Task<NurseDiabeticModel?> GetDiabeticDetailAsync(Guid ipId, Guid diabeticId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/diabetic/{ipId}/detail?diabetic_id={diabeticId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return null;

                var raw = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<NurseDiabeticModel>(raw, _jsonOptions);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetDiabeticDetailAsync error: {ex.Message}");
                return null;
            }
        }

        public async Task<(bool Success, string Message)> DeleteDiabeticAsync(Guid diabeticId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/diabetic/delete?diabetic_id={diabeticId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Diabetic record deleted."));
            }
            catch (Exception ex)
            {
                return (false, $"Error deleting diabetic record: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> AddDrugAllergyAsync(NurseDrugAllergyModel.AddDrugAllergyRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/NurseNotes/drug-allergy/save");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Drug allergy record saved."));
            }
            catch (Exception ex)
            {
                return (false, $"Error saving drug allergy record: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateDrugAllergyAsync(NurseDrugAllergyModel.UpdateDrugAllergyRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, "api/NurseNotes/drug-allergy/update");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Drug allergy record updated."));
            }
            catch (Exception ex)
            {
                return (false, $"Error updating drug allergy record: {ex.Message}");
            }
        }

        public async Task<List<NurseDrugAllergyModel.DrugAllergyModel>> GetDrugAllergiesAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"api/NurseNotes/drug-allergy/all?ip_id={ipId}");
            AddTenantHeaders(req, tenantCode, userCode);

            using var response = await _http.SendAsync(req);
            var raw = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Unable to load drug allergy records (HTTP {(int)response.StatusCode}): {raw}");

            return DeserializeNurseNotesList<NurseDrugAllergyModel.DrugAllergyModel>(raw);
        }

        public async Task<NurseDrugAllergyModel.DrugAllergyModel?> GetDrugAllergyDetailAsync(Guid drugAllergyId, string? tenantCode = null, int? userCode = null)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"api/NurseNotes/drug-allergy/detail/{drugAllergyId}");
            AddTenantHeaders(req, tenantCode, userCode);

            using var response = await _http.SendAsync(req);
            var raw = await response.Content.ReadAsStringAsync();
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Unable to load drug allergy details (HTTP {(int)response.StatusCode}): {raw}");

            return DeserializeObject<NurseDrugAllergyModel.DrugAllergyModel>(raw);
        }

        public async Task<(bool Success, string Message)> DeleteDrugAllergyAsync(Guid drugAllergyId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/NurseNotes/drug-allergy/delete?id={drugAllergyId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Drug allergy record deleted."));
            }
            catch (Exception ex)
            {
                return (false, $"Error deleting drug allergy record: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> AddFamilyHistoryAsync(NurseFamilyHistoryModel.AddFamilyHistoryRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/NurseNotes/family-history/save");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Family history saved."));
            }
            catch (Exception ex)
            {
                return (false, $"Error saving family history: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateFamilyHistoryAsync(NurseFamilyHistoryModel.UpdateFamilyHistoryRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, "api/NurseNotes/family-history/update");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Family history updated."));
            }
            catch (Exception ex)
            {
                return (false, $"Error updating family history: {ex.Message}");
            }
        }

        public async Task<List<NurseFamilyHistoryModel.FamilyHistoryModel>> GetFamilyHistoriesAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"api/NurseNotes/family-history/all?ip_id={ipId}");
            AddTenantHeaders(req, tenantCode, userCode);

            using var response = await _http.SendAsync(req);
            var raw = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Unable to load family history (HTTP {(int)response.StatusCode}): {raw}");

            return DeserializeNurseNotesList<NurseFamilyHistoryModel.FamilyHistoryModel>(raw);
        }

        public async Task<(bool Success, string Message)> DeleteFamilyHistoryAsync(Guid familyHistoryId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/NurseNotes/family-history/delete?id={familyHistoryId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Family history record deleted."));
            }
            catch (Exception ex)
            {
                return (false, $"Error deleting family history: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> AddServiceAsync(AddServiceRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                var payloadJson = System.Text.Json.JsonSerializer.Serialize(request, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                Console.WriteLine($"\n[NurseNotesService] ===> POST api/IpBedsideChart/service/add (Tenant: {tenantCode ?? "default"})\n{payloadJson}\n");

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/service/add");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[NurseNotesService] <=== Response ({(int)response.StatusCode}): {raw}");
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Service record added."));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] AddServiceAsync Exception: {ex.Message}");
                return (false, $"Error adding service: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateServiceAsync(UpdateServiceRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                var payloadJson = System.Text.Json.JsonSerializer.Serialize(request, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                Console.WriteLine($"\n[NurseNotesService] ===> POST api/IpBedsideChart/service/update (Tenant: {tenantCode ?? "default"})\n{payloadJson}\n");

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/service/update");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[NurseNotesService] <=== Response ({(int)response.StatusCode}): {raw}");
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Service record updated."));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] UpdateServiceAsync Exception: {ex.Message}");
                return (false, $"Error updating service: {ex.Message}");
            }
        }

        public async Task<List<NurseServiceModel>> GetServicesAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/service/{ipId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return new();

                var raw = await response.Content.ReadAsStringAsync();
                return DeserializeList<NurseServiceModel>(raw);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetServicesAsync error: {ex.Message}");
                return new();
            }
        }

        public async Task<(bool Success, string Message)> DeleteServiceAsync(Guid serviceId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/service/delete?service_id={serviceId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Service record deleted."));
            }
            catch (Exception ex)
            {
                return (false, $"Error deleting service: {ex.Message}");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 4. MEDICINE
        // ══════════════════════════════════════════════════════════════════════
        public async Task<(bool Success, string Message)> AddMedicineAsync(AddMedicineRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/medicine/add");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[NurseNotesService] AddMedicineAsync failed: HTTP {(int)response.StatusCode} | Body: {raw}");
                }
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Medicine record added."));
            }
            catch (Exception ex)
            {
                return (false, $"Error adding medicine: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateMedicineAsync(UpdateMedicineRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/medicine/update");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode && (response.StatusCode == System.Net.HttpStatusCode.MethodNotAllowed || response.StatusCode == System.Net.HttpStatusCode.NotFound))
                {
                    // Fallback to PUT
                    using var putReq = new HttpRequestMessage(HttpMethod.Put, "api/IpBedsideChart/medicine/update");
                    putReq.Content = JsonContent.Create(request);
                    AddTenantHeaders(putReq, tenantCode, userCode);
                    response = await _http.SendAsync(putReq);
                }

                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Medicine record updated."));
            }
            catch (Exception ex)
            {
                return (false, $"Error updating medicine: {ex.Message}");
            }
        }

        public async Task<List<NurseMedicineModel>> GetMedicinesAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/medicine/{ipId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return new();

                var raw = await response.Content.ReadAsStringAsync();
                return DeserializeList<NurseMedicineModel>(raw);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetMedicinesAsync error: {ex.Message}");
                return new();
            }
        }

        public async Task<(bool Success, string Message)> AuthorizeMedicineAsync(AuthorizeMedicineRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/medicine/authorize");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Medicine authorized and sent to pharmacy unbilled."));
            }
            catch (Exception ex)
            {
                return (false, $"Error authorizing medicine: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> DeleteMedicineAsync(Guid medId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/medicine/delete?med_id={medId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Medicine record deleted."));
            }
            catch (Exception ex)
            {
                return (false, $"Error deleting medicine: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> SaveNursePrescriptionAsync(SaveNursePrescriptionRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/prescription/save");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Prescription saved successfully."));
            }
            catch (Exception ex)
            {
                return (false, $"Error saving prescription: {ex.Message}");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 5. OTHER
        // ══════════════════════════════════════════════════════════════════════
        public async Task<(bool Success, string Message)> AddOtherAsync(AddOtherRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/other/add");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Note added."));
            }
            catch (Exception ex)
            {
                return (false, $"Error adding note: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateOtherAsync(UpdateOtherRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/other/update");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Note updated."));
            }
            catch (Exception ex)
            {
                return (false, $"Error updating note: {ex.Message}");
            }
        }

        public async Task<List<NurseOtherModel>> GetOthersAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/other/{ipId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return new();

                var raw = await response.Content.ReadAsStringAsync();
                return DeserializeList<NurseOtherModel>(raw);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetOthersAsync error: {ex.Message}");
                return new();
            }
        }

        public async Task<(bool Success, string Message)> DeleteOtherAsync(Guid otherId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/other/delete?other_id={otherId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Note deleted."));
            }
            catch (Exception ex)
            {
                return (false, $"Error deleting note: {ex.Message}");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 6. VISITING DOCTOR
        // ══════════════════════════════════════════════════════════════════════
        public async Task<(bool Success, string Message)> AddVisitingDoctorAsync(AddVisitingDoctorRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/visiting-doctor/add");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Visiting doctor entry recorded successfully."));
            }
            catch (Exception ex)
            {
                return (false, $"Error adding visiting doctor: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateVisitingDoctorAsync(UpdateVisitingDoctorRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/visiting-doctor/update");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Visiting doctor entry updated successfully."));
            }
            catch (Exception ex)
            {
                return (false, $"Error updating visiting doctor: {ex.Message}");
            }
        }

        public async Task<List<NurseVisitingDoctorModel>> GetVisitingDoctorsAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/visiting-doctor/{ipId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return new();

                var raw = await response.Content.ReadAsStringAsync();
                return DeserializeList<NurseVisitingDoctorModel>(raw);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetVisitingDoctorsAsync error: {ex.Message}");
                return new();
            }
        }

        public async Task<NurseVisitingDoctorModel?> GetVisitingDoctorDetailAsync(Guid ipId, Guid visitId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/visiting-doctor/{ipId}/detail?visit_id={visitId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return null;

                var raw = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(raw)) return null;

                return JsonSerializer.Deserialize<NurseVisitingDoctorModel>(raw, _jsonOptions);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetVisitingDoctorDetailAsync error: {ex.Message}");
                return null;
            }
        }

        public async Task<(bool Success, string Message)> DeleteVisitingDoctorAsync(Guid visitId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/visiting-doctor/delete?visit_id={visitId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Visiting doctor entry deleted."));
            }
            catch (Exception ex)
            {
                return (false, $"Error deleting visiting doctor entry: {ex.Message}");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 7. SCHEDULE
        // ══════════════════════════════════════════════════════════════════════
        public async Task<(bool Success, string Message)> AddScheduleAsync(AddScheduleRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/schedule/add");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Schedule item added successfully."));
            }
            catch (Exception ex)
            {
                return (false, $"Error adding schedule: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateScheduleAsync(UpdateScheduleRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/schedule/update");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Schedule item updated successfully."));
            }
            catch (Exception ex)
            {
                return (false, $"Error updating schedule: {ex.Message}");
            }
        }

        public async Task<List<NurseScheduleModel>> GetSchedulesAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/schedule/{ipId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return new();

                var raw = await response.Content.ReadAsStringAsync();
                return DeserializeList<NurseScheduleModel>(raw);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetSchedulesAsync error: {ex.Message}");
                return new();
            }
        }

        public async Task<NurseScheduleModel?> GetScheduleDetailAsync(Guid ipId, Guid scheduleId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/schedule/{ipId}/detail?schedule_id={scheduleId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return null;

                var raw = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(raw)) return null;

                return JsonSerializer.Deserialize<NurseScheduleModel>(raw, _jsonOptions);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetScheduleDetailAsync error: {ex.Message}");
                return null;
            }
        }

        public async Task<(bool Success, string Message)> DeleteScheduleAsync(Guid scheduleId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/schedule/delete?schedule_id={scheduleId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Schedule item deleted."));
            }
            catch (Exception ex)
            {
                return (false, $"Error deleting schedule: {ex.Message}");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 8. COMBINED SUMMARY
        // ══════════════════════════════════════════════════════════════════════
        public async Task<NurseNotesSummaryModel> GetSummaryAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/summary/{ipId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return new();

                var raw = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(raw)) return new();

                return JsonSerializer.Deserialize<NurseNotesSummaryModel>(raw, _jsonOptions) ?? new();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetSummaryAsync error: {ex.Message}");
                return new();
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 9. AUTHORIZATION
        // ══════════════════════════════════════════════════════════════════════
        public async Task<(bool Success, string Message)> AuthorizeNurseNotesAsync(AuthorizeNurseNotesRequest request, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                if (request.usercode <= 0 && userCode.HasValue && userCode.Value > 0)
                    request.usercode = userCode.Value;
                if (request.usercode <= 0)
                    request.usercode = 1;

                using var req = new HttpRequestMessage(HttpMethod.Post, "api/IpBedsideChart/authorize");
                req.Content = JsonContent.Create(request);
                AddTenantHeaders(req, tenantCode, userCode ?? request.usercode);

                var response = await _http.SendAsync(req);
                var raw = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, ParseResponseMessage(raw, response.IsSuccessStatusCode, "Nurse notes chart authorized successfully."));
            }
            catch (Exception ex)
            {
                return (false, $"Error authorizing chart: {ex.Message}");
            }
        }

        public async Task<NurseNoteAuthorizationModel?> GetNurseNoteAuthorizationAsync(Guid ipId, string? tenantCode = null, int? userCode = null)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"api/IpBedsideChart/authorize/{ipId}");
                AddTenantHeaders(req, tenantCode, userCode);

                var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode) return null;

                var raw = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(raw)) return null;

                return JsonSerializer.Deserialize<NurseNoteAuthorizationModel>(raw, _jsonOptions);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] GetNurseNoteAuthorizationAsync error: {ex.Message}");
                return null;
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // HELPERS
        // ══════════════════════════════════════════════════════════════════════
        public static string FormatTimeForApi(string? timeInput, string fallbackTime = "08:00:00")
        {
            if (string.IsNullOrWhiteSpace(timeInput)) return fallbackTime;
            var trimmed = timeInput.Trim();

            // 1. If it's already HH:mm:ss
            if (System.Text.RegularExpressions.Regex.IsMatch(trimmed, @"^\d{1,2}:\d{2}:\d{2}$"))
            {
                if (TimeSpan.TryParse(trimmed, out var ts1))
                    return $"{(int)ts1.TotalHours:D2}:{ts1.Minutes:D2}:{ts1.Seconds:D2}";
                return trimmed;
            }

            // 2. If it's HH:mm (e.g. from <input type="time">)
            if (System.Text.RegularExpressions.Regex.IsMatch(trimmed, @"^\d{1,2}:\d{2}$"))
            {
                if (TimeSpan.TryParse(trimmed, out var ts2))
                    return $"{(int)ts2.TotalHours:D2}:{ts2.Minutes:D2}:00";
                return $"{trimmed}:00";
            }

            // 3. If it has AM/PM (e.g. "10:30 AM", "02:45 PM")
            if (DateTime.TryParse(trimmed, out var dt))
            {
                return dt.ToString("HH:mm:ss");
            }

            if (TimeOnly.TryParse(trimmed, out var tOnly))
            {
                return tOnly.ToString("HH:mm:ss");
            }

            return fallbackTime;
        }

        private void AddTenantHeaders(HttpRequestMessage req, string? tenantCode, int? userCode = null)
        {
            if (!string.IsNullOrWhiteSpace(tenantCode))
            {
                req.Headers.Remove("tenant_code");
                req.Headers.Remove("tenantcode");
                req.Headers.Remove("tenant-code");
                req.Headers.Add("tenant_code", tenantCode);
                req.Headers.Add("tenantcode", tenantCode);
                req.Headers.Add("tenant-code", tenantCode);
            }
            if (userCode.HasValue && userCode.Value > 0)
            {
                req.Headers.Remove("usercode");
                req.Headers.Remove("user_code");
                req.Headers.Add("usercode", userCode.Value.ToString());
                req.Headers.Add("user_code", userCode.Value.ToString());
            }
        }

        private string ParseResponseMessage(string raw, bool isSuccess, string defaultSuccess)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return isSuccess ? defaultSuccess : "Request failed.";

            var trimmed = raw.Trim().Trim('"');
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.TryGetProperty("message", out var mProp))
                    return mProp.GetString() ?? trimmed;

                if (doc.RootElement.TryGetProperty("errors", out var errorsProp) && errorsProp.ValueKind == JsonValueKind.Object)
                {
                    var errList = new List<string>();
                    foreach (var prop in errorsProp.EnumerateObject())
                    {
                        if (prop.Value.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in prop.Value.EnumerateArray())
                            {
                                if (item.GetString() is string s && !string.IsNullOrWhiteSpace(s))
                                    errList.Add(s);
                            }
                        }
                    }
                    if (errList.Count > 0) return string.Join(" | ", errList);
                }

                if (doc.RootElement.TryGetProperty("title", out var titleProp))
                    return titleProp.GetString() ?? trimmed;
            }
            catch { }

            return trimmed;
        }

        private T? DeserializeObject<T>(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return default;

            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in root.EnumerateObject())
                {
                    if (property.Name.Equals("data", StringComparison.OrdinalIgnoreCase) ||
                        property.Name.Equals("value", StringComparison.OrdinalIgnoreCase) ||
                        property.Name.Equals("result", StringComparison.OrdinalIgnoreCase))
                    {
                        if (property.Value.ValueKind == JsonValueKind.Null)
                            return default;
                        if (property.Value.ValueKind == JsonValueKind.Object)
                            return JsonSerializer.Deserialize<T>(property.Value.GetRawText(), _jsonOptions);
                    }
                }
            }

            return JsonSerializer.Deserialize<T>(raw, _jsonOptions);
        }

        private List<T> DeserializeNurseNotesList<T>(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return new();

            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Array)
                return JsonSerializer.Deserialize<List<T>>(raw, _jsonOptions) ?? new();

            if (root.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in root.EnumerateObject())
                {
                    if ((property.Name.Equals("data", StringComparison.OrdinalIgnoreCase) ||
                         property.Name.Equals("value", StringComparison.OrdinalIgnoreCase) ||
                         property.Name.Equals("result", StringComparison.OrdinalIgnoreCase) ||
                         property.Name.Equals("items", StringComparison.OrdinalIgnoreCase)) &&
                        property.Value.ValueKind == JsonValueKind.Array)
                    {
                        return JsonSerializer.Deserialize<List<T>>(property.Value.GetRawText(), _jsonOptions) ?? new();
                    }
                }
            }

            throw new JsonException($"Expected a list response for {typeof(T).Name}.");
        }

        private List<T> DeserializeList<T>(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new();
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    return JsonSerializer.Deserialize<List<T>>(raw, _jsonOptions) ?? new();
                }
                if (doc.RootElement.TryGetProperty("value", out var val) && val.ValueKind == JsonValueKind.Array)
                {
                    return JsonSerializer.Deserialize<List<T>>(val.GetRawText(), _jsonOptions) ?? new();
                }
                if (doc.RootElement.TryGetProperty("data", out var dataVal) && dataVal.ValueKind == JsonValueKind.Array)
                {
                    return JsonSerializer.Deserialize<List<T>>(dataVal.GetRawText(), _jsonOptions) ?? new();
                }
                if (doc.RootElement.TryGetProperty("medicine", out var medVal) && medVal.ValueKind == JsonValueKind.Array)
                {
                    return JsonSerializer.Deserialize<List<T>>(medVal.GetRawText(), _jsonOptions) ?? new();
                }
                if (doc.RootElement.TryGetProperty("medicines", out var medsVal) && medsVal.ValueKind == JsonValueKind.Array)
                {
                    return JsonSerializer.Deserialize<List<T>>(medsVal.GetRawText(), _jsonOptions) ?? new();
                }
                if (doc.RootElement.TryGetProperty("result", out var resVal) && resVal.ValueKind == JsonValueKind.Array)
                {
                    return JsonSerializer.Deserialize<List<T>>(resVal.GetRawText(), _jsonOptions) ?? new();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NurseNotesService] DeserializeList error for {typeof(T).Name}: {ex.Message}");
            }
            return new();
        }
    }
}
