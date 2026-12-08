using System.Diagnostics;
using Arkki.Samples.Finvoice;
using Arkki.Pdf;
using Arkki.Pdf.Fonts;

// Usage: Arkki.Samples.Invoice [--pdfa] [finvoice.xml] [logo.png] [output.pdf]
bool archival = args is ["--pdfa", ..];
if (archival) args = args[1..];
string root = FindRepositoryRoot();
string xmlPath = args.Length > 0 ? args[0] : Path.Combine(root, "samples", "data", "finvoice-sample.xml");
string logoPath = args.Length > 1 ? args[1] : Path.Combine(root, "samples", "data", "logo.png");
string outPath = args.Length > 2 ? args[2] : Path.Combine(root, "samples", "output", archival ? "invoice-pdfa.pdf" : "invoice.pdf");

// Fonts are parsed once and shared by every document rendered in the process.
var theme = new InvoiceTheme
{
    RegularFont = TrueTypeFont.Load(File.ReadAllBytes(Path.Combine(root, "samples", "fonts", "LiberationSans-Regular.ttf"))),
    BoldFont = TrueTypeFont.Load(File.ReadAllBytes(Path.Combine(root, "samples", "fonts", "LiberationSans-Bold.ttf"))),
    // The logo prints at most 62 × 18 mm. 300 dpi is sharp on paper, and a logo stored at a
    // higher resolution than that only makes every invoice bigger.
    Logo = File.Exists(logoPath) ? PdfImage.Load(File.ReadAllBytes(logoPath), PixelsAt300Dpi(62), PixelsAt300Dpi(18)) : null,
};

FinvoiceInvoice invoice = FinvoiceReader.Load(xmlPath);
PdfDocument document = FinvoiceRenderer.Render(invoice, theme);
document.PdfA3b = archival;
if (archival) document.Attach(Path.GetFileName(xmlPath), File.ReadAllBytes(xmlPath), "application/xml");
byte[] pdf = document.ToArray();
Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
File.WriteAllBytes(outPath, pdf);
Console.WriteLine($"Wrote {outPath} ({pdf.Length / 1024.0:F1} kB), {invoice.Rows.Count} rows.");
if (archival) return;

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

static int PixelsAt300Dpi(double mm) => (int)Math.Ceiling(mm / 25.4 * 300);

static string FindRepositoryRoot()
{
    string? dir = AppContext.BaseDirectory;
    while (dir is not null && !File.Exists(Path.Combine(dir, "Arkki.slnx"))) dir = Path.GetDirectoryName(dir);
    return dir ?? Directory.GetCurrentDirectory();
}
