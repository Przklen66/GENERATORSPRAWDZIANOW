using Generator_sprawdzianów.ViewModels;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.IO;
using PdfiumViewer;
using System.Drawing.Imaging;
using System.Text.Json.Serialization;


namespace Generator_sprawdzianów.Models
{
    public class ProjectModel

    {

        public int Version { get; set; } = 1;

        public ExamMode Mode { get; set; }

        public List<QuestionSection> Sections { get; set; } = new();

        public PdfSettings PdfSettings { get; set; }
        public string ProjectFolder { get; set; }
        public ProjectModel()
        {
            System.Diagnostics.Debug.WriteLine("CTOR ProjectModel");
        }
    }




    public class PdfSettings
    {
        public int FontSize { get; set; } = 11;
        public string FontFamily { get; set; } = "Inter";

        public int VariantFontSize { get; set; } = 18;

        public List<string> Variants { get; set; } 

        public PdfHeader Header { get; set; } = new PdfHeader();
        public PdfFooter Footer { get; set; } = new PdfFooter();

        public ObservableCollection<PdfElement> Elements { get; set; } = new();

        public AnswerLayout AnswerLayout { get; set; } = AnswerLayout.OnePerLine;

        // ⭐ NOWE — sposób numeracji zadań (ciągła / zadania + podpunkty)
        public NumberingMode NumberingMode { get; set; } = NumberingMode.TasksAndSubtasks;

        public PdfSettings()
        {
            System.Diagnostics.Debug.WriteLine("CTOR PdfSettings");
        }

    }

    public enum NumberingMode
    {
        TasksAndSubtasks,
        Continuous
    }

    public class PdfHeader
    {
        public string Signature { get; set; } = "";
        public string Subject { get; set; } = "";
        public string Scope { get; set; } = "";
        public string Points { get; set; } = "";
        public string Time { get; set; } = "";
        public string Notes { get; set; } = "";

        public bool HasAnswerSheet { get; set; }
        public bool HasRecording { get; set; }
        public bool HasPresentation { get; set; }
        public bool HasAttachment { get; set; }

        public string FontFamily { get; set; } = "Inter";
    }

    public class PdfFooter
    {
        public string Left { get; set; } = "";
        public string Center { get; set; } = "Wariant {variant}";
        public string Right { get; set; } = "Strona {page} z {pages}";
    }

    public abstract class PdfElement : INotifyPropertyChanged
    {
        public PdfElementType Type { get; set; }

        public virtual string Label => Type.ToString();

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public enum PdfElementType
    {
        TextBlock,
        QuestionSectionBlock,
        ImageBlock,
        OpenTaskBlock,
        Spacer,
        PageBreak,
        TaskContent,
        OpenTaskMarker,
        CustomSubpointsTask,
        ExternalPdfPage
    }

    public class PdfExternalPageElement : PdfElement
    {
        private byte[] _pdfBytes;
        public byte[] PdfBytes
        {
            get => _pdfBytes;
            set { _pdfBytes = value; OnPropertyChanged(); }
        }

        private int _pageNumber;
        public int PageNumber
        {
            get => _pageNumber;
            set { _pageNumber = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); }
        }

        private string _originalFileName;
        public string OriginalFileName
        {
            get => _originalFileName;
            set { _originalFileName = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); }
        }

        public override string Label
            => $"PDF: {OriginalFileName} — strona {PageNumber}";

        public PdfExternalPageElement()
        {
            Type = PdfElementType.ExternalPdfPage;
        }
        public byte[] RenderToPng(int dpi = 200)
        {
            using var stream = new MemoryStream(PdfBytes);
            using var doc = PdfDocument.Load(stream);

            // PageNumber jest 1-based, Pdfium używa 0-based
            using var bitmap = doc.Render(PageNumber - 1, dpi, dpi, true);

            using var ms = new MemoryStream();
            bitmap.Save(ms, ImageFormat.Png);
            return ms.ToArray();
        }

    }


    public class TaskContentElement : PdfElement
    {
        private int _taskNumber;
        public int TaskNumber
        {
            get => _taskNumber;
            set { _taskNumber = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); }
        }

        private string _content = "";
        public string Content
        {
            get => _content;
            set { _content = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); }
        }

        public override string Label
            => $"Zadanie {TaskNumber}: {Trim(Content)}";

        public TaskContentElement()
        {
            Type = PdfElementType.TaskContent;
        }

        private string Trim(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "(puste)";
            s = s.Replace("\n", " ").Replace("\r", " ");
            return s.Length > 40 ? s.Substring(0, 40) + "..." : s;
        }
    }

    public class OpenTaskMarkerElement : PdfElement
    {
        private int _evalbeeNumber;
        public int EvalbeeNumber
        {
            get => _evalbeeNumber;
            set { _evalbeeNumber = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); }
        }

        public override string Label
            => $"Zadanie otwarte #{EvalbeeNumber}";

        public OpenTaskMarkerElement()
        {
            Type = PdfElementType.OpenTaskMarker;
        }
    }

    public class TextBlockElement : PdfElement
    {
        private string _text = "";
        public string Text
        {
            get => _text;
            set { _text = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); }
        }

        private TextAlignmentOption _alignment = TextAlignmentOption.Left;
        public TextAlignmentOption Alignment
        {
            get => _alignment;
            set { _alignment = value; OnPropertyChanged(); }
        }

        private bool _bold;
        public bool Bold
        {
            get => _bold;
            set { _bold = value; OnPropertyChanged(); }
        }

        private bool _italic;
        public bool Italic
        {
            get => _italic;
            set { _italic = value; OnPropertyChanged(); }
        }

        private bool _underline;
        public bool Underline
        {
            get => _underline;
            set { _underline = value; OnPropertyChanged(); }
        }

        public override string Label
            => $"Tekst: {Trim(Text)}";

        public TextBlockElement()
        {
            Type = PdfElementType.TextBlock;
        }

        private string Trim(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "(puste)";
            s = s.Replace("\n", " ").Replace("\r", " ");
            return s.Length > 40 ? s.Substring(0, 40) + "..." : s;
        }
    }

    public class SubpointsTaskElement : PdfElement
    {


        public ObservableCollection<Subpoint> Subpoints { get; set; }
            = new ObservableCollection<Subpoint>();


        private int _subpointsToUse = 2;
        public int SubpointsToUse
        {
            get => _subpointsToUse;
            set { _subpointsToUse = value; OnPropertyChanged(); }
        }

        private bool _shuffleSubpoints = false;
        public bool ShuffleSubpoints
        {
            get => _shuffleSubpoints;
            set { _shuffleSubpoints = value; OnPropertyChanged(); }
        }

        public override string Label
            => $"Podpunkty";

        public SubpointsTaskElement()
        {
            Type = PdfElementType.CustomSubpointsTask; // dodamy enum za chwilę
        }

        private string Trim(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "(puste)";
            s = s.Replace("\n", " ").Replace("\r", " ");
            return s.Length > 40 ? s.Substring(0, 40) + "..." : s;
        }
    }


    public class Subpoint : INotifyPropertyChanged
    {
        private string _text;
        public string Text
        {
            get => _text;
            set
            {
                _text = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }


    public class QuestionSectionBlockElement : PdfElement
    {
        public string SectionId { get; set; }
        private QuestionSection _section;

        [JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public QuestionSection Section
        {
            get => _section;
            set
            {
                _section = value;
                SectionId = value?.Id;   // ⭐ zapamiętujemy ID sekcji
                OnPropertyChanged();
                OnPropertyChanged(nameof(Label));
            }
        }


        private int _questionCount = 1;
        public int QuestionCount    
        {
            get => _questionCount;
            set { _questionCount = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); }
        }

        private int _answersLimit = 4;
        public int AnswersLimit
        {
            get => _answersLimit;
            set { _answersLimit = value; OnPropertyChanged(); }
        }

        private bool _allowReorder = true;
        public bool AllowReorder
        {
            get => _allowReorder;
            set { _allowReorder = value; OnPropertyChanged(); }
        }

        private bool _shuffleAnswers;
        public bool ShuffleAnswers
        {
            get => _shuffleAnswers;
            set { _shuffleAnswers = value; OnPropertyChanged(); }
        }

        private bool _hideLeftColumn;
        public bool HideLeftColumn
        {
            get => _hideLeftColumn;
            set { _hideLeftColumn = value; OnPropertyChanged(); }
        }

        // ⭐ NOWE — mieszanie lewej/prawej kolumny w Matching
        private bool _shuffleLeftColumn;
        public bool ShuffleLeftColumn
        {
            get => _shuffleLeftColumn;
            set { _shuffleLeftColumn = value; OnPropertyChanged(); }
        }

        private bool _shuffleRightColumn;
        public bool ShuffleRightColumn
        {
            get => _shuffleRightColumn;
            set { _shuffleRightColumn = value; OnPropertyChanged(); }
        }

        private AnswerLayout _answerLayout = AnswerLayout.OnePerLine;
        public AnswerLayout AnswerLayout
        {
            get => _answerLayout;
            set { _answerLayout = value; OnPropertyChanged(); }
        }

        public override string Label
            => Section == null
                ? "Sekcja pytań (nie wybrano)"
                : $"Sekcja: {Section.Name} ({QuestionCount} pytań)";

        public QuestionSectionBlockElement()
        {
            Type = PdfElementType.QuestionSectionBlock;
        }
    }

    public class ImageBlockElement : PdfElement
    {
        private string _imagePath = "";
        public string ImagePath
        {
            get => _imagePath;
            set { _imagePath = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); }
        }

        public override string Label
            => $"Obrazek: {Path.GetFileName(ImagePath)}";

        public ImageBlockElement()
        {
            Type = PdfElementType.ImageBlock;
        }
    }

    public class OpenTaskBlockElement : PdfElement
    {
        private int _lines = 5;
        public int Lines
        {
            get => _lines;
            set { _lines = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); }
        }

        public override string Label
            => $"Zadanie otwarte — {Lines} linii";

        public OpenTaskBlockElement()
        {
            Type = PdfElementType.OpenTaskBlock;
        }
    }

    public class SpacerElement : PdfElement
    {
        private double _height = 10;
        public double Height
        {
            get => _height;
            set { _height = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); }
        }

        public override string Label
            => $"Odstęp: {Height}px";

        public SpacerElement()
        {
            Type = PdfElementType.Spacer;
        }
    }

    public class PageBreakElement : PdfElement
    {
        public override string Label => "Podział strony";

        public PageBreakElement()
        {
            Type = PdfElementType.PageBreak;
        }
    }
}
