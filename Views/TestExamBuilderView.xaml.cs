using Generator_sprawdzianów.Models;
using Generator_sprawdzianów.ViewModels;
using System;
using System.IO;
using System.Windows;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;



namespace Generator_sprawdzianów.Views
{
    public partial class TestExamBuilderView : UserControl
    {
        public event Action? GoHomeRequested;

        public TestExamBuilderView()
        {
            InitializeComponent();

            // NOWY projekt → zawsze true
            var vm = new TestExamBuilderViewModel(CreateNewProjectFolder(), true);

            DataContext = vm;

            vm.GoHomeAction = () =>
            {
                if (vm.ConfirmExit())
                    GoHomeRequested?.Invoke();
            };


        }

        private string CreateNewProjectFolder()
        {
            string root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeneratorSprawdzianow",
                "Projects");

            Directory.CreateDirectory(root);

            string folder = Path.Combine(root, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            Directory.CreateDirectory(Path.Combine(folder, "images"));

            return folder;
        }

        private void TestExamBuilderView_Unloaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is TestExamBuilderViewModel vm)
            {
                // Jeśli użytkownik NIE potwierdzi wyjścia → anulujemy
                if (!vm.ConfirmExit())
                {
                    e.Handled = true;
                }
            }
        }

        public void SetMode(ExamMode mode)
        {
            if (DataContext is TestExamBuilderViewModel vm)
                vm.Mode = mode;
        }

        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (DataContext is not TestExamBuilderViewModel vm)
                return;

            switch (e.NewValue)
            {
                case QuestionSection section:
                    vm.SelectedSection = section;
                    vm.SelectedQuestion = null;
                    break;

                case TestQuestionModel question:
                    vm.SelectedQuestion = question;
                    vm.SelectedSection = question.Section;
                    break;
            }
        }
        private Point _dragStartPoint;

        private void TreeView_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStartPoint = e.GetPosition(null);
        }

        private void TreeView_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                var pos = e.GetPosition(null);
                if (Math.Abs(pos.X - _dragStartPoint.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(pos.Y - _dragStartPoint.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    if (QuestionsTree.SelectedItem is TestQuestionModel q)
                    {
                        DragDrop.DoDragDrop(QuestionsTree, q, DragDropEffects.Move);
                    }
                }
            }
        }

        private void TreeView_Drop(object sender, DragEventArgs e)
        {
            if (DataContext is not TestExamBuilderViewModel vm)
                return;

            if (e.Data.GetData(typeof(TestQuestionModel)) is not TestQuestionModel source)
                return;

            // 🔥 Zamiast SelectedItem — pobieramy element pod myszą
            var target = GetItemUnderMouse(QuestionsTree, e);

            if (target == null || source == target)
                return;

            var list = source.Section.Questions;

            int oldIndex = list.IndexOf(source);
            int newIndex = list.IndexOf(target);

            if (oldIndex == -1 || newIndex == -1)
                return;

            list.Move(oldIndex, newIndex);

            vm.RenumberQuestions();
        }

        private TestQuestionModel GetItemUnderMouse(TreeView tree, DragEventArgs e)
        {
            var point = e.GetPosition(tree);
            var element = tree.InputHitTest(point) as DependencyObject;

            while (element != null && element is not TreeViewItem)
                element = VisualTreeHelper.GetParent(element);

            if (element is TreeViewItem item)
                return item.DataContext as TestQuestionModel;

            return null;
        }


    }
}
