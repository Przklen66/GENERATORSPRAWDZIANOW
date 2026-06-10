using Generator_sprawdzianów.Models;
using System.Windows;
using System.Windows.Input;

namespace Generator_sprawdzianów.ViewModels
{
    public class ExamBuilderViewModel
    {
        private readonly MainViewModel _main;

        public ExamModel Exam { get; }

        public ICommand BackCommand { get; }
        public ICommand StartCreatingCommand { get; }

        public ExamBuilderViewModel(MainViewModel main)
        {
            _main = main;
            Exam = new ExamModel();

            BackCommand = new RelayCommand(_ =>
            {
                _main.CurrentView = new Views.StartView();
            });

            StartCreatingCommand = new RelayCommand(_ =>
            {
                ExamMode mode = Exam.ExamType == "Pytania mieszane"
                    ? ExamMode.Mieszany
                    : ExamMode.Test;

                _main.NavigateToTestExamBuilder(mode);
            });
        }
    }

}
