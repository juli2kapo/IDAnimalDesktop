using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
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

    /// Como GetByIdAsync, con el código HTTP: 404 = no existe (o no es tuyo),
    /// cualquier otro fallo = no se pudo cargar.
    public Task<(EstablishmentDto? Data, int Status)> GetByIdConEstadoAsync(int id)
        => _apiClient.GetConEstadoAsync<EstablishmentDto>($"/api/v1/establecimientos/{id}");

    /// Campos opcionales: un texto vacío va como null (no como ""), así el
    /// backend guarda "sin dato" y no un string vacío.
    private static readonly string[] OpcionalesVacioEsNull = { "province", "postal_code", "renspa" };

    private static JsonObject Cuerpo(EstablishmentDto dto)
    {
        var cuerpo = JsonSerializer.SerializeToNode(dto, ApiJson.Options)!.AsObject();
        foreach (var campo in OpcionalesVacioEsNull)
        {
            if (cuerpo[campo] is JsonValue v && v.TryGetValue<string>(out var texto)
                && string.IsNullOrWhiteSpace(texto))
                cuerpo[campo] = null;
        }
        return cuerpo;
    }

    /// <summary>
    /// Ok = el backend aceptó. Si no, Error trae su mensaje ("Solo el dueño…")
    /// cuando lo manda, para mostrarlo tal cual en vez de un texto genérico.
    /// </summary>
    public async Task<(bool Ok, string? Error)> CreateAsync(EstablishmentDto dto)
        => await Resultado(await _apiClient.PostAsync("/api/v1/establecimientos", Cuerpo(dto)));

    public async Task<(bool Ok, string? Error)> UpdateAsync(int id, EstablishmentDto dto)
        => await Resultado(await _apiClient.PutAsync($"/api/v1/establecimientos/{id}", Cuerpo(dto)));

    public async Task<(bool Ok, string? Error)> DeleteAsync(int id)
        => await Resultado(await _apiClient.DeleteAsync($"/api/v1/establecimientos/{id}"));

    private static Task<(bool Ok, string? Error)> Resultado(HttpResponseMessage response)
        => ApiClient.ResultadoAsync(response);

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
    public async Task<(bool Ok, string? Error)> SetRolAsync(int id, int userId, string role)
        => await Resultado(await _apiClient.PutAsync(
            $"/api/v1/establecimientos/{id}/miembros/{userId}", new { role }));

    public async Task<(bool Ok, string? Error)> QuitarMiembroAsync(int id, int userId)
        => await Resultado(await _apiClient.DeleteAsync($"/api/v1/establecimientos/{id}/miembros/{userId}"));

    /// <summary>Personas quitadas que todavía no pueden volver con el QR.</summary>
    public async Task<List<QuitadoDto>?> GetQuitadosAsync(int id)
        => await _apiClient.GetAsync<List<QuitadoDto>>($"/api/v1/establecimientos/{id}/quitados");

    /// <summary>
    /// Deja que una persona quitada vuelva a entrar con el QR (entra como peón).
    /// No la suma sola: tiene que volver a escanear el código.
    /// </summary>
    public async Task<(bool Ok, string? Error)> ReadmitirAsync(int id, int userId)
        => await Resultado(await _apiClient.DeleteAsync($"/api/v1/establecimientos/{id}/quitados/{userId}"));
}
