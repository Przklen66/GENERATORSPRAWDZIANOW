using Generator_sprawdzianów.Export;
using Generator_sprawdzianów.Models;
using System.Collections.ObjectModel;
using System.Windows;

namespace Generator_sprawdzianów.Views
{
    public partial class ImportSectionDialog : Window
    {
        public ImportSectionMode ImportMode { get; private set; }
        public QuestionSection SelectedSection { get; private set; }

        public ImportSectionDialog(ObservableCollection<QuestionSection> sections)
        {
            InitializeComponent();
            SectionCombo.ItemsSource = sections;
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (NewSectionRadio.IsChecked == true)
            {
                ImportMode = ImportSectionMode.NewSection;
            }
            else
            {
                ImportMode = ImportSectionMode.Merge;
                SelectedSection = SectionCombo.SelectedItem as QuestionSection;

                if (SelectedSection == null)
                {
                    MessageBox.Show("Wybierz sekcję do scalenia.", "Import sekcji",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
