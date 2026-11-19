using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IdAnimal.Shared.Json;

/// <summary>
/// Lee fechas opcionales del backend sin romper la deserialización de todo el objeto:
/// null, "" o un texto que no se puede interpretar quedan en null en vez de tirar
/// JsonException. Acepta ISO 8601 y también "yyyy-MM-dd HH:mm:ss" (con espacio)
/// y "yyyy-MM-dd". Escribe en ISO 8601 (o null).
/// </summary>
public sealed class LenientNullableDateTimeConverter : JsonConverter<DateTime?>
{
    private static readonly string[] Formats =
    {
        "yyyy-MM-dd HH:mm:ss.FFFFFFF",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm",
        "yyyy-MM-dd",
    };

    public override bool HandleNull => true;

    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.String:
                if (reader.TryGetDateTime(out var iso)) return iso;
                var text = reader.GetString();
                if (string.IsNullOrWhiteSpace(text)) return null;
                text = text.Trim();
                if (DateTime.TryParseExact(text, Formats, CultureInfo.InvariantCulture,
                        DateTimeStyles.AllowWhiteSpaces, out var exact))
                    return exact;
                if (DateTime.TryParse(text, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out var loose))
                    return loose;
                return null;
            default:
                // Número, objeto, array, bool: no es una fecha. Lo saltamos entero.
                reader.Skip();
                return null;
        }
    }

    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (value.HasValue) writer.WriteStringValue(value.Value);
        else writer.WriteNullValue();
    }
}
