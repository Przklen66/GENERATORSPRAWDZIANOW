using System;
using System.Windows;
using System.Windows.Controls;
using Generator_sprawdzianów.ViewModels;

namespace Generator_sprawdzianów.Views
{
    public partial class StartView : UserControl
    {
        // Event wysyłany do MainViewModel
        public event Action? CreateTestRequested;

        public StartView()
        {
            InitializeComponent();
            DataContext = new StartViewModel();
        }

        // Obsługa kliknięcia przycisku "Nowy test"
        private void NewTestButton_Click(object sender, RoutedEventArgs e)
        {
            CreateTestRequested?.Invoke();
        }
        
        public event Action? LoadProjectRequested;

        private void LoadProjectButton_Click(object sender, RoutedEventArgs e)
        {
            LoadProjectRequested?.Invoke();
        }

    }
}
