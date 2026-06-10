using System.Windows.Input;

namespace Generator_sprawdzianów.ViewModels
{
    public class StartViewModel
    {
        public ICommand NewExamCommand { get; }

        public StartViewModel()
        {
            NewExamCommand = new RelayCommand(_ =>
            {
                // Pobieramy MainViewModel z DataContext okna
                var main = App.Current.MainWindow.DataContext as MainViewModel;

                // Przełączamy widok
                main?.NavigateToNewExam();
            });
        }
    }
}
