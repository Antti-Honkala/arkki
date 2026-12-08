using System.Xml.Schema;
using Arkki.Pdf;
using Arkki.Pdf.Reading;
using Arkki.Samples.Finvoice;
using static Arkki.Tests.Assert;

namespace Arkki.Tests;

internal static class PdfA3bTests
{
    public static void Run(bool validate = false, string? schemaPath = null)
    {
        var theme = new InvoiceTheme
        {
            RegularFont = TestData.Regular, BoldFont = TestData.Bold,
            Logo = PdfImage.Load(File.ReadAllBytes(TestData.LogoPath)),
            CreationDate = new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.FromHours(2)),
        };
        PdfDocument invoice = FinvoiceRenderer.Render(TestData.LoadInvoice(), theme);
        invoice.PdfA3b = true;
        byte[] xml = File.ReadAllBytes(TestData.FinvoicePath);
        invoice.Attach("finvoice.xml", xml, "application/xml");
        byte[] pdf = invoice.ToArray();
        var reader = PdfReader.Open(pdf);
        Check("PDF/A invoice stays readable", reader.PageCount == invoice.Pages.Count && reader.Info.Title == invoice.Info.Title);
        Check("PDF/A invoice is deterministic with a fixed date", pdf.AsSpan().SequenceEqual(invoice.ToArray()));
        PdfDict? spec = reader.Resolve((reader.Resolve(reader.Catalog?.Get("AF")) as PdfArray)?.Items.SingleOrDefault()) as PdfDict;
        Equal("PDF/A associates the XML as data", "Data", (reader.Resolve(spec?.Get("AFRelationship")) as PdfName)?.Encoded);
        var ef = reader.Resolve(spec?.Get("EF")) as PdfDict;
        byte[]? attachment = reader.Resolve(ef?.Get("F")) is PdfStream embedded ? StreamDecoder.Decode(embedded, reader.Resolve) : null;
        Check("PDF/A preserves the exact invoice XML", attachment is not null && attachment.AsSpan().SequenceEqual(xml));
        if (schemaPath is not null && attachment is not null)
        {
            using var source = new MemoryStream(attachment, writable: false);
            FinvoiceReader.ValidateSchema(source, schemaPath);
            using var invalid = new MemoryStream("<Finvoice Version=\"3.0\"><NotAnInvoiceElement /></Finvoice>"u8.ToArray());
            Throws<XmlSchemaValidationException>("Finvoice XSD rejects an invalid message", () => FinvoiceReader.ValidateSchema(invalid, schemaPath));
        }
        if (validate) Validate("Finvoice with XML attachment", pdf);

        var report = new PdfDocument { PdfA3b = true };
        report.Info.Title = "A & B <C>";
        var canvas = report.AddPage().Canvas;
        canvas.SetOpacity(0.5);
        canvas.SetStrokeColor(Color.FromHex("#123456"));
        canvas.Line(20, 30, 120, 130);
        if (validate) Validate("Report with transparent artwork", report.ToArray());

        report.Encryption = new PdfEncryption("test");
        using var output = new MemoryStream();
        Throws<InvalidOperationException>("PDF/A refuses encryption", () => report.Save(output));
        Equal("PDF/A refuses encryption before writing", 0L, output.Length);
        report.Encryption = null;
        report.Attach("unsupported.txt", [1], "text/plain");
        Throws<InvalidOperationException>("PDF/A refuses non-XML attachments", () => report.ToArray());
        var imported = PdfDocument.Open(TestData.Pdf("arkki-2pages"));
        imported.PdfA3b = true;
        Throws<InvalidOperationException>("PDF/A refuses PDF imports", () => imported.ToArray());
        var annotated = new PdfDocument { PdfA3b = true };
        annotated.AddPage().AddTextField("unsupported", 10, 10, 100, 20);
        Throws<InvalidOperationException>("PDF/A refuses form fields", () => annotated.ToArray());
        var missingGlyph = new PdfDocument { PdfA3b = true };
        missingGlyph.AddPage().Canvas.Text(missingGlyph.AddFont(TestData.Regular), 12, 20, 30, "\U0010FFFF");
        Throws<InvalidOperationException>("PDF/A refuses missing glyphs", () => missingGlyph.ToArray());
    }

    private static void Validate(string name, byte[] pdf)
    {
        var result = External.Run("verapdf", pdf, "--flavour", "3b", "--format", "xml", "{file}");
        Check($"{name}: veraPDF reports PDF/A-3b compliance",
            result is { Exit: 0 } success && success.Output.Contains("isCompliant=\"true\"", StringComparison.Ordinal),
            result?.Output ?? "Install veraPDF and put it on PATH.");
    }
}
