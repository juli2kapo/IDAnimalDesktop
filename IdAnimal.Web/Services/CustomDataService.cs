using IdAnimal.Shared.DTOs;

namespace IdAnimal.Web.Services;

public class CustomDataService
{
    private readonly ApiClient _apiClient;

    public CustomDataService(ApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<List<CustomDataColumnDto>?> GetAllColumnsAsync()
    {
        return await _apiClient.GetAsync<List<CustomDataColumnDto>>("/api/v1/datos-custom");
    }

    public async Task<CustomDataColumnDto?> GetColumnByIdAsync(int id)
    {
        return await _apiClient.GetAsync<CustomDataColumnDto>($"/api/v1/datos-custom/{id}");
    }

    public async Task<(bool Ok, string? Error)> CreateColumnAsync(CustomDataColumnDto column)
        => await ApiClient.ResultadoAsync(await _apiClient.PostAsync("/api/v1/datos-custom", column));

    public async Task<(bool Ok, string? Error)> UpdateColumnAsync(int id, CustomDataColumnDto column)
        => await ApiClient.ResultadoAsync(await _apiClient.PutAsync($"/api/v1/datos-custom/{id}", column));

    public async Task<(bool Ok, string? Error)> DeleteColumnAsync(int id)
        => await ApiClient.ResultadoAsync(await _apiClient.DeleteAsync($"/api/v1/datos-custom/{id}"));
}
