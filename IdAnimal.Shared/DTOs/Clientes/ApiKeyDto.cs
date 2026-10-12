namespace IdAnimal.Shared.DTOs.Clientes;

/// Una clave de API del cliente, como la lista el backend. Nunca trae la
/// clave en claro: esa sale una sola vez, en ApiKeyCreadaDto.
public class ApiKeyDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Prefix { get; set; } = string.Empty;
    public string? CreatedByNombre { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public string? LastUsedAt { get; set; }
    public string? RevokedAt { get; set; }
}
