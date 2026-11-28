using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TracePass.Infrastructure.Services;

namespace TracePass.UnitTests.Operations;

public class PdfReportServiceTests
{
    [Fact]
    public void QuestPdf_GeneratesValidPdfHeaderBytes()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var qr = new QrCodeImageGenerator().GeneratePng("http://localhost:5173/p/TP-BF4K9X");

        var pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.Content().Row(row =>
                {
                    row.RelativeItem().Text("TracePass Test Passport");
                    row.ConstantItem(64).Image(qr);
                });
            });
        }).GeneratePdf();

        Assert.True(pdfBytes.Length > 500);
        // %PDF-
        Assert.Equal(0x25, pdfBytes[0]);
        Assert.Equal(0x50, pdfBytes[1]);
        Assert.Equal(0x44, pdfBytes[2]);
        Assert.Equal(0x46, pdfBytes[3]);
    }
}
