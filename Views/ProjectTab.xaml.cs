using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Controls;

namespace Picky8
{
    public partial class ProjectTab : UserControl
    {
        public ProjectTabViewModel ViewModel { get; }

        public ProjectTab()
        {
            this.InitializeComponent();
            ViewModel = new ProjectTabViewModel();
            this.DataContext = ViewModel;
        }
    }
}
