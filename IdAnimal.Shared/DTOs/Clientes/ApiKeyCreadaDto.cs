namespace IdAnimal.Shared.DTOs.Clientes;

/// La clave viene UNA sola vez, al crear. Después no se puede recuperar.
public class ApiKeyCreadaDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Prefix { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
}
