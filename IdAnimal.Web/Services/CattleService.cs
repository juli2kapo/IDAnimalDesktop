using IdAnimal.Shared.DTOs;
using Microsoft.AspNetCore.Components.Forms;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace IdAnimal.Web.Services;

public class CattleService
{
    private readonly ApiClient _apiClient;

    public CattleService(ApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<List<CattleDto>?> GetAllAsync(int? establishmentId = null)
    {
        var endpoint = establishmentId.HasValue
            ? $"/api/v1/ganado?establishment_id={establishmentId.Value}"
            : "/api/v1/ganado";

        return await _apiClient.GetAsync<List<CattleDto>>(endpoint);
    }

    public async Task<CattleDetailDto?> GetByIdAsync(int id)
    {
        return await _apiClient.GetAsync<CattleDetailDto>($"/api/v1/ganado/{id}");
    }

    /// <summary>
    /// Último pesaje con peso de una caravana electrónica (para la ficha PDF).
    /// El backend solo devuelve pesajes de sesiones que subió este usuario: si
    /// no hay, o algo falla, vuelve (null, null) y la ficha no lo muestra.
    /// </summary>
    public async Task<(string? Fecha, decimal? Peso)> GetUltimoPesajeAsync(string? eid)
    {
        if (string.IsNullOrWhiteSpace(eid)) return (null, null);
        try
        {
            var lista = await _apiClient.GetAsync<List<JsonElement>>(
                $"/api/v1/pesajes/animales/{Uri.EscapeDataString(eid.Trim())}?limit=20");
            // Vienen del más nuevo al más viejo; un pesaje sin peso no cuenta.
            foreach (var ev in lista ?? new())
            {
                if (ev.ValueKind != JsonValueKind.Object) continue;
                if (!ev.TryGetProperty("peso_kg", out var p) || p.ValueKind != JsonValueKind.Number) continue;
                var peso = p.GetDecimal();
                if (peso <= 0) continue;
                var fecha = ev.TryGetProperty("pesado_en", out var f) && f.ValueKind == JsonValueKind.String
                    ? f.GetString() : null;
                return (fecha, peso);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CattleService] No se pudo leer el último pesaje: {ex.Message}");
        }
        return (null, null);
    }

    /// Contadores que calcula el servidor. No se mandan nunca: el backend los
    /// tipa como int y un null explícito (PhotoCount es int?) daba 422 en todo
    /// alta y edición desde la web.
    private static readonly string[] CamposSoloLectura =
    {
        "image_count", "photo_count", "video_count",
    };

    private static JsonObject CuerpoParaGuardar(CattleDto dto)
    {
        // Backend Python exige dict (no null) para custom_data.
        dto.CustomData ??= new Dictionary<string, string>();
        // Nombre opcional: vacío o solo espacios se guarda como "sin nombre".
        dto.Name = string.IsNullOrWhiteSpace(dto.Name) ? null : dto.Name.Trim();
        var cuerpo = JsonSerializer.SerializeToNode(dto, ApiJson.Options)!.AsObject();
        foreach (var campo in CamposSoloLectura) cuerpo.Remove(campo);
        return cuerpo;
    }

    /// Ok = el backend aceptó; si no, Error trae su motivo (o null).
    public async Task<(bool Ok, string? Error)> CreateAsync(CattleDto dto)
    {
        var response = await _apiClient.PostAsync("/api/v1/ganado", CuerpoParaGuardar(dto));
        return await ApiClient.ResultadoAsync(response);
    }

    /// Campos que el PUT /ganado/{id} aplica solo si vienen (exclude_unset, en
    /// el backend desde 0982713): una clave ausente no se toca, un null
    /// explícito borra. Nombres JSON (snake_case de ApiJson.Options).
    private static readonly string[] CamposSoloSiCambian =
    {
        // Base del animal. El peso que muestra la web es el último pesaje si
        // la columna está vacía: mandarlo sin cambios lo dejaba fijo.
        "caravan", "name", "weight", "origin", "age", "gender", "gdm",
        // Ficha extendida.
        "birth_date", "sanitary_history", "feed_pasture_pct", "feed_feedlot_pct",
        "feed_organic_pct", "weight_progress_pct", "certifications",
        // Datos de campo (los carga la app).
        "category", "breed", "dentition", "body_condition", "reproductive_status",
    };

    /// Guarda la edición de un animal. `cargado` es el animal tal como vino del
    /// servidor al abrir la pantalla: solo se mandan los campos que el usuario
    /// cambió respecto de él, así no se pisa lo que la app sincronizó mientras
    /// tanto ni se fija el peso del último pesaje.
    public async Task<(bool Ok, string? Error)> UpdateAsync(int id, CattleDto dto, CattleDto cargado)
    {
        var cuerpo = CuerpoParaGuardar(dto);
        var antes = JsonSerializer.SerializeToNode(cargado, ApiJson.Options)!.AsObject();
        foreach (var campo in CamposSoloSiCambian)
        {
            if (JsonNode.DeepEquals(cuerpo[campo], antes[campo]))
                cuerpo.Remove(campo);
        }
        var response = await _apiClient.PutAsync($"/api/v1/ganado/{id}", cuerpo);
        return await ApiClient.ResultadoAsync(response);
    }

    /// Copia profunda (para guardar el estado cargado antes de editar).
    public static CattleDto Copiar(CattleDto dto)
        => JsonSerializer.Deserialize<CattleDto>(
            JsonSerializer.Serialize(dto, ApiJson.Options), ApiJson.Options)!;

    public async Task<(bool Ok, string? Error)> DeleteAsync(int id)
    {
        var response = await _apiClient.DeleteAsync($"/api/v1/ganado/{id}");
        return await ApiClient.ResultadoAsync(response);
    }

    public async Task<(bool Ok, string? Error)> UploadImageAsync(string? cattleId, IBrowserFile file, string imageType)
    {
        long maxFileSize = 1024 * 1024 * 5; // 5MB

        try
        {
            using var content = new MultipartFormDataContent();

            // El backend Python espera nombres en snake_case (ver app/routers/ganado.py).
            content.Add(new StringContent(cattleId ?? ""), "cattle_global_id");
            content.Add(new StringContent(imageType), "image_type");

            var fileContent = new StreamContent(file.OpenReadStream(maxFileSize));
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
            content.Add(fileContent, "file", file.Name);

            var response = await _apiClient.PostContentAsync(
                "/api/v1/ganado/upload-imagen", content);
            return await ApiClient.ResultadoAsync(response);
        }
        catch (IOException)
        {
            // OpenReadStream corta cuando el archivo pasa el máximo.
            return (false, "el archivo es muy grande (máximo 5 MB)");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Service Upload Error: {ex.Message}");
            return (false, "no se pudo conectar con el servidor");
        }
    }
}
