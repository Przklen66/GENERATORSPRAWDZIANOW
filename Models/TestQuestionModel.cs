using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System;
namespace Generator_sprawdzianów.Models
{
    public class TestQuestionModel : INotifyPropertyChanged
    {
        private QuestionSection _section;
        private bool? _trueFalseAnswer;
        private int _number;
        public string Id { get; set; } = Guid.NewGuid().ToString();


        public int Number
        {
            get => _number;
            set
            {
                if (_number != value)
                {
                    _number = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(DisplayName)); // ⭐ kluczowe
                }
            }
        }




        private string _text = "";
        public string Text
        {
            get => _text;
            set
            {
                if (_text != value)
                {
                    _text = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(DisplayName)); // ⭐ KLUCZOWE
                }
            }
        }

        public string? ImagePath { get; set; }

        // ⭐ JEDYNA poprawna wersja DisplayName
        public string DisplayName
        {
            get
            {
                // 1. Treść pytania (jeśli istnieje)
                if (!string.IsNullOrWhiteSpace(Text))
                    return Trim(Text);

                // 2. Normalne odpowiedzi (SingleChoice / MultiChoice)
                if (Answers != null && Answers.Any())
                    return Trim(Answers.First().Text);

                // 3. Matching (połącz)
                if (MatchingLeft != null && MatchingLeft.Any() &&
                    MatchingRight != null && MatchingRight.Any())
                {
                    string left = MatchingLeft.First().Text ?? "";
                    string right = MatchingRight.First().Text ?? "";
                    return Trim($"Połącz-tylko 1 na sekcję!");
                }

                // 4. True/False
                if (Type == QuestionType.TrueFalse)
                    return "(prawda/fałsz)";

                // 5. Fallback
                return "(puste)";


            }


        }

        private string Trim(string s)
        {
            if (string.IsNullOrWhiteSpace(s))
                return "(puste)";

            return s.Length > 25 ? s.Substring(0, 25) + "…" : s;
        }

        public TestQuestionModel()
        {
            Answers.CollectionChanged += (s, e) =>
            {
                if (e.NewItems != null)
                {
                    foreach (AnswerOption a in e.NewItems)
                        a.ParentQuestion = this;
                }

                OnPropertyChanged(nameof(DisplayName));
            };
        }


        public QuestionSection Section
        {
            get => _section;
            set
            {
                if (_section != value)
                {
                    _section = value;
                    OnPropertyChanged();
                }
            }
        }

        public ObservableCollection<AnswerOption> Answers { get; set; }
            = new ObservableCollection<AnswerOption>();

        public QuestionType Type { get; set; } = QuestionType.SingleChoice;

        public int Points { get; set; }
        public int AnswersToDraw { get; set; } = 4;

        public bool? TrueFalseAnswer
        {
            get => _trueFalseAnswer;
            set
            {
                if (_trueFalseAnswer != value)
                {
                    _trueFalseAnswer = value;
                    OnPropertyChanged();
                }
            }
        }

        public ObservableCollection<MatchingLeftItem> MatchingLeft { get; set; }
            = new ObservableCollection<MatchingLeftItem>();

        public ObservableCollection<MatchingRightItem> MatchingRight { get; set; }
            = new ObservableCollection<MatchingRightItem>();

        public event PropertyChangedEventHandler? PropertyChanged;
        public void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class QuestionSection : INotifyPropertyChanged
    {
        private string _name;
        private bool _allowShuffle;
        private bool _shuffleAnswers;
        public string Id { get; set; } = Guid.NewGuid().ToString();  // ⭐ NOWE
        public QuestionSection()
        {
            Questions.CollectionChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(DisplayName));
            };
        }

        public string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(DisplayName)); // ⭐ kluczowe
                }
            }

        }

        public string DisplayName
        {
            get
            {
                int count = Questions?.Count ?? 0;
                return $"{Name} ({count})";
            }
        }


        public bool AllowShuffle
        {
            get => _allowShuffle;
            set
            {
                if (_allowShuffle != value)
                {
                    _allowShuffle = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool ShuffleAnswers
        {
            get => _shuffleAnswers;
            set
            {
                if (_shuffleAnswers != value)
                {
                    _shuffleAnswers = value;
                    OnPropertyChanged();
                }
            }
        }

        public ObservableCollection<TestQuestionModel> Questions { get; set; }
            = new ObservableCollection<TestQuestionModel>();

        public event PropertyChangedEventHandler? PropertyChanged;
        public void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class MatchingLeftItem : INotifyPropertyChanged
    {
        private string _text = "";
        private int? _correctRightIndex;

        public string Text
        {
            get => _text;
            set
            {
                if (_text != value)
                {
                    _text = value;
                    OnPropertyChanged();
                }
            }
        }

        public int? CorrectRightIndex
        {
            get => _correctRightIndex;
            set
            {
                if (_correctRightIndex != value)
                {
                    _correctRightIndex = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        public void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public enum QuestionType
    {
        SingleChoice,
        MultipleChoice,
        TrueFalse,
        Open,
        Matching,
        SameAnswers,
        TextOnly,
        Image
    }
}
