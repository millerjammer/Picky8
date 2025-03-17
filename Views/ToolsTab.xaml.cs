using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Picky8
{
    public partial class ToolsTab : UserControl
    {
        public ToolsTabViewModel ViewModel { get; set; }


        public ToolsTab()
        {
            this.InitializeComponent();
            ViewModel = new ToolsTabViewModel();
            this.DataContext = ViewModel;
            
        }
    }
}
