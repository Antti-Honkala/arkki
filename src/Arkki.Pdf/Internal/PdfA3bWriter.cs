using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Arkki.Pdf.Internal;

internal static class PdfA3bWriter
{
    private static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace Rdf = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
    private static readonly XNamespace Pdf = "http://ns.adobe.com/pdf/1.3/";
    private static readonly XNamespace Xmp = "http://ns.adobe.com/xap/1.0/";
    private static readonly XNamespace Id = "http://www.aiim.org/pdfa/ns/id/";

    public static byte[] Metadata(PdfInfo info, DateTimeOffset created)
    {
        var description = new XElement(Rdf + "Description", new XAttribute(Rdf + "about", ""),
            new XAttribute(XNamespace.Xmlns + "pdfaid", Id),
            new XAttribute(XNamespace.Xmlns + "dc", Dc),
            new XAttribute(XNamespace.Xmlns + "xmp", Xmp),
            new XAttribute(XNamespace.Xmlns + "pdf", Pdf),
            new XElement(Id + "part", 3), new XElement(Id + "conformance", "B"),
            new XElement(Dc + "format", "application/pdf"),
            new XElement(Pdf + "Producer", PdfDocument.Producer),
            new XElement(Xmp + "CreateDate", XmlConvert.ToString(created)),
            new XElement(Xmp + "ModifyDate", XmlConvert.ToString(created)));
        if (!string.IsNullOrEmpty(info.Title)) description.Add(Localized(Dc + "title", info.Title));
        if (!string.IsNullOrEmpty(info.Subject)) description.Add(Localized(Dc + "description", info.Subject));
        if (!string.IsNullOrEmpty(info.Author))
            description.Add(new XElement(Dc + "creator", new XElement(Rdf + "Seq", new XElement(Rdf + "li", info.Author))));
        if (!string.IsNullOrEmpty(info.Keywords)) description.Add(new XElement(Pdf + "Keywords", info.Keywords));
        if (!string.IsNullOrEmpty(info.Creator)) description.Add(new XElement(Xmp + "CreatorTool", info.Creator));

        XNamespace adobe = "adobe:ns:meta/";
        var packet = new XElement(adobe + "xmpmeta", new XAttribute(XNamespace.Xmlns + "x", adobe),
            new XElement(Rdf + "RDF", new XAttribute(XNamespace.Xmlns + "rdf", Rdf), description));
        return Encoding.UTF8.GetBytes($"<?xpacket begin=\"\uFEFF\" id=\"W5M0MpCehiHzreSzNTczkc9d\"?>\n{packet}\n<?xpacket end=\"w\"?>");
    }

    public static void WriteCatalogEntries(PdfWriter writer, ByteBuf catalog, byte[] metadata)
    {
        int metadataId = writer.Reserve(), profileId = writer.Reserve();
        writer.WriteStream(metadataId, "/Type /Metadata /Subtype /XML", metadata, compress: false);
        using Stream profile = typeof(PdfA3bWriter).Assembly.GetManifestResourceStream("Arkki.Pdf.sRGB-v2-micro.icc")
            ?? throw new InvalidOperationException("The PDF/A sRGB output profile is missing.");
        using var data = new MemoryStream();
        profile.CopyTo(data);
        writer.WriteStream(profileId, "/N 3", data.GetBuffer().AsSpan(0, (int)data.Length), compress: true);
        catalog.Ascii(" /Metadata ").Int(metadataId).Ascii(" 0 R /OutputIntents [<< /Type /OutputIntent /S /GTS_PDFA1")
            .Ascii(" /OutputConditionIdentifier (sRGB) /Info (sRGB) /DestOutputProfile ").Int(profileId).Ascii(" 0 R >>]");
    }

    private static XElement Localized(XName name, string value) =>
        new(name, new XElement(Rdf + "Alt", new XElement(Rdf + "li", new XAttribute(XNamespace.Xml + "lang", "x-default"), value)));
}
