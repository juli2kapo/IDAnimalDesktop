using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IdAnimal.Shared.Json;

/// <summary>
/// Lee los flags del backend como bool aunque vengan como número. La base guarda
/// los flags como INTEGER (0/1) y el backend los devuelve tal cual, así que
/// "is_admin": 0 llega como número: con el bool por defecto de System.Text.Json
/// eso tira JsonException y, en Blazor Server, mata el circuito entero.
///
/// Acepta true/false, cualquier número (0 = false, distinto de 0 = true) y los
/// textos "0"/"1"/"true"/"false". null o un valor ilegible quedan en false.
/// Escribe un bool JSON normal.
/// </summary>
public sealed class LenientBoolConverter : JsonConverter<bool>
{
    public override bool HandleNull => true;

    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => LenientBool.Read(ref reader) ?? false;

    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options)
        => writer.WriteBooleanValue(value);
}

/// <summary>
/// Igual que <see cref="LenientBoolConverter"/> pero para flags opcionales
/// (p. ej. is_match, que es NULL cuando la verificación no llegó a comparar).
/// null o un valor ilegible quedan en null.
/// </summary>
public sealed class LenientNullableBoolConverter : JsonConverter<bool?>
{
    public override bool HandleNull => true;

    public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => LenientBool.Read(ref reader);

    public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options)
    {
        if (value.HasValue) writer.WriteBooleanValue(value.Value);
        else writer.WriteNullValue();
    }
}

internal static class LenientBool
{
    public static bool? Read(ref Utf8JsonReader reader)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.True:
                return true;
            case JsonTokenType.False:
                return false;
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.Number:
                if (reader.TryGetInt64(out var n)) return n != 0;
                if (reader.TryGetDouble(out var d)) return d != 0;
                return null;
            case JsonTokenType.String:
                var text = reader.GetString()?.Trim();
                if (string.IsNullOrEmpty(text)) return null;
                if (bool.TryParse(text, out var b)) return b;
                if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var s))
                    return s != 0;
                return null;
            default:
                // Objeto o array: no es un flag. Lo saltamos entero.
                reader.Skip();
                return null;
        }
    }
}
