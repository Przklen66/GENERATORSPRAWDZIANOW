using Generator_sprawdzianów.Models;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using System.IO;
using System.Linq;

namespace Generator_sprawdzianów.Services
{
    public class SingleElementDocument : IComponent
    {
        private readonly ProjectModel _project;
        private readonly GeneratedVariant _variant;
        private readonly object _element;

        public SingleElementDocument(ProjectModel project, GeneratedVariant variant, object element)
        {
            _project = project;
            _variant = variant;
            _element = element;
        }

        public void Compose(IContainer container)
        {
            container.Column(col =>
            {
                switch (_element)
                {
                    case TextBlockElement text:
                        RenderText(col, text);
                        break;

                    case TaskContentElement task:
                        RenderTask(col, task);
                        break;

                    case QuestionSectionBlockElement section:
                        RenderSection(col, section);
                        break;

                    case SubpointsTaskElement sub:
                        RenderSubpoints(col, sub);
                        break;

                    case ImageBlockElement img:
                        ComposeImage(container, img);
                        return;   // KLUCZOWE — NIE renderujemy już kolumny!

                    case SeparatorElement sep:
                        col.Item().PaddingVertical(8).BorderBottom(0.5f).BorderColor("#000000");
                        break;

                    case OpenTaskBlockElement open:
                        RenderOpenTask(col, open);
                        break;

                    case SpacerElement sp:
                        col.Item().Height((float)sp.Height);
                        break;

                    case PageBreakElement pb:
                        col.Item().PageBreak();
                        break;

                        // UWAGA: PDF-y są obsługiwane w wrapperze, więc tutaj ich NIE renderujemy
                }
            });
        }

        // ------------------------------
        // METODY
        // ------------------------------

        private void RenderText(ColumnDescriptor col, TextBlockElement text)
        {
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
        }

        private void ComposeImage(IContainer container, ImageBlockElement img)
        {
            if (string.IsNullOrWhiteSpace(img.ImagePath))
            {
                container.Text("[Brak ścieżki do obrazu]").Italic();
                return;
            }

            string fullPath = img.ImagePath;

            if (!Path.IsPathRooted(fullPath))
                fullPath = Path.Combine(_project.ProjectFolder, "images", img.ImagePath);

            if (!File.Exists(fullPath))
            {
                container.Text($"[Brak obrazu: {fullPath}]").Italic();
                return;
            }

            // KLUCZOWE: obraz w osobnym kontenerze, NIE w kolumnie z innymi elementami
            container
                .PaddingBottom(10)
                .MaxWidth(515)     // szerokość obszaru treści
                .MaxHeight(762)    // wysokość obszaru treści
                .Image(fullPath);  // QuestPDF sam dopasuje proporcje
        }



        private void RenderTask(ColumnDescriptor col, TaskContentElement task)
        {
            col.Item().Text(t =>
            {
                t.Span($"Zadanie {task.TaskNumber}. ").Bold();
                t.Span(task.Content);
            });

  
        }

        private void RenderSection(ColumnDescriptor col, QuestionSectionBlockElement section)
        {
            var questions = _variant.Questions
                .Where(q => q.SectionName == section.Section?.Name)
                .ToList();

            foreach (var q in questions)
                col.Item().Element(e => DrawGeneratedQuestion(e, q, section.AnswerLayout, true));

        }

        private void RenderSubpoints(ColumnDescriptor col, SubpointsTaskElement sub)
        {
            col.Item().Element(e => RenderSubpointsTask(sub, e));
        }

        private void RenderImage(ColumnDescriptor col, ImageBlockElement img)
        {
            if (string.IsNullOrWhiteSpace(img.ImagePath))
                return;

            string fullPath = img.ImagePath;

            if (!Path.IsPathRooted(fullPath))
                fullPath = Path.Combine(_project.ProjectFolder, "images", img.ImagePath);

            if (!File.Exists(fullPath))
            {
                col.Item().Text($"[Brak obrazu: {fullPath}]").Italic();
                return;
            }

            // KLUCZOWE: obraz musi być w osobnym kontenerze
            col.Item().Element(e =>
            {
                e.MaxWidth(515);
                e.MaxHeight(762);
                e.Image(fullPath);
            });

            col.Item().PaddingBottom(10);
        }


        private void RenderOpenTask(ColumnDescriptor col, OpenTaskBlockElement open)
        {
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
        }

        // ------------------------------
        // KOPIE TWOICH METOD POMOCNICZYCH
        // ------------------------------

        private void DrawGeneratedQuestion(IContainer c, GeneratedQuestion q, AnswerLayout layout, bool isLastInSection)
        {
            c.Column(col =>
            {
                col.Item().EnsureSpace(180);

                col.Item()
                   .PaddingLeft(15)
                   .Column(inner =>
                   {
                       // MATCHING
                       if (q.Type == QuestionType.Matching)
                       {
                           if (q.MatchingRowIndex == 0)
                               DrawMatching(inner, q);

                           inner.Item().PaddingBottom(2);
                           return;
                       }

                       // TRUE/FALSE
                       if (layout == AnswerLayout.TrueFalseTable)
                       {
                           DrawTrueFalseTable(inner, q);
                           inner.Item().PaddingBottom(10);
                           return;
                       }

                       // NUMER PYTANIA
                       string numberLabel =
                           _project.PdfSettings.NumberingMode == NumberingMode.Continuous
                               ? q.EvalBeeIndex + "."
                               : q.TaskLabel;

                       // INLINE WITH SEPARATOR — SAME ANSWERS WITH SEPARATOR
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
                           inner.Item().PaddingBottom(10);
                           return;
                       }

                       // INLINE (same answers, no separator)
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

                           inner.Item().PaddingBottom(10);
                           return;
                       }

                       // STANDARDOWE PYTANIE (treść + odpowiedzi)
                       inner.Item().Row(row =>
                       {
                           row.ConstantItem(40)
                              .Text(numberLabel)
                              .Bold();

                           row.RelativeItem()
                              .Text(q.Text);
                       });

                       inner.Item().PaddingBottom(4);

                       DrawAnswers(inner, q, layout);

                       inner.Item().PaddingBottom(10);
                   });
            });
        }






        private void DrawAnswers(ColumnDescriptor col, GeneratedQuestion q, AnswerLayout layout)
        {
            col.Item().PaddingLeft(25).Column(inner =>
            {
                switch (layout)
                {
                    case AnswerLayout.OnePerLine:
                        DrawAnswers_OnePerLine(inner, q);
                        break;

                    case AnswerLayout.TwoColumns:
                        DrawAnswers_TwoColumns(inner, q);
                        break;

                    case AnswerLayout.InlineWithQuestion:
                        DrawAnswers_Inline(inner, q);
                        break;

                    default:
                        break;
                }
            });
        }

        private void DrawAnswers_OnePerLine(ColumnDescriptor col, GeneratedQuestion q)
        {
            char letter = 'A';
            foreach (var a in q.Answers)
            {
                col.Item().Text($"{letter}) {a.Text}");
                letter++;
            }
        }

        private void DrawAnswers_TwoColumns(ColumnDescriptor col, GeneratedQuestion q)
        {
            var answers = q.Answers.ToList();

            col.Item().Row(row =>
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
        }

        private void DrawAnswers_Inline(ColumnDescriptor col, GeneratedQuestion q)
        {
            col.Item().Row(row =>
            {
                foreach (var (a, i) in q.Answers.Select((a, i) => (a, i)))
                {
                    row.RelativeItem()
                       .Text($"{(char)('A' + i)}) {a.Text}");
                }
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

        private void DrawMatching(ColumnDescriptor col, GeneratedQuestion q)
        {
            var rightItems = q.MatchingRight;
            var baseTask = q.TaskLabel.TrimEnd('.');

            col.Item().Row(row =>
            {
                if (!q.HideLeftColumn)
                {
                    row.RelativeItem().Column(left =>
                    {
                        var allLeft = _variant.Questions
                            .Where(x => x.Type == QuestionType.Matching &&
                                        x.SourceQuestion == q.SourceQuestion)
                            .OrderBy(x => x.MatchingRowIndex)
                            .Select(x => x.MatchingLeft.First())
                            .ToList();

                        for (int i = 0; i < allLeft.Count; i++)
                        {
                            left.Item().Text($"{baseTask}.{i + 1}. {allLeft[i]}");
                        }
                    });
                }

                row.RelativeItem().Column(right =>
                {
                    for (int i = 0; i < rightItems.Count; i++)
                    {
                        char letter = (char)('A' + i);
                        right.Item().Text($"{letter}) {rightItems[i]}");
                    }
                });
            });
        }

        private void DrawTrueFalseTable(ColumnDescriptor col, GeneratedQuestion q)
        {
            col.Item().Row(row =>
            {
                row.ConstantItem(40)
                   .Border(0.5f)
                   .BorderColor("#999999")
                   .PaddingVertical(4)
                   .PaddingHorizontal(4)
                   .AlignMiddle()
                   .Text(q.TaskLabel)
                   .Bold();

                row.RelativeItem()
                   .Border(0.5f)
                   .BorderColor("#999999")
                   .PaddingVertical(4)
                   .PaddingHorizontal(6)
                   .AlignMiddle()
                   .Text(q.Text);

                row.ConstantItem(20)
                   .Border(0.5f)
                   .BorderColor("#999999")
                   .AlignCenter()
                   .AlignMiddle()
                   .Text("P");

                row.ConstantItem(20)
                   .Border(0.5f)
                   .BorderColor("#999999")
                   .AlignCenter()
                   .AlignMiddle()
                   .Text("F");
            });
        }
    }
}
