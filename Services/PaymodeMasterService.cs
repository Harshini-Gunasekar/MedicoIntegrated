using System.Net.Http.Json;
using System.Text.Json;
using Booking.Models;

namespace Booking.Services
{
    public class PaymodeMasterService
    {
        private readonly HttpClient _http;

        public PaymodeMasterService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<PaymodeMasterModel>> GetPaymodeMastersAsync()
        {
            try
            {
                var response = await _http.GetFromJsonAsync<List<PaymodeMasterModel>>("api/PaymodeMaster/get");
                return response ?? new List<PaymodeMasterModel>();
            }
            catch
            {
                return new List<PaymodeMasterModel>();
            }
        }

        public async Task<bool> InsertPaymodeMasterAsync(PaymodeMasterModel paymode)
        {
            return (await InsertPaymodeMasterWithResultAsync(paymode)).Success;
        }

        public async Task<BackendSaveResult> InsertPaymodeMasterWithResultAsync(PaymodeMasterModel paymode)
        {
            var payloadJson = JsonSerializer.Serialize(
                paymode,
                new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true });
            Console.WriteLine($"[PaymodeMaster] Insert payload:{Environment.NewLine}{payloadJson}");

            using var response = await _http.PostAsJsonAsync("api/PaymodeMaster/insert", paymode);
            return await BackendSaveResult.FromResponseAsync(response);
        }

        public async Task<bool> UpdatePaymodeMasterAsync(PaymodeMasterModel paymode)
        {
            return (await UpdatePaymodeMasterWithResultAsync(paymode)).Success;
        }

        public async Task<BackendSaveResult> UpdatePaymodeMasterWithResultAsync(PaymodeMasterModel paymode)
        {
            using var response = await _http.PostAsJsonAsync("api/PaymodeMaster/update", paymode);
            return await BackendSaveResult.FromResponseAsync(response);
        }

        public async Task<bool> DeletePaymodeMasterAsync(decimal pmcode)
        {
            var response = await _http.GetAsync($"api/PaymodeMaster/delete?pmcode={pmcode}");
            return response.IsSuccessStatusCode;
        }
    }
}
