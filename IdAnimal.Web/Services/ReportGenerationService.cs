using BoldReports.Writer;
using Microsoft.AspNetCore.Hosting;
using System.Data;
using System.Globalization;
using IdAnimal.Shared.DTOs;

namespace IdAnimal.Web.Services
{
    public class ReportGenerationService
    {
        private readonly IWebHostEnvironment _webHostEnvironment;
        // Para bajar la foto de morro que va en la ficha de un animal.
        private readonly HttpClient _http;

        public ReportGenerationService(IWebHostEnvironment webHostEnvironment, HttpClient http)
        {
            _webHostEnvironment = webHostEnvironment;
            _http = http;
        }

        public async Task<byte[]> GenerateCattlePdfReportAsync(List<CattleDto> cattleList, string establishmentName)
        {
            // 1. Create DataTable (The "CSV" replacement)
            var dataTable = new DataTable("CattleDataSet");

            // We use String for everything to ensure the RDL accepts it.
            // The RDL handles the conversion to numbers for the calculations.
            dataTable.Columns.Add("Caravan", typeof(string));
            dataTable.Columns.Add("Name", typeof(string));
            dataTable.Columns.Add("Weight", typeof(string)); 
            dataTable.Columns.Add("Origin", typeof(string));
            dataTable.Columns.Add("Age", typeof(string)); 
            dataTable.Columns.Add("Gender", typeof(string));
            dataTable.Columns.Add("GDM", typeof(string));

            foreach (var c in cattleList)
            {
                dataTable.Rows.Add(
                    c.Caravan ?? "-",
                    c.Name ?? "-", 
                    c.Weight.ToString(), // Pass as string
                    c.Origin ?? "-",
                    c.Age?.ToString() ?? "-",
                    c.Gender ?? "-",
                    c.GDM?.ToString() ?? "-"
                );
            }

            // 2. Setup Report Writer
            var reportWriter = new ReportWriter();
            reportWriter.ReportProcessingMode = ProcessingMode.Local;

            // Load the file
            string reportPath = Path.Combine(_webHostEnvironment.WebRootPath, "Reports", "FINALOJALA.rdl");
            using var fileStream = new FileStream(reportPath, FileMode.Open, FileAccess.Read);
            reportWriter.LoadReport(fileStream);

            // 3. Attach Data Source
            reportWriter.DataSources.Clear();
            reportWriter.DataSources.Add(new BoldReports.Web.ReportDataSource
            {
                Name = "CattleDataSet", // Matches RDL <DataSet Name="CattleDataSet">
                Value = dataTable
            });
            ConFuentesPdf(reportWriter);

            // 4. Generate PDF
            using var memoryStream = new MemoryStream();
            reportWriter.Save(memoryStream, WriterFormat.PDF);
            
            return memoryStream.ToArray();
        }

        // ── Fuentes de los PDF ────────────────────────────────────────────────

        // Los .rdl usan "DejaVu Sans". El writer de Bold Reports no encuentra
        // fuentes TrueType del sistema en Linux: sin esto cae a Times-Roman
        // (fuente base del PDF, codificación WinAnsi), que se ve con serifa y
        // deja en blanco el "—". Por eso los .ttf viajan con la app (Fonts/) y
        // se le pasan al writer, que los embebe. La clave es la familia del
        // .rdl; la negrita va como "<familia> Bold".
        private static readonly (string Clave, string Archivo)[] FuentesPdf =
        {
            ("DejaVu Sans", "DejaVuSans.ttf"),
            ("DejaVu Sans Bold", "DejaVuSans-Bold.ttf"),
        };

        private static readonly Lazy<List<(string Clave, byte[] Bytes)>> BytesFuentesPdf = new(() =>
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "Fonts");
            var fuentes = new List<(string, byte[])>();
            foreach (var (clave, archivo) in FuentesPdf)
            {
                var ruta = Path.Combine(dir, archivo);
                try { fuentes.Add((clave, File.ReadAllBytes(ruta))); }
                catch (Exception ex) { Console.WriteLine($"[Reporte] No se pudo leer la fuente {ruta}: {ex.Message}"); }
            }
            return fuentes;
        });

        private static void ConFuentesPdf(ReportWriter writer)
        {
            var fuentes = BytesFuentesPdf.Value;
            if (fuentes.Count == 0) return; // sin fuentes, el PDF sale igual con la del sistema
            writer.PDFOptions ??= new PDFOptions();
            writer.PDFOptions.Fonts = new Dictionary<string, Stream>();
            // Un stream nuevo por reporte: el writer lo consume.
            foreach (var (clave, bytes) in fuentes)
                writer.PDFOptions.Fonts[clave] = new MemoryStream(bytes, writable: false);
        }

        // ── Ficha de UN animal (botón "Descargar reporte PDF" del animal) ─────

        /// <summary>Lo que necesita la ficha PDF de un animal, además del animal.</summary>
        public sealed record FichaAnimalPdf(
            CattleDto Animal,
            string? Renspa,
            // Ruta de la foto de morro principal (relativa al API o absoluta).
            string? FotoUrl,
            // Último pesaje con peso: fecha UTC en texto, como la manda el backend.
            string? UltimoPesajeFecha,
            decimal? UltimoPesajePeso,
            // Link de la ficha pública (también va como QR).
            string? EnlacePublico);

        // La foto se baja del API para meterla en el PDF. Si tarda o pesa
        // demasiado, la ficha sale igual, sin foto.
        private const long MaxBytesFoto = 8 * 1024 * 1024;
        private static readonly TimeSpan TiempoFoto = TimeSpan.FromSeconds(10);

        public async Task<byte[]> GenerateAnimalSheetPdfAsync(FichaAnimalPdf ficha)
        {
            var a = ficha.Animal;

            var datos = new DataTable("FichaDataSet");
            datos.Columns.Add("Orden", typeof(int));
            datos.Columns.Add("Seccion", typeof(string));
            datos.Columns.Add("Etiqueta", typeof(string));
            datos.Columns.Add("Valor", typeof(string));
            int orden = 0;
            foreach (var (seccion, etiqueta, valor) in FilasFicha(ficha))
                datos.Rows.Add(orden++, seccion, etiqueta, valor);

            var foto = await BajarFotoAsync(ficha.FotoUrl);

            byte[]? qr = null;
            if (!string.IsNullOrWhiteSpace(ficha.EnlacePublico))
            {
                try { qr = QrService.ToPng(ficha.EnlacePublico, 8); }
                catch (Exception ex) { Console.WriteLine($"[Reporte] No se pudo generar el QR: {ex.Message}"); }
            }

            var subtitulo = string.Join(" · ", new[] { a.Name, a.EstablishmentName }
                .Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()));

            var caravana = string.IsNullOrWhiteSpace(a.Caravan) ? Vacio : a.Caravan.Trim();
            // Hora argentina (UTC-3 fijo, igual que FechaAr).
            var generado = "Generado el " + DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-3))
                .ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

            try
            {
                return RenderFicha(datos, Encabezado(caravana, subtitulo, foto, qr, ficha.EnlacePublico, generado));
            }
            catch (Exception ex) when (foto != null || qr != null)
            {
                // Si una imagen no se puede dibujar, la ficha sale igual, sin imágenes.
                Console.WriteLine($"[Reporte] Ficha con imágenes falló, va sin imágenes: {ex.Message}");
                return RenderFicha(datos, Encabezado(caravana, subtitulo, null, null, ficha.EnlacePublico, generado));
            }
        }

        private static DataTable Encabezado(string caravana, string subtitulo, Foto? foto, byte[]? qr,
                                            string? enlace, string generado)
        {
            var t = new DataTable("EncabezadoDataSet");
            t.Columns.Add("Caravana", typeof(string));
            t.Columns.Add("Subtitulo", typeof(string));
            t.Columns.Add("Foto", typeof(byte[]));
            t.Columns.Add("FotoMime", typeof(string));
            t.Columns.Add("Qr", typeof(byte[]));
            t.Columns.Add("Enlace", typeof(string));
            t.Columns.Add("Generado", typeof(string));
            t.Rows.Add(
                caravana,
                subtitulo,
                (object?)foto?.Bytes ?? DBNull.Value,
                foto?.Mime ?? "image/jpeg",
                (object?)qr ?? DBNull.Value,
                enlace ?? "",
                generado);
            return t;
        }

        private byte[] RenderFicha(DataTable datos, DataTable encabezado)
        {
            var reportWriter = new ReportWriter { ReportProcessingMode = ProcessingMode.Local };
            string reportPath = Path.Combine(_webHostEnvironment.WebRootPath, "Reports", "FichaAnimal.rdl");
            using var fileStream = new FileStream(reportPath, FileMode.Open, FileAccess.Read);
            reportWriter.LoadReport(fileStream);

            reportWriter.DataSources.Clear();
            reportWriter.DataSources.Add(new BoldReports.Web.ReportDataSource { Name = "FichaDataSet", Value = datos });
            reportWriter.DataSources.Add(new BoldReports.Web.ReportDataSource { Name = "EncabezadoDataSet", Value = encabezado });
            ConFuentesPdf(reportWriter);

            using var memoryStream = new MemoryStream();
            reportWriter.Save(memoryStream, WriterFormat.PDF);
            return memoryStream.ToArray();
        }

        private const string Vacio = DatosCampo.Vacio;

        /// Filas (sección, dato, valor) de la ficha. Los datos básicos van
        /// siempre (con "—" si faltan); los de la ficha extendida y los
        /// personalizados, solo si tienen valor.
        internal static IEnumerable<(string, string, string)> FilasFicha(FichaAnimalPdf ficha)
        {
            var a = ficha.Animal;
            static string T(string? s) => DatosCampo.Texto(s);

            const string id = "Identificación";
            yield return (id, "Caravana visual", T(a.Caravan));
            yield return (id, "Caravana electrónica", T(a.Eid));
            yield return (id, "Nombre", T(a.Name));
            yield return (id, "Establecimiento", T(a.EstablishmentName));
            yield return (id, "RENSPA", T(ficha.Renspa));

            const string an = "Datos del animal";
            yield return (an, "Sexo", DatosCampo.Sexo(a.Gender));
            yield return (an, "Categoría", T(a.Category));
            yield return (an, "Raza", T(a.Breed));
            yield return (an, "Dientes", DatosCampo.Denticion(a.Dentition));
            yield return (an, "Condición corporal", DatosCampo.CondicionCorporal(a.BodyCondition));
            if (DatosCampo.EsHembra(a.Gender))
                yield return (an, "Estado reproductivo", T(a.ReproductiveStatus));
            yield return (an, "Edad", a.Age is int edad ? $"{edad} meses" : Vacio);
            yield return (an, "Origen", T(a.Origin));

            const string peso = "Peso";
            yield return (peso, "Peso", a.Weight is decimal w && w > 0
                ? $"{w.ToString("0.#", CultureInfo.InvariantCulture)} kg" : Vacio);
            if (!string.IsNullOrWhiteSpace(ficha.UltimoPesajeFecha))
            {
                var fecha = FechaAr.Mostrar(ficha.UltimoPesajeFecha);
                yield return (peso, "Último pesaje", ficha.UltimoPesajePeso is decimal up
                    ? $"{fecha} ({up.ToString("0.#", CultureInfo.InvariantCulture)} kg)" : fecha);
            }
            yield return (peso, "GDM", a.GDM?.ToString("0.00", CultureInfo.InvariantCulture) ?? Vacio);

            const string ext = "Ficha extendida";
            if (a.BirthDate is DateTime nac)
                yield return (ext, "Nacimiento", nac.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
            if (!string.IsNullOrWhiteSpace(a.SanitaryHistory))
                yield return (ext, "Historia sanitaria", a.SanitaryHistory.Trim());
            if (a.FeedPasturePct is int campo)
                yield return (ext, "Alimentación en el campo", $"{campo} %");
            if (a.FeedFeedlotPct is int feedlot)
                yield return (ext, "Alimentación feedlot", $"{feedlot} %");
            if (a.FeedOrganicPct is int organica)
                yield return (ext, "Alimentación orgánica", $"{organica} %");
            if (a.WeightProgressPct is int progreso)
                yield return (ext, "Progreso de peso", $"{progreso} %");
            var certs = CertCatalog.Parse(a.Certifications).Select(c => c.Label).ToList();
            if (certs.Count > 0)
                yield return (ext, "Certificaciones", string.Join("\n", certs));

            if (a.CustomData != null)
            {
                foreach (var (clave, valor) in a.CustomData)
                {
                    if (!string.IsNullOrWhiteSpace(clave) && !string.IsNullOrWhiteSpace(valor))
                        yield return ("Otros datos", clave.Trim(), valor.Trim());
                }
            }
        }

        private sealed record Foto(byte[] Bytes, string Mime);

        /// Baja la foto para el PDF. Solo JPEG o PNG (lo que dibuja el reporte);
        /// cualquier falla devuelve null y la ficha sale sin foto.
        private async Task<Foto?> BajarFotoAsync(string? ruta)
        {
            var url = ApiUrl.Resolve(ruta);
            if (url is null) return null;
            try
            {
                using var cts = new CancellationTokenSource(TiempoFoto);
                using var resp = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                if (!resp.IsSuccessStatusCode) return null;
                if (resp.Content.Headers.ContentLength > MaxBytesFoto) return null;

                await using var origen = await resp.Content.ReadAsStreamAsync(cts.Token);
                using var ms = new MemoryStream();
                var buffer = new byte[81920];
                int leidos;
                while ((leidos = await origen.ReadAsync(buffer, cts.Token)) > 0)
                {
                    ms.Write(buffer, 0, leidos);
                    if (ms.Length > MaxBytesFoto) return null;
                }
                var bytes = ms.ToArray();

                // Por la firma del archivo, no por la extensión.
                if (bytes.Length > 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
                    return new Foto(bytes, "image/jpeg");
                if (bytes.Length > 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
                    return new Foto(bytes, "image/png");
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Reporte] No se pudo bajar la foto ({url}): {ex.Message}");
                return null;
            }
        }
    }
}
