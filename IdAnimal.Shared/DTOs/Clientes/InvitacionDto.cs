using System.Text.Json.Serialization;
using IdAnimal.Shared.Json;

namespace IdAnimal.Shared.DTOs.Clientes;

public class InvitacionDto
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    /// El backend lo manda como INTEGER (0/1), no como bool.
    [JsonConverter(typeof(LenientBoolConverter))]
    public bool IsAdmin { get; set; }
    public string ExpiresAt { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
    public string? InvitadoPor { get; set; }
}
