using System.Diagnostics;
using System.Xml;
using System.Xml.Schema;
using Arkki.Samples.Finvoice;
using Arkki.Pdf;
using Arkki.Pdf.Fonts;

bool archival = false;
string? schemaPath = null;
while (args is [var option, ..] && option.StartsWith("--", StringComparison.Ordinal))
{
    if (option == "--pdfa" && !archival)
    {
        archival = true;
        args = args[1..];
    }
    else if (option == "--schema" && schemaPath is null && args is [_, var path, ..] && !path.StartsWith("--", StringComparison.Ordinal))
    {
        schemaPath = path;
        args = args[2..];
    }
    else
    {
        Console.Error.WriteLine("Usage: Arkki.Samples.Invoice [--pdfa] [--schema Finvoice3.0.xsd] [finvoice.xml] [logo.png] [output.pdf]");
        return 2;
    }
}
string root = FindRepositoryRoot();
string xmlPath = args.Length > 0 ? args[0] : Path.Combine(root, "samples", "data", "finvoice-sample.xml");
string logoPath = args.Length > 1 ? args[1] : Path.Combine(root, "samples", "data", "logo.png");
string outPath = args.Length > 2 ? args[2] : Path.Combine(root, "samples", "output", archival ? "invoice-pdfa.pdf" : "invoice.pdf");

byte[] xml = File.ReadAllBytes(xmlPath);
using var input = new MemoryStream(xml, writable: false);
if (schemaPath is not null)
{
    try
    {
        FinvoiceReader.ValidateSchema(input, schemaPath);
    }
    catch (Exception e) when (e is XmlSchemaException or XmlException or IOException or InvalidDataException)
    {
        Console.Error.WriteLine($"Finvoice 3.0 validation failed: {e.Message}");
        return 1;
    }
    input.Position = 0;
    Console.WriteLine("Finvoice XML passed Finvoice 3.0 schema validation.");
}
FinvoiceInvoice invoice = FinvoiceReader.Load(input);

// Fonts are parsed once and shared by every document rendered in the process.
var theme = new InvoiceTheme
{
    RegularFont = TrueTypeFont.Load(File.ReadAllBytes(Path.Combine(root, "samples", "fonts", "LiberationSans-Regular.ttf"))),
    BoldFont = TrueTypeFont.Load(File.ReadAllBytes(Path.Combine(root, "samples", "fonts", "LiberationSans-Bold.ttf"))),
    // The logo prints at most 62 × 18 mm. 300 dpi is sharp on paper, and a logo stored at a
    // higher resolution than that only makes every invoice bigger.
    Logo = File.Exists(logoPath) ? PdfImage.Load(File.ReadAllBytes(logoPath), PixelsAt300Dpi(62), PixelsAt300Dpi(18)) : null,
};

PdfDocument document = FinvoiceRenderer.Render(invoice, theme);
document.PdfA3b = archival;
if (archival) document.Attach(Path.GetFileName(xmlPath), xml, "application/xml");
byte[] pdf = document.ToArray();
Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
File.WriteAllBytes(outPath, pdf);
Console.WriteLine($"Wrote {outPath} ({pdf.Length / 1024.0:F1} kB), {invoice.Rows.Count} rows.");
if (archival) return 0;

// Rough throughput figures: render the same invoice repeatedly after a warm-up.
foreach (var level in new[] { System.IO.Compression.CompressionLevel.Optimal, System.IO.Compression.CompressionLevel.Fastest })
{
    var t = new InvoiceTheme { RegularFont = theme.RegularFont, BoldFont = theme.BoldFont, Logo = theme.Logo, Compression = level };
    for (int i = 0; i < 30; i++) FinvoiceRenderer.RenderToArray(invoice, t);
    const int runs = 300;
    var sw = Stopwatch.StartNew();
    int bytes = 0;
    for (int i = 0; i < runs; i++) bytes = FinvoiceRenderer.RenderToArray(invoice, t).Length;
    sw.Stop();
    Console.WriteLine($"{level,-8} {sw.Elapsed.TotalMilliseconds / runs:F2} ms per invoice, {bytes / 1024.0:F1} kB (single thread, {runs} runs)");
}
return 0;

static int PixelsAt300Dpi(double mm) => (int)Math.Ceiling(mm / 25.4 * 300);

static string FindRepositoryRoot()
{
    string? dir = AppContext.BaseDirectory;
    while (dir is not null && !File.Exists(Path.Combine(dir, "Arkki.slnx"))) dir = Path.GetDirectoryName(dir);
    return dir ?? Directory.GetCurrentDirectory();
}
