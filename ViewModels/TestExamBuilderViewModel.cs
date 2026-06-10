using Generator_sprawdzianów.Export;
using Generator_sprawdzianów.Models;
using Generator_sprawdzianów.Services;
using Generator_sprawdzianów.Views;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.Arm;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;

namespace Generator_sprawdzianów.ViewModels
{
    public class TestExamBuilderViewModel : INotifyPropertyChanged
    {
        // ------------------------------
        //  POLA I WŁAŚCIWOŚCI
        // ------------------------------

        private ExamMode _mode = ExamMode.Test;
        public ExamMode Mode
        {
            get => _mode;
            set
            {
                _mode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsMixedMode));
            }
        }

        public bool IsMixedMode => Mode == ExamMode.Mieszany;

        public ObservableCollection<QuestionSection> Sections { get; set; }
            = new ObservableCollection<QuestionSection>();

        private TestQuestionModel? _selectedQuestion;

        public TestQuestionModel? SelectedQuestion
        {
            get => _selectedQuestion;
            set
            {
                if (_selectedQuestion != null)
                    _selectedQuestion.PropertyChanged -= Question_PropertyChanged;

                _selectedQuestion = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsSectionSelected));

                if (_selectedQuestion != null)
                    _selectedQuestion.PropertyChanged += Question_PropertyChanged;
            }
        }

        private QuestionSection? _selectedSection;
        public QuestionSection? SelectedSection
        {
            get => _selectedSection;
            set
            {
                _selectedSection = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsSectionSelected));
            }
        }

        public bool IsSectionSelected => SelectedSection != null && SelectedQuestion == null;
        public string? CurrentProjectPath { get; private set; }

        // ------------------------------
        //  KOMENDY
        // ------------------------------

        public ICommand AddSectionCommand { get; private set; }
        public ICommand EditSectionNameCommand { get; private set; }
        public ICommand AddTestQuestionCommand { get; private set; }
        public ICommand AddTrueFalseQuestionCommand { get; private set; }
        public ICommand AddAnswerCommand { get; private set; }
        public ICommand RemoveAnswerCommand { get; private set; }
        public ICommand DeleteSectionCommand { get; private set; }
        public ICommand DeleteQuestionCommand { get; private set; }
        public ICommand GoHomeCommand { get; private set; }
        public ICommand AddSameAnswersQuestionCommand { get; private set; }
        public ICommand AddTextOnlyQuestionCommand { get; private set; }
        public ICommand AddImageQuestionCommand { get; private set; }
        public ICommand AddMatchingQuestionCommand { get; private set; }
        public ICommand AddLeftMatchingItemCommand { get; private set; }
        public ICommand AddRightMatchingItemCommand { get; private set; }
        public ICommand RemoveLeftMatchingItemCommand { get; private set; }
        public ICommand RemoveRightMatchingItemCommand { get; private set; }
        public ICommand SaveProjectCommand { get; private set; }
        public ICommand OpenPdfDesignerCommand { get; private set; }
        public ICommand MoveQuestionUpCommand { get; private set; }
        public ICommand MoveQuestionDownCommand { get; private set; }
        public ICommand ExportSectionCommand { get; private set; }
        public ICommand ImportSectionCommand { get; private set; }
        public ICommand DuplicateQuestionCommand { get; private set; }
        private ProjectModel? _currentProject;
        private PdfSettings? _currentPdfSettings;
        public ICommand SaveCommand { get; private set; }
        public ICommand SaveAsCommand { get; private set; }
        public PdfSettings PdfSettings { get; }
        private PdfDesignerViewModel? _pdfDesignerVm;




        // ------------------------------
        //  KONSTRUKTOR
        // ------------------------------

        private void InitializeCommands()
        {
            AddSectionCommand = new RelayCommand(_ => AddSection());
            EditSectionNameCommand = new RelayCommand(_ => EditSectionName(), _ => SelectedSection != null);
            AddTestQuestionCommand = new RelayCommand(_ => AddTestQuestion());
            AddTrueFalseQuestionCommand = new RelayCommand(_ => AddTrueFalseQuestion());
            AddAnswerCommand = new RelayCommand(_ => AddAnswer(), _ => SelectedQuestion != null);
            RemoveAnswerCommand = new RelayCommand(_ => RemoveAnswer(), _ => CanRemoveAnswer());
            DeleteSectionCommand = new RelayCommand(_ => DeleteSection(), _ => SelectedSection != null);
            DeleteQuestionCommand = new RelayCommand(_ => DeleteQuestion(), _ => SelectedQuestion != null);
            GoHomeCommand = new RelayCommand(_ => GoHome());
            AddSameAnswersQuestionCommand = new RelayCommand(_ => AddSameAnswersQuestion());
            AddTextOnlyQuestionCommand = new RelayCommand(_ => AddTextOnlyQuestion());
            AddImageQuestionCommand = new RelayCommand(_ => AddImageQuestion());
            AddMatchingQuestionCommand = new RelayCommand(_ => AddMatchingQuestion());
            DuplicateQuestionCommand = new RelayCommand(_ => DuplicateQuestion(), _ => SelectedQuestion != null);
            AddLeftMatchingItemCommand = new RelayCommand(_ =>
            {
                if (SelectedQuestion?.Type == QuestionType.Matching)
                    SelectedQuestion.MatchingLeft.Add(new MatchingLeftItem { Text = "" });
            });

            AddRightMatchingItemCommand = new RelayCommand(_ =>
            {
                if (SelectedQuestion?.Type == QuestionType.Matching)
                    SelectedQuestion.MatchingRight.Add(new MatchingRightItem { Text = "" });
            });

            RemoveLeftMatchingItemCommand = new RelayCommand(_ =>
            {
                if (SelectedQuestion?.Type == QuestionType.Matching &&
                    SelectedQuestion.MatchingLeft.Count > 0)
                    SelectedQuestion.MatchingLeft.RemoveAt(SelectedQuestion.MatchingLeft.Count - 1);
            });

            RemoveRightMatchingItemCommand = new RelayCommand(_ =>
            {
                if (SelectedQuestion?.Type == QuestionType.Matching &&
                    SelectedQuestion.MatchingRight.Count > 0)
                    SelectedQuestion.MatchingRight.RemoveAt(SelectedQuestion.MatchingRight.Count - 1);
            });


            OpenPdfDesignerCommand = new RelayCommand(_ => OpenPdfDesigner());
            MoveQuestionUpCommand = new RelayCommand(_ => MoveQuestionUp(), _ => CanMoveQuestionUp());
            MoveQuestionDownCommand = new RelayCommand(_ => MoveQuestionDown(), _ => CanMoveQuestionDown());
            ExportSectionCommand = new RelayCommand(_ => ExportSection(), _ => SelectedSection != null);
            ImportSectionCommand = new RelayCommand(_ => ImportSection());
            SaveCommand = new RelayCommand(Save, CanSave);
            SaveAsCommand = new RelayCommand(SaveAs);
        }


        public TestExamBuilderViewModel(string projectFolder, bool isNewProject)
        {
            _currentProject = new ProjectModel
            {
                ProjectFolder = projectFolder,
                Sections = new List<QuestionSection>(),
                PdfSettings = new PdfSettings()
            };
            _currentProject.PdfSettings.Variants = new List<string> { "A", "B", "C", "D", "E" };

            _currentPdfSettings = _currentProject.PdfSettings;
            Mode = ExamMode.Test;

            if (isNewProject)
            {
                var defaultSection = new QuestionSection { Name = "Sekcja" };
                Sections.Add(defaultSection);
                SelectedSection = defaultSection;
            }

            InitializeCommands();
        }

        public TestExamBuilderViewModel(ProjectModel loadedProject, string projectPath)
        {
            _currentProject = loadedProject;
            _currentPdfSettings = loadedProject.PdfSettings;

            // KLUCZOWE — ścieżka do pliku projektu
            CurrentProjectPath = projectPath;

            // Wczytanie sekcji
            Sections = new ObservableCollection<QuestionSection>(_currentProject.Sections);

            // Ustawienie pierwszej sekcji jako wybranej
            SelectedSection = Sections.FirstOrDefault();

            InitializeCommands();
        }

        public void SetCurrentProjectPath(string path)
        {
            CurrentProjectPath = path;
            OnPropertyChanged(nameof(CurrentProjectPath)); // możesz zostawić, bo masz INotifyPropertyChanged
        }

        public void ApplyPdfDesignerResult(ProjectModel projectFromDesigner)
        {
            _currentProject = projectFromDesigner;
            _currentPdfSettings = projectFromDesigner.PdfSettings;
        }


        // ------------------------------
        //  NAWIGACJA / WYJŚCIE
        // ------------------------------

        public Action? GoHomeAction { get; set; }

        private void GoHome()
        {
            // NIE wyświetlamy tu MessageBoxa
            GoHomeAction?.Invoke();
        }

        // Ta metoda zostaje, ale NIE jest wywoływana z GoHome()
        // Wywoła ją tylko MainWindow_Closing
        public bool ConfirmExit()
        {
            var result = MessageBox.Show(
                "Czy na pewno chcesz wyjść? Niezapisane zmiany zostaną utracone!",
                "Potwierdzenie",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );

            return result == MessageBoxResult.Yes;
        }

        // ------------------------------
        //  FUNKCJA ZAPISZ 
        // ------------------------------
        private bool CanSave(object? _)
        {
            return !string.IsNullOrWhiteSpace(CurrentProjectPath);
        }


        private void Save(object? _)
        {
            if (string.IsNullOrWhiteSpace(CurrentProjectPath))
            {
                SaveAs(null);
                return;
            }

            var projectToSave = BuildProjectModel();   // ⭐ KLUCZOWE
            ProjectSaver.SaveToPath(projectToSave, CurrentProjectPath);

            ReloadProjectFromDisk();
            _pdfDesignerVm?.ReloadProject(_currentProject);
        }


        private void SaveAs(object? _)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Projekt sprawdzianu (*.gsproj)|*.gsproj"
            };

            if (dialog.ShowDialog() == true)
            {
                CurrentProjectPath = dialog.FileName;

                var projectToSave = BuildProjectModel();   // ⭐ KLUCZOWE
                ProjectSaver.SaveToPath(projectToSave, CurrentProjectPath);

                ReloadProjectFromDisk();
                _pdfDesignerVm?.ReloadProject(_currentProject);
            }
        }


        private void ReloadProjectFromDisk()
        {
            if (string.IsNullOrWhiteSpace(CurrentProjectPath))
                return;

            // 1. Tworzymy nowy TEMP
            string tempFolder = Path.Combine(
                Path.GetTempPath(),
                "gsproj_load_" + Guid.NewGuid().ToString("N")
            );

            Directory.CreateDirectory(tempFolder);

            // 2. Rozpakowujemy ZIP do nowego TEMP
            System.IO.Compression.ZipFile.ExtractToDirectory(CurrentProjectPath, tempFolder);

            // 3. Wczytujemy project.json
            string jsonPath = Path.Combine(tempFolder, "project.json");
            string json = File.ReadAllText(jsonPath);

            var settings = new Newtonsoft.Json.JsonSerializerSettings
            {
                TypeNameHandling = Newtonsoft.Json.TypeNameHandling.All
            };

            var project = Newtonsoft.Json.JsonConvert.DeserializeObject<ProjectModel>(json, settings);

            // 4. Ustawiamy folder projektu
            project.ProjectFolder = tempFolder;

            // 5. Naprawiamy ParentQuestion
            foreach (var section in project.Sections)
                foreach (var q in section.Questions)
                    foreach (var a in q.Answers)
                        a.ParentQuestion = q;

            // 6. Podmieniamy aktualny projekt
            _currentProject = project;
            _currentPdfSettings = project.PdfSettings;
        }




        // ------------------------------
        //  PRZESUWANIE PYTAŃ W GÓRĘ / DÓŁ I POWIELANIE
        // ------------------------------

        private void DuplicateQuestion()
        {
            if (SelectedSection == null || SelectedQuestion == null)
                return;

            var original = SelectedQuestion;

            var copy = new TestQuestionModel
            {
                Section = SelectedSection,
                Type = original.Type,
                Points = original.Points,
                AnswersToDraw = original.AnswersToDraw,
                TrueFalseAnswer = original.TrueFalseAnswer,
                Answers = new ObservableCollection<AnswerOption>(),
                MatchingLeft = new ObservableCollection<MatchingLeftItem>(),
                MatchingRight = new ObservableCollection<MatchingRightItem>()
            };

            foreach (var a in original.Answers)
            {
                copy.Answers.Add(new AnswerOption
                {
                    Text = a.Text,
                    IsCorrect = a.IsCorrect,
                    ImagePath = a.ImagePath
                });
            }

            foreach (var ml in original.MatchingLeft)
            {
                copy.MatchingLeft.Add(new MatchingLeftItem
                {
                    Text = ml.Text,
                    CorrectRightIndex = ml.CorrectRightIndex
                });
            }

            foreach (var mr in original.MatchingRight)
            {
                copy.MatchingRight.Add(new MatchingRightItem
                {
                    Text = mr.Text
                });
            }

            int index = SelectedSection.Questions.IndexOf(original);
            SelectedSection.Questions.Insert(index + 1, copy);

            SelectedQuestion = copy;

            RenumberQuestions();
        }


        private bool CanMoveQuestionUp()
        {
            if (SelectedQuestion == null || SelectedSection == null)
                return false;

            int index = SelectedSection.Questions.IndexOf(SelectedQuestion);
            return index > 0;
        }

        private bool CanMoveQuestionDown()
        {
            if (SelectedQuestion == null || SelectedSection == null)
                return false;

            int index = SelectedSection.Questions.IndexOf(SelectedQuestion);
            return index < SelectedSection.Questions.Count - 1;
        }

        private void MoveQuestionUp()
        {
            if (SelectedQuestion == null || SelectedSection == null)
                return;

            var list = SelectedSection.Questions;
            int index = list.IndexOf(SelectedQuestion);
            if (index <= 0) return;

            var item = list[index];
            list.RemoveAt(index);
            list.Insert(index - 1, item);

            RenumberQuestions();
            OnPropertyChanged(nameof(SelectedSection));
        }

        private void MoveQuestionDown()
        {
            if (SelectedQuestion == null || SelectedSection == null)
                return;

            var list = SelectedSection.Questions;
            int index = list.IndexOf(SelectedQuestion);
            if (index >= list.Count - 1) return;

            var item = list[index];
            list.RemoveAt(index);
            list.Insert(index + 1, item);

            RenumberQuestions();
            OnPropertyChanged(nameof(SelectedSection));
        }

        // ------------------------------
        //  METODY SEKCJI
        // ------------------------------

        private void AddSection()
        {
            var newSection = new QuestionSection
            {
                Id = Guid.NewGuid().ToString(),   // ⭐ nadajemy Id
                Name = "Sekcja"
            };
            Sections.Add(newSection);
            SelectedSection = newSection;
        }

        private void DeleteSection()
        {
            if (SelectedSection == null)
                return;

            var dialog = new DeleteSectionDialog();
            if (dialog.ShowDialog() != true)
                return;

            var action = dialog.Action;

            if (action == DeleteSectionDialog.DeleteAction.Cancel)
                return;

            if (action == DeleteSectionDialog.DeleteAction.Delete)
            {
                SelectedSection.Questions.Clear();
                Sections.Remove(SelectedSection);
                SelectedSection = Sections.FirstOrDefault();
                RenumberQuestions();
                return;
            }

            if (action == DeleteSectionDialog.DeleteAction.Archive)
            {
                var archive = Sections.FirstOrDefault(s => s.Name == "Archiwum");
                if (archive == null)
                {
                    archive = new QuestionSection
                    {
                        Id = Guid.NewGuid().ToString(),   // ⭐ też musi mieć Id
                        Name = "Archiwum"
                    };
                    Sections.Add(archive);
                }


                foreach (var q in SelectedSection.Questions.ToList())
                {
                    q.Section = archive;
                    archive.Questions.Add(q);
                }

                SelectedSection.Questions.Clear();
                Sections.Remove(SelectedSection);
                SelectedSection = archive;

                RenumberQuestions();
            }
        }

        private void EditSectionName()
        {
            if (SelectedSection == null)
                return;

            var dialog = new EditSectionNameDialog(SelectedSection.Name);

            if (dialog.ShowDialog() == true)
            {
                SelectedSection.Name = dialog.SectionName;
                OnPropertyChanged(nameof(Sections));
            }
        }

        // ------------------------------
        //  METODY PYTAŃ
        // ------------------------------

        private void DeleteQuestion()
        {
            if (SelectedQuestion == null)
                return;

            var dialog = new DeleteQuestionDialog();
            if (dialog.ShowDialog() != true || !dialog.Confirmed)
                return;

            var question = SelectedQuestion;

            question.Section?.Questions.Remove(question);
            SelectedQuestion = null;

            RenumberQuestions();
        }

        private void AddTestQuestion()
        {
            if (SelectedSection == null)
                return;

            var q = new TestQuestionModel
            {
                Number = SelectedSection.Questions.Count + 1,
                Text = "",
                Points = 1,
                Type = QuestionType.SingleChoice,
                Section = SelectedSection
            };

            q.Answers.Add(new AnswerOption { Text = "", IsCorrect = true });
            q.Answers.Add(new AnswerOption { Text = "" });
            q.Answers.Add(new AnswerOption { Text = "" });
            q.Answers.Add(new AnswerOption { Text = "" });

            SelectedSection.Questions.Add(q);

            SelectedQuestion = q;
            RenumberQuestions();
        }

        private void AddTrueFalseQuestion()
        {
            if (SelectedSection == null)
                return;

            var q = new TestQuestionModel
            {
                Number = SelectedSection.Questions.Count + 1,
                Text = "",
                Points = 1,
                Type = QuestionType.TrueFalse,
                Section = SelectedSection,
                TrueFalseAnswer = null
            };

            q.Answers.Clear();

            SelectedSection.Questions.Add(q);

            SelectedQuestion = q;
            RenumberQuestions();
        }

        private void AddTextOnlyQuestion()
        {
            if (SelectedSection == null)
                return;

            var q = new TestQuestionModel
            {
                Number = SelectedSection.Questions.Count + 1,
                Text = "",
                Points = 0,
                Type = QuestionType.TextOnly,
                Section = SelectedSection
            };

            SelectedSection.Questions.Add(q);

            SelectedQuestion = q;
            RenumberQuestions();
        }

        private void AddSameAnswersQuestion()
        {
            if (SelectedSection == null)
                return;

            var q = new TestQuestionModel
            {
                Number = SelectedSection.Questions.Count + 1,
                Text = "",
                Points = 1,
                Type = QuestionType.SameAnswers,
                Section = SelectedSection
            };

            q.Answers.Add(new AnswerOption { Text = "" });
            q.Answers.Add(new AnswerOption { Text = "" });
            q.Answers.Add(new AnswerOption { Text = "" });
            q.Answers.Add(new AnswerOption { Text = "" });

            SelectedSection.Questions.Add(q);

            SelectedQuestion = q;
            RenumberQuestions();
        }

        private void AddImageQuestion()
        {
            if (SelectedSection == null)
                return;

            var q = new TestQuestionModel
            {
                Number = SelectedSection.Questions.Count + 1,
                Text = "",
                Points = 0,
                Type = QuestionType.Image,
                Section = SelectedSection,
                ImagePath = null
            };

            SelectedSection.Questions.Add(q);

            SelectedQuestion = q;
            RenumberQuestions();
        }

        private void AddMatchingQuestion()
        {
            if (SelectedSection == null)
                return;

            var q = new TestQuestionModel
            {
                Number = SelectedSection.Questions.Count + 1,
                Text = "",
                Points = 1,
                Type = QuestionType.Matching,
                Section = SelectedSection
            };

            q.MatchingLeft.Add(new MatchingLeftItem { Text = "" });
            q.MatchingLeft.Add(new MatchingLeftItem { Text = "" });
            q.MatchingLeft.Add(new MatchingLeftItem { Text = "" });

            q.MatchingRight.Add(new MatchingRightItem { Text = "" });
            q.MatchingRight.Add(new MatchingRightItem { Text = "" });
            q.MatchingRight.Add(new MatchingRightItem { Text = "" });

            SelectedSection.Questions.Add(q);

            SelectedQuestion = q;
            RenumberQuestions();
        }

        public void SelectImageForQuestion(TestQuestionModel question)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog();
            dialog.Filter = "Pliki graficzne|*.png;*.jpg;*.jpeg;*.bmp;*.gif";

            if (dialog.ShowDialog() != true)
                return;

            var sourcePath = dialog.FileName;

            // ⭐ Normalizujemy obrazek do TEMP, ale NIC nie kopiujemy do projektu
            string safeTempPath = ImageNormalizer.NormalizeImage(sourcePath);

            // ⭐ Zapisujemy TYLKO ścieżkę do pliku tymczasowego
            question.ImagePath = safeTempPath;
        }

        public void MoveQuestionToSection(TestQuestionModel question, QuestionSection newSection)
        {
            if (question == null || newSection == null)
                return;

            var oldSection = Sections.FirstOrDefault(s => s.Questions.Contains(question));
            if (oldSection != null)
                oldSection.Questions.Remove(question);

            question.Section = newSection;
            newSection.Questions.Add(question);

            RenumberQuestions();
        }

        // ------------------------------
        //  METODY ODPOWIEDZI
        // ------------------------------

        private void AddAnswer()
        {
            if (SelectedQuestion == null)
                return;

            SelectedQuestion.Answers.Add(new AnswerOption
            {
                Text = "",
                IsCorrect = false
            });
        }

        private bool CanRemoveAnswer()
        {
            if (SelectedQuestion == null)
                return false;

            return SelectedQuestion.Answers.Count > 1;
        }

        private void RemoveAnswer()
        {
            if (SelectedQuestion == null)
                return;

            if (SelectedQuestion.Answers.Count > 1)
                SelectedQuestion.Answers.RemoveAt(SelectedQuestion.Answers.Count - 1);
        }

        // ------------------------------
        //  EKSPORT / IMPORT SEKCJI
        // ------------------------------

        private void ExportSection()
        {
            if (SelectedSection == null)
                return;

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Sekcja (*.gssection)|*.gssection",
                Title = "Eksport sekcji"
            };

            if (dialog.ShowDialog() != true)
                return;

            var export = new ExportableSection
            {
                Name = SelectedSection.Name,
                Questions = SelectedSection.Questions.Select(q => new ExportableQuestion
                {
                    Type = q.Type,
                    Text = q.Text,
                    TrueFalseAnswer = q.TrueFalseAnswer,
                    Answers = q.Answers.ToList(),
                    MatchingLeft = q.MatchingLeft.ToList(),
                    MatchingRight = q.MatchingRight.ToList()
                }).ToList()
            };

            var json = System.Text.Json.JsonSerializer.Serialize(
                export,
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true });

            File.WriteAllText(dialog.FileName, json);
        }

        private void ImportSection()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Sekcja (*.gssection)|*.gssection",
                Title = "Import sekcji"
            };

            if (dialog.ShowDialog() != true)
                return;

            var json = File.ReadAllText(dialog.FileName);
            var imported = System.Text.Json.JsonSerializer.Deserialize<ExportableSection>(json);

            if (imported == null)
                return;

            var mergeDialog = new ImportSectionDialog(Sections);
            if (mergeDialog.ShowDialog() != true)
                return;

            if (mergeDialog.ImportMode == ImportSectionMode.NewSection)
            {
                var newSection = new QuestionSection
                {
                    Id = Guid.NewGuid().ToString(),   // ⭐ nowa sekcja = nowe Id
                    Name = imported.Name
                };

                foreach (var q in imported.Questions)
                {
                    var newQ = ConvertImportedQuestion(q, newSection);
                    newSection.Questions.Add(newQ);
                }

                Sections.Add(newSection);
            }
            else
            {
                var target = mergeDialog.SelectedSection;

                foreach (var q in imported.Questions)
                {
                    var newQ = ConvertImportedQuestion(q, target);
                    target.Questions.Add(newQ);
                }
            }


            RenumberQuestions();
        }

        private TestQuestionModel ConvertImportedQuestion(ExportableQuestion q, QuestionSection section)
        {
            var newQ = new TestQuestionModel
            {
                Type = q.Type,
                Text = q.Text,
                TrueFalseAnswer = q.TrueFalseAnswer,
                Section = section
            };

            foreach (var a in q.Answers ?? new List<AnswerOption>())
                newQ.Answers.Add(new AnswerOption { Text = a.Text, IsCorrect = a.IsCorrect });

            foreach (var l in q.MatchingLeft ?? new List<MatchingLeftItem>())
                newQ.MatchingLeft.Add(new MatchingLeftItem { Text = l.Text, CorrectRightIndex = l.CorrectRightIndex });

            foreach (var r in q.MatchingRight ?? new List<MatchingRightItem>())
                newQ.MatchingRight.Add(new MatchingRightItem { Text = r.Text });

            return newQ;
        }



        // ------------------------------
        //  RENOMERACJA
        // ------------------------------

        public void RenumberQuestions()
        {
            foreach (var section in Sections)
            {
                for (int i = 0; i < section.Questions.Count; i++)
                {
                    section.Questions[i].Number = i + 1;
                }
            }
        }

        // ------------------------------
        //  OBSŁUGA ZMIAN
        // ------------------------------

        private void Question_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TestQuestionModel.Section))
            {
                var q = sender as TestQuestionModel;
                if (q != null && q.Section != null)
                {
                    MoveQuestionToSection(q, q.Section);
                }
            }
        }

        // ------------------------------
        //  INotifyPropertyChanged
        // ------------------------------

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // ------------------------------
        //  BUILD PROJECT MODEL
        // ------------------------------

        private ProjectModel BuildProjectModel()
        {
            // ⭐ ZAPAMIĘTUJEMY folder projektu
            string folder = _currentProject.ProjectFolder;

            var basePdfSettings = _currentPdfSettings ?? new PdfSettings();
            var pdfSettingsClone = basePdfSettings; // zostawiamy jak było — bez zmian

            // ⭐ TWORZYMY NOWY ProjectModel — jak dotychczas
            var project = new ProjectModel
            {
                ProjectFolder = folder,
                Mode = _currentProject.Mode,
                PdfSettings = pdfSettingsClone,
                Sections = new List<QuestionSection>()
            };

            foreach (var section in Sections)
            {
                var newSection = new QuestionSection
                {
                    Id = section.Id,   // ⭐ KLUCZOWE — przenosimy Id
                    Name = section.Name,
                    AllowShuffle = section.AllowShuffle,
                    ShuffleAnswers = section.ShuffleAnswers,
                    Questions = new ObservableCollection<TestQuestionModel>()
                };

                foreach (var q in section.Questions)
                {
                    var newQ = new TestQuestionModel
                    {
                        Number = q.Number,
                        Text = q.Text,
                        Points = q.Points,
                        Type = q.Type,
                        AnswersToDraw = q.AnswersToDraw,
                        ImagePath = q.ImagePath,
                        TrueFalseAnswer = q.TrueFalseAnswer,
                        Answers = new ObservableCollection<AnswerOption>(),
                        MatchingLeft = new ObservableCollection<MatchingLeftItem>(),
                        MatchingRight = new ObservableCollection<MatchingRightItem>()
                    };

                    foreach (var a in q.Answers)
                        newQ.Answers.Add(new AnswerOption
                        {
                            Text = a.Text,
                            IsCorrect = a.IsCorrect,
                            ImagePath = a.ImagePath
                        });

                    foreach (var l in q.MatchingLeft)
                        newQ.MatchingLeft.Add(new MatchingLeftItem
                        {
                            Text = l.Text,
                            CorrectRightIndex = l.CorrectRightIndex
                        });

                    foreach (var r in q.MatchingRight)
                        newQ.MatchingRight.Add(new MatchingRightItem
                        {
                            Text = r.Text
                        });

                    newSection.Questions.Add(newQ);
                }

                project.Sections.Add(newSection);
            }

            // ⭐ USTAWIAMY nowy projekt jako aktualny
            _currentProject = project;
            _currentPdfSettings = project.PdfSettings;

            return project;
        }



        // ------------------------------
        //  LOAD PROJECT MODEL
        // ------------------------------

        public void LoadFromProjectModel(ProjectModel project, string tempFolder)
        {
            // 1) Najpierw przypisujemy cloned
            var cloned = project;

            // 2) Dopiero teraz możemy nadawać brakujące ID sekcjom
            foreach (var section in cloned.Sections)
            {
                if (string.IsNullOrWhiteSpace(section.Id))
                    section.Id = Guid.NewGuid().ToString();
            }

            // 3) Odtwarzanie powiązań sekcji w PDF Designerze
            foreach (var el in cloned.PdfSettings.Elements)
            {
                if (el is QuestionSectionBlockElement qsb && !string.IsNullOrWhiteSpace(qsb.SectionId))
                {
                    qsb.Section = cloned.Sections.FirstOrDefault(s => s.Id == qsb.SectionId);
                }
            }

            // 4) Przywracamy folder projektu
            cloned.ProjectFolder = _currentProject.ProjectFolder;

            // 5) Normalizacja ścieżek obrazów
            if (cloned.PdfSettings?.Elements != null)
            {
                foreach (var el in cloned.PdfSettings.Elements)
                {
                    if (el is ImageBlockElement img &&
                        !string.IsNullOrWhiteSpace(img.ImagePath))
                    {
                        string fileName = Path.GetFileName(img.ImagePath);
                        img.ImagePath = Path.Combine(tempFolder, "images", fileName);
                    }
                }
            }

            foreach (var section in cloned.Sections)
            {
                foreach (var q in section.Questions)
                {
                    if (!string.IsNullOrWhiteSpace(q.ImagePath))
                    {
                        string fileName = Path.GetFileName(q.ImagePath);
                        q.ImagePath = Path.Combine(tempFolder, "images", fileName);
                    }

                    foreach (var a in q.Answers)
                    {
                        if (!string.IsNullOrWhiteSpace(a.ImagePath))
                        {
                            string fileName = Path.GetFileName(a.ImagePath);
                            a.ImagePath = Path.Combine(tempFolder, "images", fileName);
                        }
                    }
                }
            }

            // 6) Podmieniamy aktualny projekt
            _currentProject = cloned;
            _currentPdfSettings = cloned.PdfSettings;

            CleanPdfSettings(_currentPdfSettings);

            // 7) Wczytujemy SEKCJE jako nowe obiekty
            Sections.Clear();

            foreach (var section in cloned.Sections)
            {
                var newSection = new QuestionSection
                {
                    Id = section.Id,                     // ⭐ MUSI BYĆ
                    Name = section.Name,
                    AllowShuffle = section.AllowShuffle,
                    ShuffleAnswers = section.ShuffleAnswers,
                    Questions = new ObservableCollection<TestQuestionModel>()
                };

                foreach (var q in section.Questions)
                {
                    var newQ = new TestQuestionModel
                    {
                        Section = newSection,
                        Type = q.Type,
                        Points = q.Points,
                        AnswersToDraw = q.AnswersToDraw,
                        TrueFalseAnswer = q.TrueFalseAnswer,
                        Text = q.Text,
                        ImagePath = q.ImagePath,
                        Answers = new ObservableCollection<AnswerOption>(),
                        MatchingLeft = new ObservableCollection<MatchingLeftItem>(),
                        MatchingRight = new ObservableCollection<MatchingRightItem>()
                    };

                    foreach (var a in q.Answers)
                        newQ.Answers.Add(new AnswerOption
                        {
                            Text = a.Text,
                            IsCorrect = a.IsCorrect,
                            ImagePath = a.ImagePath
                        });

                    foreach (var ml in q.MatchingLeft)
                        newQ.MatchingLeft.Add(new MatchingLeftItem
                        {
                            Text = ml.Text,
                            CorrectRightIndex = ml.CorrectRightIndex
                        });

                    foreach (var mr in q.MatchingRight)
                        newQ.MatchingRight.Add(new MatchingRightItem
                        {
                            Text = mr.Text
                        });

                    newSection.Questions.Add(newQ);
                }

                Sections.Add(newSection);
            }

            SelectedSection = Sections.FirstOrDefault();
            SelectedQuestion = null;

            RenumberQuestions();
        }

        private void CleanPdfSettings(PdfSettings settings)
        {
            if (settings == null)
                return;

            // 1) Variants — usuwamy duplikaty i puste wpisy
            if (settings.Variants != null)
            {
                settings.Variants = settings.Variants
                    .Where(v => !string.IsNullOrWhiteSpace(v))
                    .Distinct()
                    .Take(5) // A, B, C, D, E
                    .ToList();

                // Jeśli lista jest pusta — przywracamy domyślną
                if (settings.Variants.Count == 0)
                {
                    settings.Variants = new List<string> { "A", "B", "C", "D", "E" };
                }
            }


        }


        public void RebuildProjectModel()
        {
            if (_currentProject == null)
                return;

            // ⭐ ZAPAMIĘTUJEMY folder projektu
            string folder = _currentProject.ProjectFolder;

            _currentProject.Sections.Clear();

            foreach (var uiSection in Sections)
            {
                var newSection = new QuestionSection
                {
                    Id = uiSection.Id,   // ⭐ KLUCZOWE
                    Name = uiSection.Name,
                    AllowShuffle = uiSection.AllowShuffle,
                    ShuffleAnswers = uiSection.ShuffleAnswers,
                    Questions = new ObservableCollection<TestQuestionModel>()
                };

                foreach (var uiQ in uiSection.Questions)
                {
                    var newQ = new TestQuestionModel
                    {
                        Text = uiQ.Text,
                        ImagePath = uiQ.ImagePath,
                        Type = uiQ.Type,
                        Points = uiQ.Points,
                        AnswersToDraw = uiQ.AnswersToDraw,
                        TrueFalseAnswer = uiQ.TrueFalseAnswer,
                        Answers = new ObservableCollection<AnswerOption>(),
                        MatchingLeft = new ObservableCollection<MatchingLeftItem>(),
                        MatchingRight = new ObservableCollection<MatchingRightItem>()
                    };

                    foreach (var a in uiQ.Answers)
                    {
                        newQ.Answers.Add(new AnswerOption
                        {
                            Text = a.Text,
                            IsCorrect = a.IsCorrect,
                            ImagePath = a.ImagePath
                        });
                    }

                    foreach (var ml in uiQ.MatchingLeft)
                    {
                        newQ.MatchingLeft.Add(new MatchingLeftItem
                        {
                            Text = ml.Text,
                            CorrectRightIndex = ml.CorrectRightIndex
                        });
                    }

                    foreach (var mr in uiQ.MatchingRight)
                    {
                        newQ.MatchingRight.Add(new MatchingRightItem
                        {
                            Text = mr.Text
                        });
                    }

                    newSection.Questions.Add(newQ);
                }

                _currentProject.Sections.Add(newSection);
            }

            // ⭐ PRZYWRACAMY folder projektu
            _currentProject.ProjectFolder = folder;
        }





        // ------------------------------
        //  PDF DESIGNER
        // ------------------------------
        private void OpenPdfDesigner()
        {
            // 1) Bierzemy aktualny projekt i klonujemy go
            var baseProject = ProjectCloner.DeepClone(_currentProject);

            // 2) Tworzymy klon do PDF Designera
            var designerProject = ProjectCloner.DeepClone(baseProject);

            // 3) Otwieramy PDF Designer na klonie
            var vm = new PdfDesignerViewModel(designerProject, this, _currentProject.ProjectFolder);

            var window = new PdfDesignerView
            {
                DataContext = vm
            };

            window.ShowDialog();

            // 4) Po zamknięciu — PRZEJMUJEMY CAŁY PROJEKT
            _currentProject = ProjectCloner.DeepClone(designerProject);

            // 5) Odtwarzamy powiązania SectionId → Section
            foreach (var el in _currentProject.PdfSettings.Elements)
            {
                if (el is QuestionSectionBlockElement qsb && !string.IsNullOrWhiteSpace(qsb.SectionId))
                {
                    qsb.Section = _currentProject.Sections.FirstOrDefault(s => s.Id == qsb.SectionId);
                }
            }

            // 6) Odświeżamy UI generatora pytań
            Sections.Clear();
            foreach (var s in _currentProject.Sections)
                Sections.Add(s);

            OnPropertyChanged(nameof(Sections));
        }
    }
    }
