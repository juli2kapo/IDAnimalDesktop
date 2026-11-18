namespace IdAnimal.Shared.DTOs;

/// Código de invitación de un establecimiento (POST /api/v1/establecimientos/{id}/invitacion).
/// <c>Url</c> es lo que codifica el QR: https://app.idanimal.tech/unirse/{token}.
public class InvitacionQrDto
{
    public string Token { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}
