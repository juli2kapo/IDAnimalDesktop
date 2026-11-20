namespace IdAnimal.Web.Components.Shared;

/// <summary>
/// La página es solo del portal de clientes (aseguradoras, token con typ="client").
/// Un productor que entra se manda a su inicio ("/"). Lo aplica GuardSesion
/// desde Routes.razor.
///
/// No se usa [Authorize(Policy=…)] a propósito: la app no tiene middleware de
/// autenticación del lado del servidor (la sesión vive en el JWT de
/// ProtectedLocalStorage), y un endpoint con metadata de autorización sin
/// UseAuthorization tira al servir la página.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class SoloClienteAttribute : Attribute { }

/// <summary>
/// La página es solo de productores (token sin typ, o typ distinto de "client").
/// Un usuario de cliente que entra se manda a su inicio ("/cliente").
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class SoloProductorAttribute : Attribute { }

public static class TipoSesion
{
    public const string HomeCliente = "/cliente";
    public const string HomeProductor = "/";
}
