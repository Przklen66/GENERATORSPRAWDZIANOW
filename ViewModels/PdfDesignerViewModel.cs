using Generator_sprawdzianów.Models;
using Generator_sprawdzianów.Services;
using Microsoft.Win32;
using PdfSharp.Pdf.IO;
using QuestPDF.Fluent;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using PdfiumViewer;

namespace Generator_sprawdzianów.ViewModels
{
    public class PdfDesignerViewModel : INotifyPropertyChanged
    {
        private readonly TestExamBuilderViewModel _parent;

        public PdfDesignerViewModel(ProjectModel project, TestExamBuilderViewModel parent)
        {
            Project = project;
            _parent = parent;

            InitializeCommands();
            HookElementEvents();
            RecalculateEstimatedPages();
        }


        public ProjectModel Project { get; private set; }


        // ⭐ NOWE — liczba stron jednego wariantu
        private int _estimatedPagesPerVariant;
        public int EstimatedPagesPerVariant
        {
            get => _estimatedPagesPerVariant;
            set
            {
                _estimatedPagesPerVariant = value;
                OnPropertyChanged();
            }
        }

        public PdfDesignerViewModel(ProjectModel project)
        {
            Project = project;

            if (Project.PdfSettings.Elements.Count == 0)
            {
                Project.PdfSettings.Elements.Add(new TaskContentElement());
            }

            InitializeCommands();
            HookElementEvents();
            RecalculateEstimatedPages();
        }


        public PdfDesignerViewModel(ProjectModel project, string projectPath)
        {
            Project = project;
            CurrentProjectPath = projectPath;
            PdfSettings = project.PdfSettings;

            InitializeCommands();
            HookElementEvents();
            RecalculateEstimatedPages();
        }

        private readonly string _projectFolder;

        public PdfDesignerViewModel(ProjectModel project, TestExamBuilderViewModel parent, string projectFolder)
        {
            Project = project;
            _parent = parent;
            _projectFolder = projectFolder;

            InitializeCommands();
            HookElementEvents();
            RecalculateEstimatedPages();
        }


        private void InitializeCommands()
        {
            AddTaskContentCommand = new RelayCommand(_ => AddTaskContent());
            AddSectionElementCommand = new RelayCommand(_ => AddSectionElement());
            AddTextElementCommand = new RelayCommand(_ => AddTextElement());
            AddImageElementCommand = new RelayCommand(_ => AddImageElement());
            AddOpenTaskMarkerCommand = new RelayCommand(_ => AddOpenTaskMarker());
            MoveElementUpCommand = new RelayCommand(_ => MoveElementUp(), _ => CanMoveUp());
            MoveElementDownCommand = new RelayCommand(_ => MoveElementDown(), _ => CanMoveDown());
            DeleteElementCommand = new RelayCommand(_ => DeleteElement(), _ => SelectedElement != null);
            SelectImageCommand = new RelayCommand(_ => SelectImage());
            SaveProjectCommand = new RelayCommand(_ => SaveProject());
            GeneratePdfCommand = new RelayCommand(_ => GeneratePdf());
            AddSeparatorElementCommand = new RelayCommand(_ => AddSeparatorElement());
            UpdatePageCountCommand = new RelayCommand(_ => RecalculateEstimatedPages());
            AddSubpointsTaskCommand = new RelayCommand(_ => AddSubpointsTask());
            AddSubpointCommand = new RelayCommand(_ => AddSubpoint());
            RemoveSubpointCommand = new RelayCommand(_ => RemoveSubpoint());
            SaveFromDesignerCommand = new RelayCommand(_ => SaveFromDesigner());
            SaveAsFromDesignerCommand = new RelayCommand(_ => SaveAsFromDesigner());
        }



        // ------------------------------
        //  DODAWANIE STRONY PDF
        // ------------------------------

        private int GetPdfPageCount(byte[] pdfBytes)
        {
            using var stream = new MemoryStream(pdfBytes);
            using var doc = PdfDocument.Load(stream);
            return doc.PageCount;
        }

        private void InsertPdf()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Pliki PDF (*.pdf)|*.pdf"
            };

            if (dialog.ShowDialog() != true)
                return;

            // Wczytujemy PDF jako byte[]
            var bytes = File.ReadAllBytes(dialog.FileName);

            // Liczymy strony
            var pageCount = GetPdfPageCount(bytes);

            // Dodajemy każdą stronę jako osobny element
            for (int i = 1; i <= pageCount; i++)
            {
                var element = new PdfExternalPageElement
                {
                    PdfBytes = bytes,
                    PageNumber = i,
                    OriginalFileName = Path.GetFileName(dialog.FileName)
                };

                Project.PdfSettings.Elements.Add(element);
            }
        }


        // ------------------------------
        //  SELECTED ELEMENT
        // ------------------------------

        private PdfElement? _selectedElement;
        public PdfElement? SelectedElement
        {
            get => _selectedElement;
            set
            {
                if (_selectedElement != null)
                    _selectedElement.PropertyChanged -= OnElementChanged;

                _selectedElement = value;
                OnPropertyChanged();

                if (_selectedElement != null)
                    _selectedElement.PropertyChanged += OnElementChanged;


            }
        }

        // ------------------------------
        //  COMMANDS
        // ------------------------------

        public ICommand AddTaskContentCommand { get; private set; }
        public ICommand AddSectionElementCommand { get; private set; }
        public ICommand AddTextElementCommand { get; private set; }
        public ICommand AddImageElementCommand { get; private set; }
        public ICommand AddOpenTaskMarkerCommand { get; private set; }
        public ICommand MoveElementUpCommand { get; private set; }
        public ICommand MoveElementDownCommand { get; private set; }
        public ICommand DeleteElementCommand { get; private set; }
        public ICommand SelectImageCommand { get; private set; }
        public ICommand SaveProjectCommand { get; private set; }
        public ICommand GeneratePdfCommand { get; private set; }
        public ICommand AddSeparatorElementCommand { get; private set; }
        public ICommand UpdatePageCountCommand { get; private set; }
        public ICommand AddSubpointsTaskCommand { get; private set; }
        public ICommand AddSubpointCommand { get; private set; }
        public ICommand RemoveSubpointCommand { get; private set; }
        public ICommand InsertPdfCommand => new RelayCommand(_ => InsertPdf());
        public string? CurrentProjectPath { get; private set; }
        public PdfSettings PdfSettings { get; private set; }
        public ICommand SaveCommand => _parent.SaveCommand;
        public ICommand SaveAsCommand => _parent.SaveAsCommand;
        public ICommand SaveFromDesignerCommand { get; private set; }
        public ICommand SaveAsFromDesignerCommand { get; private set; }


        public System.Collections.Generic.List<QuestionSection> AvailableSections => Project.Sections;

        // ------------------------------
        //  EVENTY ELEMENTÓW PDF
        // ------------------------------

        private void SaveFromDesigner()
        {
            _parent.ApplyPdfDesignerResult(Project);   // przepisujemy projekt do rodzica
            _parent.SaveCommand.Execute(null);        // uruchamiamy normalny Save
        }

        private void SaveAsFromDesigner()
        {
            _parent.ApplyPdfDesignerResult(Project);   // przepisujemy projekt do rodzica
            _parent.SaveAsCommand.Execute(null);      // uruchamiamy normalny Save As
        }


        private void AddSeparatorElement()
        {
            var el = new SeparatorElement();
            Project.PdfSettings.Elements.Add(el);
            SelectedElement = el;
        }

        private void AddSubpointsTask()
        {
            var el = new SubpointsTaskElement
            {
                Subpoints = new ObservableCollection<Subpoint>
        {
            new Subpoint { Text = "" },
            new Subpoint { Text = "" }
        },
                SubpointsToUse = 2,
                ShuffleSubpoints = false
            };

            Project.PdfSettings.Elements.Add(el);
            SelectedElement = el;
        }

        private void AddSubpoint()
        {
            if (SelectedElement is SubpointsTaskElement el)
                el.Subpoints.Add(new Subpoint { Text = "" });
        }

        private void RemoveSubpoint()
        {
            if (SelectedElement is SubpointsTaskElement el && el.Subpoints.Count > 0)
                el.Subpoints.RemoveAt(el.Subpoints.Count - 1);
        }


        private void HookElementEvents()
        {
            Project.PdfSettings.Elements.CollectionChanged += Elements_CollectionChanged;

            foreach (var el in Project.PdfSettings.Elements)
                el.PropertyChanged += OnElementChanged;
        }

        private void Elements_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
                foreach (PdfElement el in e.NewItems)
                    el.PropertyChanged += OnElementChanged;

            if (e.OldItems != null)
                foreach (PdfElement el in e.OldItems)
                    el.PropertyChanged -= OnElementChanged;


        }

        private void OnElementChanged(object? sender, PropertyChangedEventArgs e)
        {

        }

        // ------------------------------
        //  LICZENIE STRON PDF
        // ------------------------------

        private void RecalculateEstimatedPages()
        {
            try
            {
                var generator = new VariantGenerator();
                var variants = generator.GenerateAllVariants(Project);

                var firstVariant = variants.First();

                // Tworzymy listę tylko z jednym wariantem
                var singleVariantList = new System.Collections.Generic.List<GeneratedVariant>
        {
            firstVariant
        };

                // Używamy AllVariantsDocument, bo implementuje IDocument
                byte[] pdfBytes = Document.Create(document =>
                {
                    document.Page(page =>
                    {
                        page.Margin(40);

                        page.Content()
                            .DefaultTextStyle(x => x
                                .FontFamily("Inter")
                                .FontSize(Project.PdfSettings.FontSize))
                            .Component(new SingleVariantDocument(Project, firstVariant, Guid.NewGuid()));

                    });
                }).GeneratePdf();





                using var ms = new MemoryStream(pdfBytes);
                var pdf = PdfReader.Open(ms, PdfDocumentOpenMode.ReadOnly);

                EstimatedPagesPerVariant = pdf.PageCount;
            }
            catch
            {
                EstimatedPagesPerVariant = 0;
            }
        }


        // ------------------------------
        //  METHODS — ADD ELEMENTS
        // ------------------------------

        private void SaveProject()
        {
            // ⭐ USTAWIAMY FOLDER PROJEKTU
            //Project.ProjectFolder = Path.GetDirectoryName(CurrentProjectPath);
            ProjectSaver.SaveToPath(Project, CurrentProjectPath);
        }

        public void ReloadProject(ProjectModel newProject)
        {
            Project = newProject;

            // odświeżenie eventów
            HookElementEvents();

            // przeliczenie stron
            RecalculateEstimatedPages();

            OnPropertyChanged(nameof(Project));
        }

        private void SelectImage()
        {
            if (SelectedElement is not ImageBlockElement img)
                return;

            var dialog = new OpenFileDialog();
            dialog.Filter = "Pliki graficzne|*.png;*.jpg;*.jpeg;*.bmp;*.gif";

            if (dialog.ShowDialog() != true)
                return;

            string sourcePath = dialog.FileName;

            // ⭐ Normalizacja do TEMP
            string safeTempPath = ImageNormalizer.NormalizeImage(sourcePath);

            // ⭐ Zapisujemy TYLKO ścieżkę do pliku tymczasowego
            img.ImagePath = safeTempPath;

            RecalculateEstimatedPages();
        }


        private string GetUniqueFilePath(string path)
        {
            if (!File.Exists(path))
                return path;

            string dir = Path.GetDirectoryName(path);
            string name = Path.GetFileNameWithoutExtension(path);
            string ext = Path.GetExtension(path);

            int counter = 1;
            string newPath;

            do
            {
                newPath = Path.Combine(dir, $"{name}_{counter}{ext}");
                counter++;
            }
            while (File.Exists(newPath));

            return newPath;
        }


        private void AddTaskContent()
        {
            var el = new TaskContentElement
            {
                TaskNumber = 1,
                Content = ""
            };

            Project.PdfSettings.Elements.Add(el);
            SelectedElement = el;
        }

        private void AddSectionElement()
        {
            if (Project.Sections.Count == 0)
                return;

            var first = Project.Sections[0];

            var el = new QuestionSectionBlockElement
            {
                Section = first,
                QuestionCount = 1,
                AnswersLimit = 4,
                AllowReorder = true,
                ShuffleAnswers = false
            };

            Project.PdfSettings.Elements.Add(el);
            SelectedElement = el;
        }

        private void AddTextElement()
        {
            var el = new TextBlockElement
            {
                Text = "Nowy tekst"
            };

            Project.PdfSettings.Elements.Add(el);
            SelectedElement = el;
        }

        private void AddImageElement()
        {
            var el = new ImageBlockElement
            {
                ImagePath = ""
            };

            Project.PdfSettings.Elements.Add(el);
            SelectedElement = el;
        }

        private void AddOpenTaskMarker()
        {
            int next = Project.PdfSettings.Elements
                .OfType<OpenTaskMarkerElement>()
                .Select(e => e.EvalbeeNumber)
                .DefaultIfEmpty(0)
                .Max() + 1;

            var el = new OpenTaskMarkerElement
            {
                EvalbeeNumber = next
            };

            Project.PdfSettings.Elements.Add(el);
            SelectedElement = el;
        }

        private bool CanMoveUp()
        {
            if (SelectedElement == null) return false;
            int index = Project.PdfSettings.Elements.IndexOf(SelectedElement);
            return index > 0;
        }

        private bool CanMoveDown()
        {
            if (SelectedElement == null) return false;
            int index = Project.PdfSettings.Elements.IndexOf(SelectedElement);
            return index < Project.PdfSettings.Elements.Count - 1;
        }

        private void MoveElementUp()
        {
            if (SelectedElement == null) return;

            var list = Project.PdfSettings.Elements;
            int index = list.IndexOf(SelectedElement);
            if (index <= 0) return;

            var item = list[index];
            list.RemoveAt(index);
            list.Insert(index - 1, item);

            OnPropertyChanged(nameof(Project));
            RecalculateEstimatedPages();
        }

        private void MoveElementDown()
        {
            if (SelectedElement == null) return;

            var list = Project.PdfSettings.Elements;
            int index = list.IndexOf(SelectedElement);
            if (index >= list.Count - 1) return;

            var item = list[index];
            list.RemoveAt(index);
            list.Insert(index + 1, item);

            OnPropertyChanged(nameof(Project));
            RecalculateEstimatedPages();
        }

        private void DeleteElement()
        {
            if (SelectedElement == null) return;

            Project.PdfSettings.Elements.Remove(SelectedElement);
            SelectedElement = null;

            RecalculateEstimatedPages();
        }

        private void GeneratePdf()
        {

            try
            {
                var dialog = new SaveFileDialog
                {
                    Filter = "Plik PDF (*.pdf)|*.pdf",
                    Title = "Zapisz wygenerowany PDF",
                    FileName = "test_warianty_A-E.pdf"
                };

                if (dialog.ShowDialog() != true)
                    return;

                string pdfPath = dialog.FileName;

                string folder = Path.GetDirectoryName(pdfPath);
                string name = Path.GetFileNameWithoutExtension(pdfPath);
                string csvPath = Path.Combine(folder, name + ".csv");

                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);
                // DEBUG: podejrzyj layout
                var elements = Project.PdfSettings.Elements;
                var sectionBlocks = elements.OfType<QuestionSectionBlockElement>().ToList();
                var taskBlocks = elements.OfType<TaskContentElement>().ToList();

                System.Diagnostics.Debug.WriteLine(
                    $"ELEMENTS: {elements.Count}, " +
                    $"SECTION BLOCKS: {sectionBlocks.Count}, " +
                    $"TASK BLOCKS: {taskBlocks.Count}");

                var generator = new VariantGenerator();
                var variants = generator.GenerateAllVariants(Project); ;

                PdfExporter.Export(Project, variants, pdfPath);

                try
                {
                    EvalBeeExporter.ExportCsv(Project, variants, csvPath);
                }
                catch (Exception exCsv)
                {
                    MessageBox.Show(
                        $"PDF został wygenerowany poprawnie, ale nie udało się zapisać klucza EvalBee.\n\n" +
                        $"Ścieżka: {csvPath}\n\n" +
                        $"Szczegóły błędu:\n{exCsv.Message}",
                        "Błąd zapisu CSV",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                    return;
                }

                MessageBox.Show(
                    $"Wygenerowano PDF i klucz EvalBee:\n\n{pdfPath}\n{csvPath}",
                    "Sukces",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Wystąpił nieoczekiwany błąd podczas generowania PDF.\n\n" +
                    $"Szczegóły:\n{ex.Message}",
                    "Błąd",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        // ------------------------------
        //  INotifyPropertyChanged
        // ------------------------------

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
