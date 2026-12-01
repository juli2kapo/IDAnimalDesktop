using System.Text;
using ZXing;
using ZXing.QrCode;
using ZXing.QrCode.Internal;

namespace IdAnimal.Web.Services;

/// <summary>
/// Genera el QR de la ficha pública de un animal.
///
/// Devuelve SVG (no PNG) a propósito: el QR se imprime y se pega en el corral o
/// en el catálogo, y el vectorial se mantiene nítido a cualquier tamaño. Además
/// evita depender de System.Drawing / ImageSharp para rasterizar.
/// </summary>
public class QrService
{
    /// <summary>Módulos de silencio alrededor del código. El estándar pide 4.</summary>
    private const int QuietZone = 4;

    /// <summary>URL pública de un animal, la que codifica el QR.</summary>
    public static string PublicUrl(string globalId) => $"https://app.idanimal.tech/a/{globalId}";

    /// <summary>Texto accesible por defecto: el QR de la ficha pública de un animal.</summary>
    public const string FichaAnimalLabel = "Código QR de la ficha del animal";

    /// <summary>
    /// SVG del QR de <paramref name="content"/>. <paramref name="pixelSize"/> es el
    /// lado en píxeles del viewBox; el SVG escala solo. <paramref name="label"/> es
    /// el aria-label del SVG (lo que lee un lector de pantalla).
    /// </summary>
    public string ToSvg(string content, int pixelSize = 512, string label = FichaAnimalLabel)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("El contenido del QR no puede estar vacío.", nameof(content));

        // Matriz cruda (1x1 por módulo) y el SVG lo armamos nosotros: así el
        // tamaño final lo decide el viewBox y no hay reescalado borroso.
        var matrix = Matriz(content);
        int w = matrix.Width, h = matrix.Height;

        var path = new StringBuilder();
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (matrix[x, y])
                {
                    // Un rect por módulo, como comandos de path: pesa bastante
                    // menos que <rect> sueltos cuando el QR tiene cientos.
                    path.Append("M").Append(x).Append(' ').Append(y).Append("h1v1h-1z");
                }
            }
        }

        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{pixelSize}" height="{pixelSize}" shape-rendering="crispEdges" role="img" aria-label="{System.Net.WebUtility.HtmlEncode(label)}">
            <rect width="{w}" height="{h}" fill="#ffffff"/>
            <path d="{path}" fill="#000000"/>
            </svg>
            """;
    }

    private static ZXing.Common.BitMatrix Matriz(string content)
    {
        var writer = new QRCodeWriter();
        var hints = new Dictionary<EncodeHintType, object>
        {
            // M tolera ~15% de daño: suficiente para una etiqueta que se ensucia
            // en el corral, sin agrandar demasiado la grilla.
            [EncodeHintType.ERROR_CORRECTION] = ErrorCorrectionLevel.M,
            [EncodeHintType.CHARACTER_SET] = "UTF-8",
            [EncodeHintType.MARGIN] = QuietZone,
        };
        return writer.encode(content, ZXing.BarcodeFormat.QR_CODE, 0, 0, hints);
    }

    /// <summary>
    /// PNG del QR de <paramref name="content"/>, para el PDF:
    /// el reporte no acepta SVG. Se arma a mano (zlib de .NET + CRC), sin
    /// System.Drawing, que en Linux no anda.
    /// </summary>
    public static byte[] ToPng(string content, int pixelesPorModulo = 8)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("El contenido del QR no puede estar vacío.", nameof(content));

        var matrix = Matriz(content);
        int lado = matrix.Width * pixelesPorModulo;

        // RGB de 8 bits, el PNG más común. Cada fila empieza con el byte de
        // filtro (0 = sin filtro).
        int bytesFila = 1 + lado * 3;
        var crudo = new byte[lado * bytesFila];
        for (int y = 0; y < lado; y++)
        {
            int fila = y * bytesFila;
            crudo[fila] = 0;
            for (int x = 0; x < lado; x++)
            {
                byte v = matrix[x / pixelesPorModulo, y / pixelesPorModulo] ? (byte)0 : (byte)255;
                int i = fila + 1 + x * 3;
                crudo[i] = v; crudo[i + 1] = v; crudo[i + 2] = v;
            }
        }

        byte[] comprimido;
        using (var ms = new MemoryStream())
        {
            using (var z = new System.IO.Compression.ZLibStream(ms, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
                z.Write(crudo, 0, crudo.Length);
            comprimido = ms.ToArray();
        }

        using var png = new MemoryStream();
        png.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        var ihdr = new byte[13];
        EscribirBigEndian(ihdr, 0, (uint)lado);
        EscribirBigEndian(ihdr, 4, (uint)lado);
        ihdr[8] = 8;  // bits por muestra
        ihdr[9] = 2;  // color RGB
        EscribirChunk(png, "IHDR", ihdr);
        EscribirChunk(png, "IDAT", comprimido);
        EscribirChunk(png, "IEND", Array.Empty<byte>());
        return png.ToArray();
    }

    private static void EscribirChunk(Stream s, string tipo, byte[] datos)
    {
        var largo = new byte[4];
        EscribirBigEndian(largo, 0, (uint)datos.Length);
        s.Write(largo);
        var tipoBytes = Encoding.ASCII.GetBytes(tipo);
        s.Write(tipoBytes);
        s.Write(datos);
        var crc = new byte[4];
        EscribirBigEndian(crc, 0, Crc32(tipoBytes, datos));
        s.Write(crc);
    }

    private static void EscribirBigEndian(byte[] b, int i, uint v)
    {
        b[i] = (byte)(v >> 24); b[i + 1] = (byte)(v >> 16);
        b[i + 2] = (byte)(v >> 8); b[i + 3] = (byte)v;
    }

    private static uint Crc32(byte[] a, byte[] b)
    {
        uint c = 0xFFFFFFFF;
        foreach (var arr in new[] { a, b })
            foreach (var x in arr)
            {
                c ^= x;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
            }
        return c ^ 0xFFFFFFFF;
    }

    /// <summary>SVG del QR listo para embeber en un <c>src</c> de <c>&lt;img&gt;</c>.</summary>
    public string ToDataUri(string content, int pixelSize = 512)
    {
        var svg = ToSvg(content, pixelSize);
        var b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
        return $"data:image/svg+xml;base64,{b64}";
    }
}
