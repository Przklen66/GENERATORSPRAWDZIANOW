using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

public class FontTestDocument : IDocument
{
    private readonly string _family;

    public FontTestDocument(string family)
    {
        _family = family;
    }

    public DocumentMetadata GetMetadata() => new();

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Content().Text($"123: {_family}")
                .FontFamily(_family)
                .FontSize(48);
        });
    }
}
