using System.ComponentModel.DataAnnotations;

namespace IdAnimal.Shared.DTOs;

public class RegisterRequest
{
    [Required(ErrorMessage = "Escribí tu email.")]
    [EmailAddress(ErrorMessage = "Ese email no parece válido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Elegí una contraseña.")]
    [MinLength(6, ErrorMessage = "La contraseña tiene que tener al menos 6 caracteres.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribí tu nombre.")]
    public string FullName { get; set; } = string.Empty;
}
