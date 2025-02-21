using Picky8.ViewModels;
using Picky8.Models;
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
    public partial class PickToolView : UserControl
    {
        PickToolViewModel pickToolVM { get; set; }

        public PickToolView(PickToolModel tM)
        {
            InitializeComponent();
            pickToolVM = new PickToolViewModel(tM);
            this.DataContext = pickToolVM;
        }
    }
}
