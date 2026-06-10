using Generator_sprawdzianów.Models;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using SkiaSharp;
using System.IO;
using System.Linq;
using System.Windows.Documents;


namespace Generator_sprawdzianów.Services
{
    public class SingleVariantDocument : IComponent
    {
        private readonly ProjectModel _project;
        private readonly GeneratedVariant _variant;
        private readonly Guid _instanceId;

        public SingleVariantDocument(ProjectModel project, GeneratedVariant variant, Guid instanceId)
        {
            _project = project;
            _variant = variant;
            _instanceId = instanceId;
        }

        public void Compose(IContainer container)
        {
            container.Column(col =>
            {
                // NAGŁÓWEK
                col.Item().Element(e => ComposeHeader(e));
                col.Item().PaddingBottom(10);

                bool skipNextSection = false;

                foreach (var element in _project.PdfSettings.Elements)
                {

                    if (skipNextSection)
                    {
                        skipNextSection = false;
                        continue;
                    }

                    switch (element)
                    {
                        case TextBlockElement text:
                            col.Item().Text(t =>
                            {
                                var span = t.Span(text.Text);

                                if (text.Bold) span.Bold();
                                if (text.Italic) span.Italic();
                                if (text.Underline) span.Underline();

                                switch (text.Alignment)
                                {
                                    case TextAlignmentOption.Center:
                                        t.AlignCenter();
                                        break;
                                    case TextAlignmentOption.Right:
                                        t.AlignRight();
                                        break;
                                    default:
                                        t.AlignLeft();
                                        break;
                                }
                            });
                            break;

                        case TaskContentElement task:
                            {
                                // 1. Pobieramy następny element
                                var nextIndex = _project.PdfSettings.Elements.IndexOf(task) + 1;
                                var next = nextIndex < _project.PdfSettings.Elements.Count
                                    ? _project.PdfSettings.Elements[nextIndex]
                                    : null;

                                // 2. Jeśli następny element to sekcja pytań → łączymy w jeden blok
                                if (next is QuestionSectionBlockElement sectionBlock)
                                {
                                    var questions = _variant.Questions
                                        .Where(q => q.SectionName == sectionBlock.Section?.Name)
                                        .ToList();

                                    if (questions.Count > 0)
                                    {
                                        // ⭐ ZADANIE + PIERWSZE PYTANIE — nierozdzielne
                                        col.Item().ShowEntire().Element(e =>
                                        {
                                            e.Column(col2 =>
                                            {
                                                // Zadanie
                                                col2.Item()
                                                    .PaddingTop(10)
                                                    .PaddingBottom(6)
                                                    .Text(t =>
                                                    {
                                                        t.Span($"Zadanie {task.TaskNumber}. ").Bold();
                                                        t.Span(task.Content);
                                                    });

                                                // Pierwsze pytanie
                                                int firstPadding =
                                                    questions[0].Type == QuestionType.Matching
                                                        ? 2
                                                        : sectionBlock.AnswerLayout == AnswerLayout.TrueFalseTable
                                                            ? 0
                                                            : 10;


                                                col2.Item()
                                                    .PaddingBottom(firstPadding)
                                                    .Element(x =>
                                                        DrawGeneratedQuestion(
                                                            x,
                                                            questions[0],
                                                            sectionBlock.AnswerLayout,
                                                            questions.Count == 1
                                                        )
                                                    );

                                            });
                                        });

                                        // ⭐ Pozostałe pytania
                                        for (int i = 1; i < questions.Count; i++)
                                        {
                                            bool isLast = i == questions.Count - 1;

                                            int bottomPadding;

                                            if (questions[i].Type == QuestionType.Matching)
                                            {
                                                bottomPadding = isLast ? 4 : 2;   // ⭐ minimalny odstęp
                                            }
                                            else if (sectionBlock.AnswerLayout == AnswerLayout.TrueFalseTable)
                                            {
                                                bottomPadding = isLast ? 12 : 0;  // TF
                                            }
                                            else
                                            {
                                                bottomPadding = isLast ? 12 : 10; // standard
                                            }

                                            col.Item()
                                               .PaddingBottom(bottomPadding)
                                               .Element(e =>
                                                   DrawGeneratedQuestion(
                                                       e,
                                                       questions[i],
                                                       sectionBlock.AnswerLayout,
                                                       isLast
                                                   )
                                               );
                                        }


                                        skipNextSection = true;
                                        break;
                                    }
                                }

                                // 3. Jeśli nie ma sekcji pytań → zwykłe zadanie
                                col.Item()
                                    .PaddingTop(10)
                                    .PaddingBottom(8)
                                    .Text(t =>
                                    {
                                        t.Span($"Zadanie {task.TaskNumber}. ").Bold();
                                        t.Span(task.Content);
                                    });

                                break;
                            }



                        case QuestionSectionBlockElement sectionBlock:
                            {
                                if (skipNextSection)
                                {
                                    skipNextSection = false;
                                    break;
                                }

                                var questions = _variant.Questions
                                    .Where(q => q.SectionName == sectionBlock.Section?.Name)
                                    .Where(q => q.Type != QuestionType.Matching || q.MatchingRowIndex == 0)
                                    .ToList();

                                if (questions.Count == 0)
                                    break;

                                bool containsMatching = questions.Any(q => q.Type == QuestionType.Matching);
                                bool containsInlineWithSeparator = sectionBlock.AnswerLayout == AnswerLayout.InlineWithSeparator;
                                bool containsInline = sectionBlock.AnswerLayout == AnswerLayout.Inline;
                                bool containsTrueFalseTable = sectionBlock.AnswerLayout == AnswerLayout.TrueFalseTable;
                                bool shouldSkipHeader =
                                     containsMatching ||
                                     containsInlineWithSeparator ||
                                     containsInline ||
                                     containsTrueFalseTable;

                                // Zadanie + pierwsze pytanie
                                col.Item().ShowEntire().Element(e =>
                                {
                                    e.Column(col2 =>
                                    {
                                        col2.Item().Element(x =>
                                            DrawGeneratedQuestion(x, questions[0], sectionBlock.AnswerLayout, questions.Count == 1)
                                        );
                                    });
                                });



                                // Matching – tylko jedno pytanie
                                if (containsMatching)
                                {
                                    col.Item().PaddingBottom(12);
                                    break;
                                }

                                // Pozostałe pytania
                                for (int i = 1; i < questions.Count; i++)
                                {
                                    int spacing = sectionBlock.AnswerLayout switch
                                    {
                                        AnswerLayout.InlineWithSeparator => 2,
                                        AnswerLayout.Inline => 10,
                                        AnswerLayout.TrueFalseTable => 10,
                                        _ => 10
                                    };

                                    col.Item()
                                       .PaddingBottom(spacing)
                                       .Element(e =>
                                           DrawGeneratedQuestion(e, questions[i], sectionBlock.AnswerLayout, i == questions.Count - 1));
                                }

                                col.Item().PaddingBottom(12);
                                break;
                            }






                        case SubpointsTaskElement sub:
                            col.Item().Element(e => RenderSubpointsTask(sub, e));
                            break;

                        case ImageBlockElement img:
                            {
                                if (!string.IsNullOrWhiteSpace(img.ImagePath))
                                {
                                    string fullPath = img.ImagePath;

                                    if (!Path.IsPathRooted(fullPath))
                                        fullPath = Path.Combine(_project.ProjectFolder, "images", img.ImagePath);

                                    if (File.Exists(fullPath))
                                    {
                                        using var bitmap = SKBitmap.Decode(fullPath);
                                        float aspect = bitmap.Width / (float)bitmap.Height;

                                        col.Item().EnsureSpace();   // ⭐ KLUCZ

                                        using var original = SKBitmap.Decode(fullPath);

                                        // docelowa szerokość
                                        int targetWidth = 515;

                                        // obliczamy proporcjonalną wysokość
                                        int targetHeight = (int)(original.Height * (targetWidth / (float)original.Width));

                                        // tworzymy nową bitmapę o docelowych wymiarach
                                        using var resized = original.Resize(new SKImageInfo(targetWidth, targetHeight), SKFilterQuality.High);

                                        // zapisujemy do streamu
                                        using var image = SKImage.FromBitmap(resized);
                                        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                                        using var stream = new MemoryStream();
                                        data.SaveTo(stream);
                                        stream.Position = 0;

                                        // teraz wstawiamy obrazek
                                        col.Item()
                                           .PaddingBottom(10)
                                           .Image(stream)
                                           .FitWidth();




                                    }
                                    else
                                    {
                                        col.Item().Text($"[Brak obrazu: {fullPath}]").Italic();
                                    }
                                }
                                break;
                            }








                        case SeparatorElement sep:
                            col.Item().PaddingVertical(8).BorderBottom(0.5f).BorderColor("#000000");
                            break;

                        case OpenTaskBlockElement open:
                            col.Item().Text("Zadanie otwarte:").Bold();

                            for (int i = 0; i < open.Lines; i++)
                            {
                                col.Item().Element(e =>
                                {
                                    e.LineHorizontal(1);
                                    e.PaddingBottom(5);
                                });
                            }

                            col.Item().PaddingBottom(10);
                            break;

                        case OpenTaskMarkerElement marker:
                            break;

                        case SpacerElement sp:
                            col.Item().Height((float)sp.Height);
                            break;

                        case PageBreakElement pb:
                            col.Item().PageBreak();
                            break;

                            // ⭐ UWAGA: PDF-y są renderowane w wrapperze, więc tutaj ich NIE obsługujemy
                    }
                }
            });
        }

        // ------------------------------
        //  METODY POMOCNICZE (bez zmian)
        // ------------------------------

        private void ComposeHeader(IContainer container)
        {
            var h = _project.PdfSettings.Header;

            container
                .Border(1)
                .BorderColor("#777777")
                .Padding(12)
                .Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.ConstantItem(70).Column(left =>
                        {
                            left.Item().Text(_variant.VariantName)
                                .FontSize(60)
                                .Bold()
                                .LineHeight(0.9f);

                            left.Item().Text("wariant")
                                .FontSize(12)
                                .Italic()
                                .FontColor("#555555");
                        });

                        row.RelativeItem().Column(right =>
                        {
                            right.Item().AlignRight().Text(h.Signature)
                                .FontSize(14)
                                .Bold();

                            right.Item().PaddingTop(6).Text(t =>
                            {
                                t.Span("Przedmiot: ").Bold();
                                t.Span(h.Subject);
                            });

                            right.Item().PaddingTop(2).Text(t =>
                            {
                                t.Span("Zakres: ").Bold();
                                t.Span(h.Scope);
                            });
                        });
                    });

                    col.Item().PaddingVertical(6).LineHorizontal(0.5f);

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text(t =>
                        {
                            t.Span("Liczba punktów: ").Bold();
                            t.Span(h.Points);
                        });

                        row.RelativeItem().Text(t =>
                        {
                            t.Span("Czas pracy: ").Bold();
                            t.Span(h.Time);
                        });
                    });

                    col.Item()
                        .PaddingTop(4)
                        .AlignCenter()
                        .Text(t =>
                        {
                            t.Span("").Bold();
                            t.Span(h.Notes).Bold();
                        });
                });
        }

        // ------------------------------
        // KOPIE TWOICH METOD POMOCNICZYCH
        // ------------------------------

        private void DrawGeneratedQuestion(IContainer c, GeneratedQuestion q, AnswerLayout layout, bool isLastInSection)
        {
            if (q.Type == QuestionType.Matching && q.MatchingRowIndex != 0)
                return;

            // ⭐ Całe pytanie + odpowiedzi muszą być nierozdzielne
            c.ShowEntire().Column(col =>
            {
                col.Item()
                   .PaddingLeft(15)
                   .Column(inner =>
                   {
                       // MATCHING — nierozdzielne w całości
                       if (q.Type == QuestionType.Matching)
                       {
                           inner.Item().Element(x => DrawMatching(x, q));
                           return;
                       }

                       // TRUE/FALSE — nierozdzielne
                       if (layout == AnswerLayout.TrueFalseTable)
                       {
                           inner.Item().Element(x => DrawTrueFalseTable(x, q));
                           return;
                       }

                       string numberLabel =
                           _project.PdfSettings.NumberingMode == NumberingMode.Continuous
                               ? q.EvalBeeIndex + "."
                               : q.TaskLabel;

                       // INLINE WITH SEPARATOR
                       if (layout == AnswerLayout.InlineWithSeparator)
                       {
                           inner.Item().PaddingTop(2).Row(row =>
                           {
                               row.ConstantItem(40)
                                  .Text(numberLabel)
                                  .Bold();

                               foreach (var (a, i) in q.Answers.Select((a, i) => (a, i)))
                               {
                                   row.RelativeItem()
                                      .Text($"{(char)('A' + i)}) {a.Text}");
                               }
                           });

                           inner.Item().PaddingBottom(2).LineHorizontal(0.5f);
                           return;
                       }

                       // INLINE
                       if (layout == AnswerLayout.Inline)
                       {
                           inner.Item().PaddingTop(2).Row(row =>
                           {
                               row.ConstantItem(40)
                                  .Text(numberLabel)
                                  .Bold();

                               foreach (var (a, i) in q.Answers.Select((a, i) => (a, i)))
                               {
                                   row.RelativeItem()
                                      .Text($"{(char)('A' + i)}) {a.Text}");
                               }
                           });

                           return;
                       }

                       // STANDARD
                       inner.Item().Row(row =>
                       {
                           row.ConstantItem(40)
                              .Text(numberLabel)
                              .Bold();

                           row.RelativeItem()
                              .Text(q.Text);
                       });

                       inner.Item().PaddingBottom(4);

                       // ⭐ Odpowiedzi również nierozdzielne
                       inner.Item().ShowEntire().Element(x => DrawAnswers(x, q, layout));
                   });
            });
        }

        private void DrawAnswers(IContainer c, GeneratedQuestion q, AnswerLayout layout)
        {
            c.PaddingLeft(25).Element(block =>
            {
                block.Column(col =>
                {
                    switch (layout)
                    {
                        case AnswerLayout.OnePerLine:
                            DrawAnswers_OnePerLine(col, q);
                            break;

                        case AnswerLayout.TwoColumns:
                            DrawAnswers_TwoColumns(col, q);
                            break;

                        case AnswerLayout.InlineWithQuestion:
                            DrawAnswers_Inline(col, q);
                            break;
                    }
                });
            });
        }



        private void DrawAnswers_OnePerLine(ColumnDescriptor col, GeneratedQuestion q)
        {
            char letter = 'A';

            col.Item().Element(block =>
            {
                block.Column(inner =>
                {
                    foreach (var a in q.Answers)
                    {
                        inner.Item().Text($"{letter}) {a.Text}");
                        letter++;
                    }
                });
            });
        }


        private void DrawAnswers_TwoColumns(ColumnDescriptor col, GeneratedQuestion q)
        {
            var answers = q.Answers.ToList();

            col.Item().Element(block =>
            {
                block.Row(row =>
                {
                    row.RelativeItem().Column(left =>
                    {
                        for (int i = 0; i < answers.Count; i += 2)
                            left.Item().Text($"{(char)('A' + i)}) {answers[i].Text}");
                    });

                    row.RelativeItem().Column(right =>
                    {
                        for (int i = 1; i < answers.Count; i += 2)
                            right.Item().Text($"{(char)('A' + i)}) {answers[i].Text}");
                    });
                });
            });
        }


        private void DrawAnswers_Inline(ColumnDescriptor col, GeneratedQuestion q)
        {
            col.Item().Element(block =>
            {
                block.Row(row =>
                {
                    foreach (var (a, i) in q.Answers.Select((a, i) => (a, i)))
                    {
                        row.RelativeItem()
                           .Text($"{(char)('A' + i)}) {a.Text}");
                    }
                });
            });
        }


        private void RenderSubpointsTask(SubpointsTaskElement el, IContainer container)
        {
            container.Column(col =>
            {
                var list = el.Subpoints.ToList();

                if (el.SubpointsToUse < list.Count)
                {
                    list = list.OrderBy(_ => Guid.NewGuid()).Take(el.SubpointsToUse).ToList();
                }

                if (el.ShuffleSubpoints)
                {
                    list = list.OrderBy(_ => Guid.NewGuid()).ToList();
                }

                foreach (var s in list)
                {
                    col.Item()
                       .PaddingLeft(14)
                       .PaddingBottom(4)
                       .Row(row =>
                       {
                           row.Spacing(6);

                           row.ConstantItem(10)
                               .AlignTop()
                               .Text("•")
                               .FontSize(_project.PdfSettings.FontSize);

                           row.RelativeItem()
                               .AlignTop()
                               .Text(t =>
                               {
                                   t.Span(s.Text)
                                    .FontSize(_project.PdfSettings.FontSize);
                               });
                       });
                }
            });
        }

        private void DrawTrueFalseTable(IContainer c, GeneratedQuestion q)
        {
            c.Row(row =>
            {
                // kolumna 1: numer
                row.ConstantItem(40)
                   .Border(0.5f)
                   .BorderColor("#999999")
                   .PaddingVertical(4)
                   .PaddingHorizontal(4)
                   .AlignMiddle()
                   .Text(q.TaskLabel)
                   .Bold();

                // kolumna 2: treść
                row.RelativeItem()
                   .Border(0.5f)
                   .BorderColor("#999999")
                   .PaddingVertical(4)
                   .PaddingHorizontal(6)
                   .AlignMiddle()
                   .Text(q.Text);

                // kolumna 3: P
                row.ConstantItem(20)
                   .Border(0.5f)
                   .BorderColor("#999999")
                   .AlignCenter()
                   .AlignMiddle()
                   .Text("P");

                // kolumna 4: F
                row.ConstantItem(20)
                   .Border(0.5f)
                   .BorderColor("#999999")
                   .AlignCenter()
                   .AlignMiddle()
                   .Text("F");
            });
        }



        private void DrawMatching(IContainer c, GeneratedQuestion q)
        {
            var rightItems = q.MatchingRight;
            var baseTask = q.TaskLabel.TrimEnd('.');

            c.Row(row =>
            {
                if (!q.HideLeftColumn)
                {
                    row.RelativeItem().Element(left =>
                    {
                        left.Column(col =>
                        {
                            var allLeft = _variant.Questions
                                .Where(x => x.Type == QuestionType.Matching &&
                                            x.SourceQuestion == q.SourceQuestion)
                                .OrderBy(x => x.MatchingRowIndex)
                                .Select(x => x.MatchingLeft.First())
                                .ToList();

                            for (int i = 0; i < allLeft.Count; i++)
                            {
                                col.Item().Text($"{baseTask}.{i + 1}. {allLeft[i]}");
                            }
                        });
                    });
                }

                row.RelativeItem().Element(right =>
                {
                    right.Column(col =>
                    {
                        for (int i = 0; i < rightItems.Count; i++)
                        {
                            char letter = (char)('A' + i);
                            col.Item().Text($"{letter}) {rightItems[i]}");
                        }
                    });
                });
            });
        }

    }
}
