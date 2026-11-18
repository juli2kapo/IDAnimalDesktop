namespace IdAnimal.Shared.DTOs;

public class EstablishmentDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime RegisterDate { get; set; }
    public DateTime EstablishmentRegisterDate { get; set; }
    public string Province { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Renspa { get; set; } = string.Empty;
    public int CattleCount { get; set; }

    /// Rol del usuario en este establecimiento: "owner" | "encargado" | "peon".
    /// Null si el backend no lo manda.
    public string? Role { get; set; }
}
