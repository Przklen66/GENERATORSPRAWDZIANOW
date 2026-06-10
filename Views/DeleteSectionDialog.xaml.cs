using System.Windows;

namespace Generator_sprawdzianów.Views
{
    public partial class DeleteSectionDialog : Window
    {
        public enum DeleteAction
        {
            Cancel,
            Delete,
            Archive
        }

        public DeleteAction Action { get; private set; } = DeleteAction.Cancel;

        public DeleteSectionDialog()
        {
            InitializeComponent();
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            Action = DeleteAction.Delete;
            DialogResult = true;
        }

        private void Archive_Click(object sender, RoutedEventArgs e)
        {
            Action = DeleteAction.Archive;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Action = DeleteAction.Cancel;
            DialogResult = false;
        }
    }
}
