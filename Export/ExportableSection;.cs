using System.Collections.Generic;
using Generator_sprawdzianów.Models;

namespace Generator_sprawdzianów.Export
{
    public class ExportableSection
    {
        public string Name { get; set; }
        public List<ExportableQuestion> Questions { get; set; } = new();
    }

    public class ExportableQuestion
    {
        public QuestionType Type { get; set; }
        public string Text { get; set; }
        public bool? TrueFalseAnswer { get; set; }

        public List<AnswerOption> Answers { get; set; }
        public List<MatchingLeftItem> MatchingLeft { get; set; }
        public List<MatchingRightItem> MatchingRight { get; set; }
    }
}
