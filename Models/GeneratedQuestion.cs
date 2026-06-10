using System.Collections.ObjectModel;
using System.Collections.Generic;

namespace Generator_sprawdzianów.Models
{
    public class GeneratedAnswer
    {
        public string Text { get; set; } = "";
        public bool IsCorrect { get; set; }
    }

    public class GeneratedQuestion
    {
        // Globalny indeks EvalBee (1,2,3,...)
        public int EvalBeeIndex { get; set; }

        // Informacje o sekcji i etykiecie zadania
        public string SectionName { get; set; } = "";
        public string TaskLabel { get; set; } = "";
        public string Text { get; set; } = "";

        // ABC / True-False
        public ObservableCollection<GeneratedAnswer> Answers { get; set; }
            = new ObservableCollection<GeneratedAnswer>();

        // MATCHING — prawa i lewa kolumna
        public List<string> MatchingLeft { get; set; } = new();
        public List<string> MatchingRight { get; set; } = new();

        // Czy ukrywać lewą kolumnę w PDF
        public bool HideLeftColumn { get; set; }

        // Typ pytania
        public QuestionType Type { get; set; }

        // Oryginalne pytanie z bazy (TestQuestionModel)
        public TestQuestionModel? SourceQuestion { get; set; }

        // ⭐ NOWE — numer wiersza matching (0,1,2…)
        // Dla ABC/TF = -1
        public int MatchingRowIndex { get; set; } = -1;
        public int? MatchingCorrectRightIndex { get; set; }
    }

    public class GeneratedVariant
    {
        public string VariantName { get; set; } = "";
        public List<GeneratedQuestion> Questions { get; set; }
            = new List<GeneratedQuestion>();
    }
}
