using System.Windows;

namespace Generator_sprawdzianów.Views
{
    public partial class EditSectionNameDialog : Window
    {
        public string SectionName { get; private set; }

        public EditSectionNameDialog(string currentName)
        {
            InitializeComponent();
            NameBox.Text = currentName;
            NameBox.Focus();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            SectionName = NameBox.Text;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
