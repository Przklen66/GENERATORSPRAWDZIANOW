using Generator_sprawdzianów.Models;
using Generator_sprawdzianów.Views;
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using Generator_sprawdzianów.Services;

namespace Generator_sprawdzianów.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {

        private object? _currentView;
        public object? CurrentView
        {
            get => _currentView;
            set
            {
                _currentView = value;
                OnPropertyChanged();
            }
        }

        public ExamModel CurrentExam { get; set; }

        public MainViewModel()
        {
            CurrentExam = new ExamModel();
            LoadStartView();
        }

        // ------------------------------
        //  START VIEW
        // ------------------------------

        private void LoadStartView()
        {
            var start = new StartView();

            // Start nowy projekt
            start.CreateTestRequested += () =>
            {
                NavigateToTestExamBuilder(ExamMode.Test);
            };

            // ⭐ NOWE — wczytywanie projektu
            start.LoadProjectRequested += () =>
            {
                LoadProject();
            };

            CurrentView = start;
        }

        // ------------------------------
        //  TEST EXAM BUILDER
        // ------------------------------

        public void NavigateToTestExamBuilder(ExamMode mode)
        {
            var view = new TestExamBuilderView();
            view.SetMode(mode);

            // Powrót do ekranu startowego
            view.GoHomeRequested += () =>
            {
                LoadStartView();
            };

            CurrentView = view;
        }

        // ------------------------------
        //  WCZYTYWANIE PROJEKTU
        // ------------------------------

        private void LoadProject()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog();
            dialog.Filter = "Plik projektu (*.gsproj)|*.gsproj";

            if (dialog.ShowDialog() != true)
                return;

            string tempFolder = Path.Combine(
                Path.GetTempPath(),
                "gsproj_load_" + Guid.NewGuid().ToString("N")
            );

            Directory.CreateDirectory(tempFolder);

            try
            {
                // 1. Rozpakowanie ZIP
                System.IO.Compression.ZipFile.ExtractToDirectory(dialog.FileName, tempFolder);


                // 2. Odczyt JSON
                string jsonPath = Path.Combine(tempFolder, "project.json");
                if (!File.Exists(jsonPath))
                {
                    System.Windows.MessageBox.Show("Nieprawidłowy plik projektu.");
                    return;
                }

                string json = File.ReadAllText(jsonPath);

                var settings = new Newtonsoft.Json.JsonSerializerSettings
                {
                    TypeNameHandling = Newtonsoft.Json.TypeNameHandling.All
                };

                ProjectModel? project = null;

                try
                {
                    // Próba wczytania nowego formatu
                    project = Newtonsoft.Json.JsonConvert.DeserializeObject<ProjectModel>(json, settings);

                    // ⭐ KLUCZOWE — ustawiamy folder projektu
                    project.ProjectFolder = tempFolder;
                }
                catch
                {
                    // ⭐ Tryb kompatybilności — wczytujemy stary format bez typów
                    var fallbackSettings = new Newtonsoft.Json.JsonSerializerSettings
                    {
                        TypeNameHandling = Newtonsoft.Json.TypeNameHandling.None
                    };

                    dynamic old = Newtonsoft.Json.JsonConvert.DeserializeObject(json, fallbackSettings);

                    project = ProjectUpgradeHelper.UpgradeOldProject(old);

                    // ⭐ KLUCZOWE — ustawiamy folder projektu
                    project.ProjectFolder = tempFolder;
                }


                if (project == null)
                {
                    System.Windows.MessageBox.Show("Nie udało się wczytać projektu.");
                    return;
                }


                if (project == null)
                {
                    System.Windows.MessageBox.Show("Nie udało się wczytać projektu.");
                    return;
                }

                // ⭐ KROK 2 — ustawiamy ParentQuestion dla wszystkich odpowiedzi
                foreach (var section in project.Sections)
                {
                    foreach (var q in section.Questions)
                    {
                        foreach (var a in q.Answers)
                            a.ParentQuestion = q;
                    }
                }


                // 3. Przejście do edytora i wczytanie danych
                NavigateToTestExamBuilder(project.Mode);

                if (CurrentView is TestExamBuilderView view &&
                    view.DataContext is TestExamBuilderViewModel vm)
                {
                    vm.LoadFromProjectModel(project, tempFolder);

                    // ⭐ KLUCZOWE — ustawiamy ścieżkę projektu
                    vm.SetCurrentProjectPath(dialog.FileName);


                }

            }
            finally
            {
                // 4. Sprzątanie

            }
        }

        // ------------------------------
        //  EXAM BUILDER (stary edytor)
        // ------------------------------

        public void NavigateToExamBuilder()
        {
            CurrentView = new ExamBuilderView(new ExamBuilderViewModel(this));
        }

        public void NavigateToNewExam()
        {
            NavigateToExamBuilder();
        }

        // ------------------------------
        //  INotifyPropertyChanged
        // ------------------------------

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
