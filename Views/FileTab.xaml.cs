using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Controls;

namespace Picky8
{
    public partial class FileTab : UserControl
    {
        public FileTabViewModel ViewModel { get; }

        public FileTab()
        {
            this.InitializeComponent();
            ViewModel = new FileTabViewModel();
            this.DataContext = ViewModel;
        }
    }
}
