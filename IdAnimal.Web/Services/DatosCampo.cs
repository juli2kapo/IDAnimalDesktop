namespace IdAnimal.Web.Services;

/// <summary>
/// Opciones y etiquetas de los datos de campo del animal. Tienen que ser las
/// MISMAS que la app (sumato_field/lib/core/models/animal_fields.dart) y el
/// backend (OPCIONES_* en sumato_backend/app/database.py): el backend
/// rechaza (422) cualquier valor fuera de estas listas.
/// </summary>
public static class DatosCampo
{
    public const string Vacio = "—";

    public static readonly IReadOnlyList<string> Sexos = new[] { "Macho", "Hembra" };

    public static readonly IReadOnlyList<string> Categorias = new[]
    {
        "Ternero", "Ternera", "Novillito", "Novillo", "Vaquillona", "Vaca", "Toro",
    };

    public static readonly IReadOnlyList<int> Denticiones = new[] { 0, 2, 4, 6, 8 };

    public const string AyudaDenticion =
        "0 = ternero (dientes de leche) · 2, 4, 6 = dientes permanentes · 8 = boca llena";

    public static readonly IReadOnlyList<int> CondicionesCorporales = new[] { 1, 2, 3, 4, 5 };

    public const string AyudaCondicionCorporal = "1 = muy flaco · 3 = normal · 5 = muy gordo";

    public static readonly IReadOnlyList<string> EstadosReproductivos = new[]
    {
        "Preñada", "Vacía", "En servicio",
    };

    /// Lleva las formas conocidas ("M", "macho", "H", "F", "hembra") a
    /// "Macho"/"Hembra", que es como se guarda. Null si está vacío o no se
    /// reconoce.
    public static string? NormalizarSexo(string? raw)
    {
        var v = raw?.Trim().ToLowerInvariant();
        return v switch
        {
            "m" or "macho" => "Macho",
            "h" or "f" or "hembra" => "Hembra",
            _ => null,
        };
    }

    public static bool EsHembra(string? sexo) => NormalizarSexo(sexo) == "Hembra";

    public static string Sexo(string? sexo)
        => NormalizarSexo(sexo) ?? (string.IsNullOrWhiteSpace(sexo) ? Vacio : sexo.Trim());

    public static string EtiquetaDenticion(int d) => d == 8 ? "Boca llena" : $"{d} dientes";

    public static string Denticion(int? d) => d is int v ? EtiquetaDenticion(v) : Vacio;

    public static string CondicionCorporal(int? c) => c is int v ? $"{v} de 5" : Vacio;

    public static string Texto(string? s) => string.IsNullOrWhiteSpace(s) ? Vacio : s.Trim();
}
