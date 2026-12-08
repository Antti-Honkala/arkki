using Arkki.Tests;

if (args is ["--pdfa"] or ["--pdfa", _])
{
    PdfA3bTests.Run(validate: true, schemaPath: args.Length == 2 ? args[1] : null);
    Console.WriteLine($"{Assert.Passed} passed, {Assert.Failed} failed");
    return Assert.Failed == 0 ? 0 : 1;
}

// Library
Code128Tests.Run();
BarcodeTests.Run();
TrueTypeFontTests.Run();
LayoutTests.Run();
SpanAndBreakTests.Run();
RowStyleTests.Run();
RichTextTests.Run();
TextFlowTests.Run();
SigningTests.Run();
VisibleSignatureTests.Run();
LongTermTests.Run();
FuzzTests.Run();
ProductionTests.Run();
ValidationTests.Run();
ReadmeTests.Run();
PdfDocumentTests.Run();
PdfA3bTests.Run();
PdfReaderTests.Run();
MergeTests.Run();
TextExtractionTests.Run();
FileSizeTests.Run();
EditingTests.Run();
FormTests.Run();
FormChoiceTests.Run();
EncryptionTests.Run();

// The Finvoice sample
BankBarcodeTests.Run();
PaymentFormatTests.Run();
FinvoiceReaderTests.Run();
InvoiceTextsTests.Run();
InvoiceRenderTests.Run();

Console.WriteLine($"{Assert.Passed} passed, {Assert.Failed} failed, {External.Skipped} external checks skipped");
return Assert.Failed == 0 ? 0 : 1;
