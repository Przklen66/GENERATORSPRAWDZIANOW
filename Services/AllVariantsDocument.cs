using Generator_sprawdzianów.Models;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using System.Collections.Generic;

namespace Generator_sprawdzianów.Services
{
    public class AllVariantsDocument : IDocument
    {
        private readonly ProjectModel _project;
        private readonly List<GeneratedVariant> _variants;

        public AllVariantsDocument(ProjectModel project, List<GeneratedVariant> variants)
        {
            _project = project;
            _variants = variants;
        }

        public DocumentMetadata GetMetadata() => new();

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Margin(40);

                page.DefaultTextStyle(x => x
                    .FontFamily("Inter")
                    .FontSize(_project.PdfSettings.FontSize));


                page.Content().Column(col =>
                {
                    foreach (var variant in _variants)
                    {
                        col.Item().Component(
                            new SingleVariantDocument(_project, variant, Guid.NewGuid())
);

                        col.Item().PageBreak();
                    }
                });
            });
        }
    }
}
