using Generator_sprawdzianów.ViewModels;
using System.Windows.Controls;

namespace Generator_sprawdzianów.Views
{
    public partial class ExamBuilderView : UserControl
    {
        public ExamBuilderView(ExamBuilderViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
        }
    }

}
