using Generator_sprawdzianów.Models;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;

namespace Generator_sprawdzianów.Services
{
    // ------------------------------
    // FONT RESOLVER DLA PDFSHARP
    // ------------------------------
    public class CustomFontResolver : IFontResolver
    {
        public static readonly CustomFontResolver Instance = new();

        private readonly byte[] _interLight;

        public CustomFontResolver()
        {
            var fontPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Fonts",
                "Inter-ExtraLight.ttf");

            _interLight = File.ReadAllBytes(fontPath);
        }

        public byte[] GetFont(string faceName)
        {
            return faceName switch
            {
                "InterLight" => _interLight,
                _ => throw new ArgumentException($"Unknown font: {faceName}")
            };
        }

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            if (familyName.Equals("Inter", StringComparison.OrdinalIgnoreCase))
                return new FontResolverInfo("InterLight");

            return PlatformFontResolver.ResolveTypeface(familyName, isBold, isItalic);
        }
    }

    // ------------------------------
    // GŁÓWNY EKSPORTER PDF
    // ------------------------------
    public class PdfExporter
    {
        public static void Export(ProjectModel project, List<GeneratedVariant> variants, string outputPath)
        {
            // 1) Generujemy osobne PDF-y dla każdego wariantu
            var variantPdfs = new List<(GeneratedVariant variant, byte[] pdfBytes, int pageCount)>();

            foreach (var v in variants)
            {
                var singleDoc = new SingleVariantWrapperDocument(project, v);
                byte[] bytes = singleDoc.GeneratePdf();

                using var ms = new MemoryStream(bytes);
                var pdf = PdfReader.Open(ms, PdfDocumentOpenMode.Import);

                variantPdfs.Add((v, bytes, pdf.PageCount));
            }

            // 2) Tworzymy finalny PDF i łączymy strony + doklejamy PDF-y po każdym wariancie
            var finalPdf = new PdfDocument();

            // zapamiętujemy indeksy stron wariantów
            var variantPageRanges = new List<(GeneratedVariant variant, int start, int count)>();

            foreach (var entry in variantPdfs)
            {
                int startIndex = finalPdf.PageCount;

                // dodajemy strony wariantu
                using (var ms = new MemoryStream(entry.pdfBytes))
                {
                    var pdf = PdfReader.Open(ms, PdfDocumentOpenMode.Import);

                    for (int i = 0; i < pdf.PageCount; i++)
                        finalPdf.AddPage(pdf.Pages[i]);
                }

                // doklejamy PDF-y
                foreach (var element in project.PdfSettings.Elements)
                {
                    if (element is PdfExternalPageElement pdfElement)
                    {
                        using var external = PdfReader.Open(new MemoryStream(pdfElement.PdfBytes), PdfDocumentOpenMode.Import);

                        for (int i = 0; i < external.PageCount; i++)
                            finalPdf.AddPage(external.Pages[i]);
                    }
                }

                // zapisujemy zakres stron wariantu
                variantPageRanges.Add((entry.variant, startIndex, entry.pageCount));
            }


            //
            // ⭐ 2.2 — doklejamy PDF-y w wysokiej jakości
            // UWAGA: NIE zwiększamy pageIndex!
            //
            foreach (var range in variantPageRanges)
            {
                for (int i = 0; i < range.count; i++)
                {
                    var page = finalPdf.Pages[range.start + i];
                    var gfx = XGraphics.FromPdfPage(page);

                    var font = new XFont("Inter", project.PdfSettings.FontSize - 1);

                    double y = page.Height - 30;
                    string signature = project.PdfSettings.Header.Signature ?? "";


                    var brush = new XSolidBrush(XColor.FromArgb(50, 50, 50));

                    // LEWA STRONA — sygnatura
                    gfx.DrawString(
                        signature,
                        font,
                        brush,
                        new XRect(20, y, page.Width / 3, 20),
                        XStringFormats.TopLeft
                    );

                    // ŚRODEK — numer strony
                    gfx.DrawString(
                        $"Strona {i + 1} z {range.count}",
                        font,
                        brush,
                        new XRect(0, y, page.Width, 20),
                        XStringFormats.Center
                    );

                    // PRAWA STRONA — wariant
                    gfx.DrawString(
                        $"Wariant {range.variant.VariantName}",
                        font,
                        brush,
                        new XRect(0, y, page.Width - 20, 20),
                        XStringFormats.TopRight
                    );

                }
            }




            // 4) Zapis
            finalPdf.Save(outputPath);
        }
    }

    // ------------------------------
    // Wrapper dokumentu dla jednego wariantu
    // ------------------------------
    public class SingleVariantWrapperDocument : IDocument
    {
        private readonly ProjectModel _project;
        private readonly GeneratedVariant _variant;
        private readonly Guid _instanceId = Guid.NewGuid();

        public SingleVariantWrapperDocument(ProjectModel project, GeneratedVariant variant)
        {
            _project = project;
            _variant = variant;
        }

        public DocumentMetadata GetMetadata() => new();

        public void Compose(IDocumentContainer container)
        {
            // ⭐ STRONA 1 — cały wariant (nagłówek + treść)
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);

                page.DefaultTextStyle(x => x
                    .FontFamily("Inter")
                    .FontSize(_project.PdfSettings.FontSize));

                page.Content()
                    .Component(new SingleVariantDocument(_project, _variant, _instanceId));
            });

            
        }
    }

}
