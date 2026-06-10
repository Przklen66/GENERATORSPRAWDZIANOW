using System.Windows;

namespace Generator_sprawdzianów.Views
{
    public partial class DeleteQuestionDialog : Window
    {
        public bool Confirmed { get; private set; }

        public DeleteQuestionDialog()
        {
            InitializeComponent();
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            Confirmed = true;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Confirmed = false;
            DialogResult = false;
        }
    }
}
