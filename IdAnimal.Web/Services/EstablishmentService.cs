using System.Net.Http.Json;
using IdAnimal.Shared.DTOs;

namespace IdAnimal.Web.Services;

public class EstablishmentService
{
    private readonly ApiClient _apiClient;

    public EstablishmentService(ApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<List<EstablishmentDto>?> GetAllAsync()
    {
        return await _apiClient.GetAsync<List<EstablishmentDto>>("/api/v1/establecimientos");
    }

    public async Task<EstablishmentDto?> GetByIdAsync(int id)
    {
        return await _apiClient.GetAsync<EstablishmentDto>($"/api/v1/establecimientos/{id}");
    }

    /// <summary>
    /// Ok = el backend aceptó. Si no, Error trae su mensaje ("Solo el dueño…")
    /// cuando lo manda, para mostrarlo tal cual en vez de un texto genérico.
    /// </summary>
    public async Task<(bool Ok, string? Error)> CreateAsync(EstablishmentDto dto)
        => await Resultado(await _apiClient.PostAsync("/api/v1/establecimientos", dto));

    public async Task<(bool Ok, string? Error)> UpdateAsync(int id, EstablishmentDto dto)
        => await Resultado(await _apiClient.PutAsync($"/api/v1/establecimientos/{id}", dto));

    public async Task<(bool Ok, string? Error)> DeleteAsync(int id)
        => await Resultado(await _apiClient.DeleteAsync($"/api/v1/establecimientos/{id}"));

    private static async Task<(bool Ok, string? Error)> Resultado(HttpResponseMessage response)
        => response.IsSuccessStatusCode
            ? (true, null)
            : (false, await ApiClient.LeerErrorAsync(response));

    // ── Personas y código QR (solo el dueño) ─────────────────────────────

    /// <summary>
    /// Código de invitación vigente. El backend devuelve el activo o crea uno si
    /// no hay, así que llamarlo varias veces no cambia el QR.
    /// </summary>
    public async Task<InvitacionQrDto?> GetInvitacionAsync(int id)
    {
        var response = await _apiClient.PostAsync($"/api/v1/establecimientos/{id}/invitacion", new { });
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<InvitacionQrDto>(ApiJson.Options);
    }

    /// <summary>
    /// Revoca el código actual y crea uno nuevo: el QR anterior deja de servir.
    /// </summary>
    public async Task<bool> CambiarCodigoAsync(int id)
    {
        var revocado = await _apiClient.DeleteAsync($"/api/v1/establecimientos/{id}/invitacion");
        if (!revocado.IsSuccessStatusCode) return false;
        return await GetInvitacionAsync(id) != null;
    }

    public async Task<List<MiembroDto>?> GetMiembrosAsync(int id)
    {
        return await _apiClient.GetAsync<List<MiembroDto>>($"/api/v1/establecimientos/{id}/miembros");
    }

    /// <summary><paramref name="role"/>: "encargado" o "peon".</summary>
    public async Task<bool> SetRolAsync(int id, int userId, string role)
    {
        var response = await _apiClient.PutAsync(
            $"/api/v1/establecimientos/{id}/miembros/{userId}", new { role });
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> QuitarMiembroAsync(int id, int userId)
    {
        var response = await _apiClient.DeleteAsync($"/api/v1/establecimientos/{id}/miembros/{userId}");
        return response.IsSuccessStatusCode;
    }
}
