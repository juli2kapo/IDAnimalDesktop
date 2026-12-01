using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using IdAnimal.Shared.Json;

namespace IdAnimal.Shared.DTOs;

public class EstablishmentDto
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Escribí el nombre del establecimiento.")]
    public string Name { get; set; } = string.Empty;

    /// El backend las manda null (todas las filas de producción) — opcionales.
    [JsonConverter(typeof(LenientNullableDateTimeConverter))]
    public DateTime? RegisterDate { get; set; }

    [JsonConverter(typeof(LenientNullableDateTimeConverter))]
    public DateTime? EstablishmentRegisterDate { get; set; }

    [Required(ErrorMessage = "Escribí la provincia.")]
    public string Province { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Renspa { get; set; } = string.Empty;
    public int CattleCount { get; set; }

    /// Rol del usuario en este establecimiento: "owner" | "encargado" | "peon".
    /// Null si el backend no lo manda.
    public string? Role { get; set; }
}
