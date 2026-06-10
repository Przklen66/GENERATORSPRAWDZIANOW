namespace Generator_sprawdzianów.Models
{
    public class ExamModel
    {
        public string Signature { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string MaterialScope { get; set; } = string.Empty;
        public string Points { get; set; } = string.Empty;
        public string WorkTime { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;

        public string ExamType { get; set; } = "Pytania testowe";

        public bool HasAnswerSheet { get; set; }
        public bool HasRecording { get; set; }
        public bool HasPresentation { get; set; }
        public bool HasAttachment { get; set; }
    }
}
