using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using PdfiumViewer;
using System.Drawing;
using System.IO;

public static class ExternalPdfExtensions
{
    public static void ExternalPdf(this IContainer container, byte[] pdfBytes, int pageNumber)
    {
        container.Element(e =>
        {
            var imageBytes = RenderPdfPageToPng(pdfBytes, pageNumber);
            e.Image(imageBytes);
        });
    }

    private static byte[] RenderPdfPageToPng(byte[] pdfBytes, int pageNumber)
    {
        using var stream = new MemoryStream(pdfBytes);
        using var document = PdfDocument.Load(stream);

        // Renderujemy stronę jako bitmapę
        using var bitmap = document.Render(pageNumber - 1, 300, 300, true);

        using var ms = new MemoryStream();
        bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        return ms.ToArray();
    }
}
