namespace IdAnimal.Shared.DTOs;

/// Una persona con acceso a un establecimiento (GET /api/v1/establecimientos/{id}/miembros).
/// Los nombres calzan con el snake_case del backend vía ApiJson.Options.
public class MiembroDto
{
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }

    /// "owner" | "encargado" | "peon".
    public string Role { get; set; } = string.Empty;

    public string? AddedVia { get; set; }
    public string? AddedAt { get; set; }
}
