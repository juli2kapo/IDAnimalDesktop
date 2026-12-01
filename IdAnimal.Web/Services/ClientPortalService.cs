using System.Net.Http.Json;
using IdAnimal.Shared.DTOs.Clientes;

namespace IdAnimal.Web.Services;

/// Portal de clientes institucionales (aseguradoras).
///
/// Todos los endpoints van scopeados por el `client_id` del token: el servicio
/// nunca manda un id de cliente, porque el backend no lo acepta.
public class ClientPortalService
{
    private readonly ApiClient _apiClient;

    public ClientPortalService(ApiClient apiClient) => _apiClient = apiClient;

    public async Task<ClienteMeDto?> GetMeAsync()
        => await _apiClient.GetAsync<ClienteMeDto>("/api/v1/clientes/me");

    public async Task<DashboardDto?> GetDashboardAsync()
        => await _apiClient.GetAsync<DashboardDto>("/api/v1/clientes/dashboard");

    public async Task<List<ProductorDto>?> GetProductoresAsync()
        => await _apiClient.GetAsync<List<ProductorDto>>("/api/v1/clientes/productores");

    public async Task<AnimalesPageDto?> BuscarAnimalesAsync(
        string? q = null, int? productorId = null, int? establecimientoId = null,
        string? provincia = null, int page = 1, int pageSize = 50)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(q)) qs.Add($"q={Uri.EscapeDataString(q)}");
        if (productorId is int pid) qs.Add($"productor_id={pid}");
        if (establecimientoId is int eid) qs.Add($"establecimiento_id={eid}");
        if (!string.IsNullOrWhiteSpace(provincia))
            qs.Add($"provincia={Uri.EscapeDataString(provincia)}");
        qs.Add($"page={page}");
        qs.Add($"page_size={pageSize}");
        return await _apiClient.GetAsync<AnimalesPageDto>(
            $"/api/v1/clientes/animales?{string.Join("&", qs)}");
    }

    public async Task<AnimalClienteDto?> GetAnimalAsync(string globalId)
        => await _apiClient.GetAsync<AnimalClienteDto>(
            $"/api/v1/clientes/animales/{globalId}");

    /// Como GetAnimalAsync, con el código HTTP: 404 = no existe o no está
    /// vinculado a la cuenta; otro fallo = no se pudo cargar.
    public Task<(AnimalClienteDto? Data, int Status)> GetAnimalConEstadoAsync(string globalId)
        => _apiClient.GetConEstadoAsync<AnimalClienteDto>(
            $"/api/v1/clientes/animales/{globalId}");

    /// Sube una foto del morro y devuelve uno de seis resultados.
    ///
    /// Va por PostContentAsync porque es multipart: ApiJson.Options no aplica
    /// a form data, así que el nombre del campo ("file") va a mano, igual que
    /// en CattleService.UploadImageAsync.
    /// Error trae el motivo del backend cuando el pedido falla (o null).
    public async Task<(VerificacionResultDto? Resultado, string? Error)> VerificarAsync(
        string globalId, Stream foto, string fileName)
    {
        var content = new MultipartFormDataContent();
        var sc = new StreamContent(foto);
        sc.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        content.Add(sc, "file", fileName);

        var r = await _apiClient.PostContentAsync(
            $"/api/v1/clientes/animales/{globalId}/verificar", content);
        if (!r.IsSuccessStatusCode) return (null, await ApiClient.LeerErrorAsync(r));
        return (await r.Content.ReadFromJsonAsync<VerificacionResultDto>(ApiJson.Options), null);
    }

    /// Consulta pública de una invitación. Sin JWT a propósito: el invitado
    /// todavía no tiene cuenta. Ver PublicAnimalService, mismo motivo.
    public async Task<InvitacionPublicaDto?> GetInvitacionAsync(string token)
    {
        try
        {
            using var http = new HttpClient { BaseAddress = new Uri(ApiUrl.BaseUrl) };
            var r = await http.GetAsync($"/api/v1/clientes/invitaciones/{token}");
            if (!r.IsSuccessStatusCode) return null;
            return await r.Content.ReadFromJsonAsync<InvitacionPublicaDto>(ApiJson.Options);
        }
        catch { return null; }
    }

    public async Task<InvitacionCanjeDto?> CanjearInvitacionAsync(
        string token, string fullName, string password)
    {
        try
        {
            using var http = new HttpClient { BaseAddress = new Uri(ApiUrl.BaseUrl) };
            var r = await http.PostAsJsonAsync(
                $"/api/v1/clientes/invitaciones/{token}",
                new { full_name = fullName, password }, ApiJson.Options);
            if (!r.IsSuccessStatusCode) return null;
            return await r.Content.ReadFromJsonAsync<InvitacionCanjeDto>(ApiJson.Options);
        }
        catch { return null; }
    }

    /// Listado de invitaciones pendientes del cliente. Nunca trae el token/url.
    public async Task<List<InvitacionDto>?> GetInvitacionesAsync()
        => await _apiClient.GetAsync<List<InvitacionDto>>("/api/v1/clientes/invitaciones");

    /// La URL de la invitación viene UNA sola vez, en esta respuesta.
    public async Task<InvitacionCreadaDto?> InvitarAsync(string email, bool esAdmin)
    {
        var r = await _apiClient.PostAsync("/api/v1/clientes/invitaciones",
                                           new { email, is_admin = esAdmin });
        if (!r.IsSuccessStatusCode) return null;
        return await r.Content.ReadFromJsonAsync<InvitacionCreadaDto>(ApiJson.Options);
    }

    public async Task<(bool Ok, string? Error)> RevocarInvitacionAsync(int id)
        => await ApiClient.ResultadoAsync(
            await _apiClient.DeleteAsync($"/api/v1/clientes/invitaciones/{id}"));

    // ── Campos custom (columnas) ─────────────────────────────────────────

    public async Task<List<ColumnaClienteDto>?> GetColumnasAsync()
        => await _apiClient.GetAsync<List<ColumnaClienteDto>>("/api/v1/clientes/columnas");

    public async Task<(bool Ok, string? Error)> CrearColumnaAsync(string nombre)
        => await ApiClient.ResultadoAsync(await _apiClient.PostAsync("/api/v1/clientes/columnas",
                new { column_name = nombre }));

    public async Task<(bool Ok, string? Error)> BorrarColumnaAsync(int id)
        => await ApiClient.ResultadoAsync(
            await _apiClient.DeleteAsync($"/api/v1/clientes/columnas/{id}"));

    /// Guarda los valores de los campos propios sobre un animal. `valores` va
    /// keyeado por ID de columna (no por nombre): el llamador tiene que cruzar
    /// contra GetColumnasAsync para armar ese diccionario.
    public async Task<(bool Ok, string? Error)> AnotarAnimalAsync(string globalId, Dictionary<int, string> valores)
        => await ApiClient.ResultadoAsync(await _apiClient.PutAsync(
                $"/api/v1/clientes/animales/{globalId}/datos", new { valores }));

    // ── Usuarios y roles ──────────────────────────────────────────────────

    public async Task<List<UsuarioClienteDto>?> GetUsuariosAsync()
        => await _apiClient.GetAsync<List<UsuarioClienteDto>>("/api/v1/clientes/usuarios");

    public async Task<(bool Ok, string? Error)> SetRolesAsync(int userId, bool admin, bool verify, bool annotate)
        => await ApiClient.ResultadoAsync(await _apiClient.PutAsync(
                $"/api/v1/clientes/usuarios/{userId}/roles",
                new { is_client_admin = admin, can_verify = verify,
                      can_annotate = annotate }));

    // ── Claves de API ─────────────────────────────────────────────────────

    public async Task<List<ApiKeyDto>?> GetApiKeysAsync()
        => await _apiClient.GetAsync<List<ApiKeyDto>>("/api/v1/clientes/api-keys");

    /// La clave en claro viene UNA sola vez, en esta respuesta. Devuelve el
    /// error del backend cuando lo hay (p.ej. el tope de claves activas), para
    /// que la pantalla no diga solo "no se pudo".
    public async Task<(ApiKeyCreadaDto? creada, string? error)> CrearApiKeyAsync(string nombre)
    {
        var r = await _apiClient.PostAsync("/api/v1/clientes/api-keys", new { nombre });
        if (r.IsSuccessStatusCode)
            return (await r.Content.ReadFromJsonAsync<ApiKeyCreadaDto>(ApiJson.Options), null);
        if ((int)r.StatusCode == 409)
        {
            // El backend manda la frase justa (con el límite real) en "error".
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(await r.Content.ReadAsStringAsync());
                if (doc.RootElement.TryGetProperty("error", out var e)
                    && e.ValueKind == System.Text.Json.JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(e.GetString()))
                    return (null, e.GetString());
            }
            catch { /* cuerpo ilegible: usamos el texto fijo */ }
            return (null, "Ya hay 10 claves activas. Revocá alguna antes de crear otra.");
        }
        return (null, "No se pudo crear la clave.");
    }

    public async Task<(bool Ok, string? Error)> RevocarApiKeyAsync(int id)
        => await ApiClient.ResultadoAsync(
            await _apiClient.DeleteAsync($"/api/v1/clientes/api-keys/{id}"));
}
