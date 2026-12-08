using System.Net.Http.Json;
using Booking.Models;
using medico_backend.Model;

namespace Booking.Services;

public enum OpCaseSheetMasterKind
{
    Mane,
    Frequency,
    Time,
    Dosage
}

public sealed class OpCaseSheetMasterService
{
    private readonly HttpClient _http;

    public OpCaseSheetMasterService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<ManeViewModel>> GetManeListAsync()
    {
        using var response = await _http.GetAsync("api/OpCaseSheetMaster/mane/list");
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<List<ManeViewModel>>() ?? new();
    }

    public async Task<ManeViewModel?> GetManeAsync(string id)
    {
        using var response = await _http.GetAsync($"api/OpCaseSheetMaster/mane/get?id={Uri.EscapeDataString(id)}");
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<ManeViewModel>();
    }

    public async Task SaveManeAsync(SaveManeRequest request)
    {
        using var response = await _http.PostAsJsonAsync("api/OpCaseSheetMaster/mane/save", request);
        await EnsureSuccessAsync(response);
    }

    public async Task DeleteManeAsync(DeleteMasterRequest request)
    {
        using var response = await _http.PostAsJsonAsync("api/OpCaseSheetMaster/mane/delete", request);
        await EnsureSuccessAsync(response);
    }

    public async Task<List<SimpleMasterViewModel>> GetSimpleListAsync(OpCaseSheetMasterKind kind)
    {
        using var response = await _http.GetAsync($"{GetEndpoint(kind)}/list");
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<List<SimpleMasterViewModel>>() ?? new();
    }

    public async Task<SimpleMasterViewModel?> GetSimpleAsync(OpCaseSheetMasterKind kind, string id)
    {
        using var response = await _http.GetAsync($"{GetEndpoint(kind)}/get?id={Uri.EscapeDataString(id)}");
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<SimpleMasterViewModel>();
    }

    public async Task SaveSimpleAsync(OpCaseSheetMasterKind kind, SaveSimpleMasterRequest request)
    {
        using var response = await _http.PostAsJsonAsync($"{GetEndpoint(kind)}/save", request);
        await EnsureSuccessAsync(response);
    }

    public async Task DeleteSimpleAsync(OpCaseSheetMasterKind kind, DeleteMasterRequest request)
    {
        using var response = await _http.PostAsJsonAsync($"{GetEndpoint(kind)}/delete", request);
        await EnsureSuccessAsync(response);
    }

    private static string GetEndpoint(OpCaseSheetMasterKind kind) =>
        $"api/OpCaseSheetMaster/{kind.ToString().ToLowerInvariant()}";

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var responseBody = await response.Content.ReadAsStringAsync();
        throw new HttpRequestException(
            $"Request failed with status {(int)response.StatusCode} ({response.StatusCode}): {responseBody}",
            null,
            response.StatusCode);
    }
}
