using Generator_sprawdzianów.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Generator_sprawdzianów.Services
{
    public static class EvalBeeExporter
    {
        public static void ExportCsv(ProjectModel project, List<GeneratedVariant> variants, string path)
        {
            // ZAWSZE 5 wariantów: A, B, C, D, E
            var usedVariants = variants.Take(5).ToList();

            var sb = new StringBuilder();

            // ------------------------------------------------------------
            // 1. Nagłówek
            // ------------------------------------------------------------
            sb.Append("Q No");
            for (int i = 0; i < usedVariants.Count; i++)
            {
                char setLetter = (char)('A' + i);
                sb.Append($",\"Exam Set {setLetter}\"");
            }
            sb.AppendLine();

            // ------------------------------------------------------------
            // 2. Maksymalny EvalBeeIndex
            // ------------------------------------------------------------
            // ------------------------------------------------------------
            // 2. Zbieramy wszystkie pytania
            // ------------------------------------------------------------
            var allQuestions = usedVariants
                .SelectMany(v => v.Questions)
                .ToList();

            // Jeśli z jakiegoś powodu nie ma żadnych pytań – zapisujemy tylko nagłówek
            if (!allQuestions.Any())
            {
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                return;
            }

            int maxIndex = allQuestions.Max(q => q.EvalBeeIndex);

            // ------------------------------------------------------------
            // 3. Wiersze 1..maxIndex
            // ------------------------------------------------------------
            for (int index = 1; index <= maxIndex; index++)
            {
                sb.Append(index);

                foreach (var variant in usedVariants)
                {
                    var questions = variant.Questions
                        .Where(q => q.EvalBeeIndex == index)
                        .ToList();

                    string cell = BuildCell(questions);

                    sb.Append(",");
                    sb.Append($"\"{CsvEscape(cell)}\"");
                }

                sb.AppendLine();
            }

            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        // ------------------------------------------------------------
        // ESCAPE CSV (rozwiązuje błędy TF i Multi!)
        // ------------------------------------------------------------
        private static string CsvEscape(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            return value.Replace("\"", "\"\"");
        }

        // ------------------------------------------------------------
        // 4. Komórka CSV dla jednego wariantu i jednego pytania
        // ------------------------------------------------------------
        private static string BuildCell(List<GeneratedQuestion> questions)
        {
            if (questions == null || questions.Count == 0)
                return "";

            var q = questions.First();

            return q.Type switch
            {
                QuestionType.SingleChoice => GetLettersForChoice(q),
                QuestionType.MultipleChoice => GetLettersForChoice(q),
                QuestionType.SameAnswers => GetLettersForChoice(q),
                QuestionType.TrueFalse => GetLettersForTrueFalse(q),
                QuestionType.Matching => GetLetterForMatchingRow(q),
                QuestionType.Open => "",
                QuestionType.TextOnly => "",
                QuestionType.Image => "",
                _ => ""
            };
        }

        // ------------------------------------------------------------
        // 5. ABC / wielokrotny wybór / SameAnswers
        // ------------------------------------------------------------
        private static string GetLettersForChoice(GeneratedQuestion q)
        {
            var letters = q.Answers
                .Select((a, i) => new { a, i })
                .Where(x => x.a.IsCorrect)
                .Select(x => ((char)('A' + x.i)).ToString())
                .ToList();

            return string.Join(", ", letters);
        }

        // ------------------------------------------------------------
        // 6. TRUE/FALSE → "True" / "False"
        // ------------------------------------------------------------
        private static string GetLettersForTrueFalse(GeneratedQuestion q)
        {
            var correct = q.Answers.FirstOrDefault(a => a.IsCorrect);
            if (correct == null)
                return "";

            string t = correct.Text.Trim().ToLower();

            if (t == "prawda" || t == "true" || t == "tak")
                return "True";

            if (t == "fałsz" || t == "falsz" || t == "false" || t == "nie")
                return "False";

            // fallback — jeśli ktoś zmieni tekst odpowiedzi
            return correct.IsCorrect ? "True" : "False";
        }

        // ------------------------------------------------------------
        // 7. MATCHING → jedna litera (każdy wiersz = osobne pytanie)
        // ------------------------------------------------------------
        private static string GetLetterForMatchingRow(GeneratedQuestion q)
        {
            if (q.MatchingCorrectRightIndex == null)
                return "";

            int idx = q.MatchingCorrectRightIndex.Value;
            return ((char)('A' + idx)).ToString();
        }
    }
}
