using System.Globalization;

namespace IdAnimal.Web.Services;

/// <summary>
/// Fechas y horas que manda el backend, mostradas en hora argentina.
/// El backend guarda y devuelve UTC como texto: "2026-11-20 03:30:00" (sin
/// offset) o ISO 8601 ("2026-11-27T14:37:57.863482+00:00"). Imprimirlas tal
/// cual las adelanta 3 horas para el usuario.
/// </summary>
public static class FechaAr
{
    // Argentina es UTC-3 todo el año (sin horario de verano): offset fijo, sin
    // depender de la base de zonas horarias del servidor (Linux vs Windows).
    private static readonly TimeSpan HoraArgentina = TimeSpan.FromHours(-3);

    /// <summary>
    /// Timestamp UTC del backend → "dd/MM/yyyy HH:mm" en hora argentina.
    /// Una fecha sola ("2026-05-01") no tiene hora que convertir: se muestra
    /// "01/05/2026" sin correrla de día. Vacío → "—"; ilegible → el texto tal cual.
    /// </summary>
    public static string Mostrar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return "—";
        var texto = valor.Trim();

        if (DateOnly.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var soloFecha))
            return soloFecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        return DateTimeOffset.TryParse(texto, CultureInfo.InvariantCulture,
                   DateTimeStyles.AssumeUniversal, out var f)
            ? f.ToOffset(HoraArgentina).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
            : texto;
    }
}
