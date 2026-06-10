using Generator_sprawdzianów.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Generator_sprawdzianów.Models;


namespace Generator_sprawdzianów.Services
{
    public class VariantGenerator
    {
        private readonly Random _random = new Random();

        private class MatchingLeftLocal
        {
            public string Text { get; set; } = string.Empty;
            public int CorrectRightIndex { get; set; }
        }

        // ------------------------------------------------------------
        // 1. GENEROWANIE WSZYSTKICH WARIANTÓW
        // ------------------------------------------------------------
        public List<GeneratedVariant> GenerateAllVariants(ProjectModel project)
        {
            var result = new List<GeneratedVariant>();

            foreach (var variantName in project.PdfSettings.Variants)
                result.Add(GenerateSingleVariant(project, variantName));

            return result;
        }

        // ------------------------------------------------------------
        // 2. GENEROWANIE JEDNEGO WARIANTU
        // ------------------------------------------------------------
        private GeneratedVariant GenerateSingleVariant(ProjectModel project, string variantName)
        {
            var variant = new GeneratedVariant { VariantName = variantName };
            int evalIndex = 1;
            int taskNumber = 1;

            foreach (var element in project.PdfSettings.Elements)
            {
                if (element is QuestionSectionBlockElement block && block.Section != null)
                {
                    var section = block.Section;
                    var selected = SelectQuestions(section, block);

                    int localIndex = 1;

                    foreach (var q in selected)
                    {
                        // MATCHING
                        if (q.Type == QuestionType.Matching)
                        {
                            var leftItems = q.MatchingLeft
                                .Select(x => new MatchingLeftLocal
                                {
                                    Text = x.Text,
                                    CorrectRightIndex = x.CorrectRightIndex ?? 0
                                })
                                .ToList();

                            var rightItems = q.MatchingRight
                                .Select(x => x.Text)
                                .ToList();

                            // shuffle right
                            if (block.ShuffleRightColumn && rightItems.Count > 1)
                            {
                                var originalRight = rightItems.ToList();
                                var shuffledRight = originalRight.OrderBy(_ => _random.Next()).ToList();

                                foreach (var left in leftItems)
                                {
                                    var originalTarget = originalRight[left.CorrectRightIndex];
                                    left.CorrectRightIndex = shuffledRight.IndexOf(originalTarget);
                                }

                                rightItems = shuffledRight;
                            }

                            // shuffle left
                            if (block.ShuffleLeftColumn && leftItems.Count > 1)
                                leftItems = leftItems.OrderBy(_ => _random.Next()).ToList();

                            // generate rows
                            for (int row = 0; row < leftItems.Count; row++)
                            {
                                variant.Questions.Add(new GeneratedQuestion
                                {
                                    EvalBeeIndex = evalIndex++,
                                    SectionName = section.Name,
                                    TaskLabel = $"{taskNumber}.",
                                    Text = q.Text,
                                    MatchingLeft = new List<string> { leftItems[row].Text },
                                    MatchingRight = rightItems.ToList(),
                                    HideLeftColumn = block.HideLeftColumn,
                                    Type = QuestionType.Matching,
                                    SourceQuestion = q,
                                    MatchingRowIndex = row,
                                    MatchingCorrectRightIndex = leftItems[row].CorrectRightIndex
                                });
                            }

                            localIndex++;
                            continue;
                        }

                        // ABC / TF / etc.
                        var answers = SelectAnswers(q, block);

                        variant.Questions.Add(new GeneratedQuestion
                        {
                            EvalBeeIndex = evalIndex++,
                            SectionName = section.Name,
                            TaskLabel = $"{taskNumber}.{localIndex}.",
                            Text = q.Text,
                            Answers = new ObservableCollection<GeneratedAnswer>(answers),
                            Type = q.Type,
                            SourceQuestion = q
                        });

                        localIndex++;
                    }

                    taskNumber++;
                }

                else if (element is OpenTaskMarkerElement)
                {
                    variant.Questions.Add(new GeneratedQuestion
                    {
                        EvalBeeIndex = evalIndex++,
                        SectionName = "",
                        TaskLabel = $"{taskNumber}.",
                        Text = "",
                        Type = QuestionType.Open,
                        SourceQuestion = null
                    });

                    taskNumber++;
                }
            }

            return variant;
        }

        // ------------------------------------------------------------
        // 3. WYBÓR PYTAŃ
        // ------------------------------------------------------------
        private List<TestQuestionModel> SelectQuestions(QuestionSection section, QuestionSectionBlockElement block)
        {
            var all = section.Questions.ToList();
            if (!all.Any())
                return new List<TestQuestionModel>();

            int count = block.QuestionCount > 0
                ? Math.Min(block.QuestionCount, all.Count)
                : all.Count;

            var selected = all
                .OrderBy(_ => _random.Next())
                .Take(count)
                .ToList();

            if (!block.AllowReorder)
                selected = selected.OrderBy(q => q.Number).ToList();

            return selected;
        }

        // ------------------------------------------------------------
        // 4. WYBÓR ODPOWIEDZI
        // ------------------------------------------------------------
        private List<GeneratedAnswer> SelectAnswers(TestQuestionModel q, QuestionSectionBlockElement block)
        {
            if (q.Type == QuestionType.TrueFalse)
            {
                bool? tf = q.TrueFalseAnswer;

                return new List<GeneratedAnswer>
        {
            new GeneratedAnswer { Text = "Prawda", IsCorrect = tf == true },
            new GeneratedAnswer { Text = "Fałsz",  IsCorrect = tf == false }
        };
            }

            var all = q.Answers.ToList();
            if (!all.Any())
                return new List<GeneratedAnswer>();

            int limit = block.AnswersLimit > 0
                ? Math.Min(block.AnswersLimit, all.Count)
                : all.Count;

            // zapamiętujemy oryginalne indeksy
            var indexed = all
                .Select((a, i) => new { Answer = a, Index = i })
                .ToList();

            var correctList = indexed.Where(x => x.Answer.IsCorrect).ToList();
            var incorrectList = indexed.Where(x => !x.Answer.IsCorrect).ToList();

            // 1. zawsze bierzemy wszystkie poprawne
            var selected = new List<(AnswerOption Answer, int Index)>();
            selected.AddRange(correctList.Select(x => (x.Answer, x.Index)));

            // 2. dobieramy błędne, jeśli brakuje do limitu
            if (selected.Count < limit)
            {
                var extra = incorrectList
                    .OrderBy(_ => _random.Next())
                    .Take(limit - selected.Count)
                    .Select(x => (x.Answer, x.Index));

                selected.AddRange(extra);
            }

            // 3. kolejność
            if (block.ShuffleAnswers)
            {
                selected = selected
                    .OrderBy(_ => _random.Next())
                    .ToList();
            }
            else
            {
                selected = selected
                    .OrderBy(x => x.Index)
                    .ToList();
            }

            // 4. konwersja
            return selected
                .Select(x => new GeneratedAnswer
                {
                    Text = x.Answer.Text,
                    IsCorrect = x.Answer.IsCorrect
                })
                .ToList();
        }




    }
}   
