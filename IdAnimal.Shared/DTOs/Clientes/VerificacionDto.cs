using System.Text.Json.Serialization;
using IdAnimal.Shared.Json;

namespace IdAnimal.Shared.DTOs.Clientes;

/// Una fila del historial. `Origen` es "campo" (la app) o "cliente" (el portal).
public class VerificacionDto
{
    public string Origen { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
    /// El historial sale de la base: is_match es INTEGER (0/1) o NULL.
    [JsonConverter(typeof(LenientNullableBoolConverter))]
    public bool? IsMatch { get; set; }
    public double? Distance { get; set; }
    public double? Threshold { get; set; }
    public string? Reason { get; set; }
    public string? Outcome { get; set; }
    /// Nombre de la clave de API que la disparó. Null = la hizo una persona.
    public string? ApiKeyNombre { get; set; }
}
