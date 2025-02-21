using Picky8.ViewModels;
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

namespace Picky8.Views
{
    public partial class BoardView : UserControl
    {
        BoardViewModel boardViewModel { get; set; }
        ProjectViewModel projectViewModel { get; set; }

        public BoardView(ProjectViewModel projectVM)
        {
            InitializeComponent();
            projectViewModel = projectVM;
            //boardViewModel = new BoardViewModel();
            this.DataContext = projectViewModel;
        }
    }
}
