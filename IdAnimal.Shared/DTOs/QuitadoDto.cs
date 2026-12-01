namespace IdAnimal.Shared.DTOs;

/// Una persona que el dueño quitó de un establecimiento y que todavía no puede
/// volver a entrar con el QR (GET /api/v1/establecimientos/{id}/quitados).
/// Los nombres calzan con el snake_case del backend vía ApiJson.Options.
public class QuitadoDto
{
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }

    /// Fecha UTC en texto, como la manda el backend (mostrar con FechaAr).
    public string? RemovedAt { get; set; }
}
