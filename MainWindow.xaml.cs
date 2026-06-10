using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Generator_sprawdzianów.ViewModels;
using Generator_sprawdzianów.Views;

namespace Generator_sprawdzianów
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            this.Closing += MainWindow_Closing;
        }

        private void MainWindow_Closing(object? sender, CancelEventArgs e)
        {
            // Content = ContentControl z XAML
            if (Content is ContentControl host &&
                host.Content is TestExamBuilderView view &&
                view.DataContext is TestExamBuilderViewModel vm)
            {
                if (!vm.ConfirmExit())
                {
                    e.Cancel = true; // blokujemy zamknięcie okna
                }
            }
        }
    }
}
