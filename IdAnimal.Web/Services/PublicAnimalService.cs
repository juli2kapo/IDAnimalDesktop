using System.Net.Http.Json;

namespace IdAnimal.Web.Services;

/// <summary>
/// Ficha pública de un animal (la que abre el QR). No usa <see cref="ApiClient"/>
/// a propósito: ese adjunta el JWT y lo lee de ProtectedLocalStorage, que no está
/// disponible durante el prerender ni para un visitante sin sesión.
/// </summary>
public class PublicAnimalService
{
    private readonly HttpClient _http;

    public PublicAnimalService(HttpClient http)
    {
        _http = http;
        _http.BaseAddress = new Uri(ApiUrl.BaseUrl);
    }

    /// NoEncontrado = el backend dijo 404 (el código no es de ningún animal).
    /// Animal null con NoEncontrado false = no se pudo cargar (backend caído,
    /// red, 500): la página lo dice así, en vez de "no encontrado".
    public async Task<(PublicAnimalDto? Animal, bool NoEncontrado)> GetByGlobalIdAsync(string globalId)
    {
        try
        {
            var resp = await _http.GetAsync($"/api/v1/publico/animal/{Uri.EscapeDataString(globalId)}");
            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return (null, true);
            if (!resp.IsSuccessStatusCode) return (null, false);
            return (await resp.Content.ReadFromJsonAsync<PublicAnimalDto>(ApiJson.Options), false);
        }
        catch (Exception)
        {
            return (null, false);
        }
    }
}

public class PublicAnimalDto
{
    public string GlobalId { get; set; } = string.Empty;
    public string Caravan { get; set; } = string.Empty;
    public string? Eid { get; set; }
    public string? Name { get; set; }
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? EstablishmentName { get; set; }
    public string? ImageUrl { get; set; }
    public int ImageCount { get; set; }
    public Dictionary<string, string> CustomData { get; set; } = new();
}
