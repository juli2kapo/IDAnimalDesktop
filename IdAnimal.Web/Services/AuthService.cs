using System.Net.Http.Json;
using IdAnimal.Shared.DTOs;
using IdAnimal.Shared.DTOs.Clientes;

namespace IdAnimal.Web.Services;

public class AuthService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public AuthService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;

        var baseUrl = "https://api.idanimal.tech";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    /// Prueba la puerta de productor y, si rechaza, la de cliente.
    ///
    /// El usuario no elige "soy cliente": escribe su email y cae donde
    /// corresponde. El claim `typ` del token que vuelve decide el nav.
    ///
    /// Un 401 de la primera puerta NO es un error a mostrar: es la señal de
    /// que hay que probar la otra (el backend da el mismo 401 a un usuario de
    /// cliente que entra por la puerta de productor). Un 403 sí es final: la
    /// contraseña era correcta pero el usuario está inactivo.
    ///
    /// Error distingue: credenciales malas, usuario inactivo, y servidor o red
    /// caídos (para no decirle "contraseña incorrecta" a quien no tiene señal).
    public async Task<(LoginResponse? Respuesta, string? Error)> LoginAsync(LoginRequest request)
    {
        const string credencialesMalas = "Email o contraseña incorrectos.";
        try
        {
            var r = await _httpClient.PostAsJsonAsync(
                "/api/v1/auth/login", request, ApiJson.Options);
            if (r.IsSuccessStatusCode)
            {
                var resp = await r.Content.ReadFromJsonAsync<LoginResponse>(ApiJson.Options);
                return resp is null ? (null, SinConexion) : (resp, null);
            }

            if (r.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return (null, await ApiClient.LeerErrorAsync(r) ?? "Usuario inactivo.");

            // 401 -> puede ser un usuario de cliente. Cualquier otro status
            // (500, 422, timeout) es un problema real: no seguir probando.
            if (r.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                return (null, (int)r.StatusCode == 422 ? credencialesMalas : SinConexion);

            var rc = await _httpClient.PostAsJsonAsync(
                "/api/v1/clientes/auth/login", request, ApiJson.Options);
            if (rc.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return (null, credencialesMalas);
            if (rc.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return (null, await ApiClient.LeerErrorAsync(rc) ?? "Usuario inactivo.");
            if (!rc.IsSuccessStatusCode)
                return (null, SinConexion);

            var cli = await rc.Content.ReadFromJsonAsync<ClientLoginResponse>(ApiJson.Options);
            if (cli is null) return (null, SinConexion);

            // Se devuelve el mismo LoginResponse para no tocar a los llamadores:
            // lo que distingue al cliente viaja en el claim `typ` del token.
            return (new LoginResponse
            {
                UserId = cli.UserId,
                Email = cli.Email,
                FullName = cli.FullName,
                Token = cli.Token,
                ExpiresAt = DateTime.Parse(cli.ExpiresAt, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind),
            }, null);
        }
        catch
        {
            return (null, SinConexion);
        }
    }

    private const string SinConexion = "No se pudo conectar. Probá de nuevo.";

    /// 409 = el email ya tiene cuenta; 422 = algún dato no es válido (email
    /// mal escrito, contraseña corta); lo demás, servidor o red.
    public async Task<(LoginResponse? Respuesta, string? Error)> RegisterAsync(RegisterRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                "/api/v1/auth/register", request, ApiJson.Options);

            if (response.IsSuccessStatusCode)
            {
                var resp = await response.Content.ReadFromJsonAsync<LoginResponse>(ApiJson.Options);
                return resp is null ? (null, SinConexion) : (resp, null);
            }

            return (int)response.StatusCode switch
            {
                409 => (null, "Ya hay una cuenta con ese email. Probá iniciar sesión."),
                422 => (null, "Revisá los datos: el email tiene que ser válido y la contraseña de al menos 6 caracteres."),
                _ => (null, SinConexion),
            };
        }
        catch
        {
            return (null, SinConexion);
        }
    }
}
