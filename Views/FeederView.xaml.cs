using Picky8.ViewModels;
using Picky8.Views;
using Picky8;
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
using System.Windows.Shapes;
using Picky8.Models;

namespace Picky8.Views
{
    
    public partial class FeederView : UserControl
    {
        private FeederViewModel feederViewModel { get; set; }
        
        public FeederView(FeederModel feeder)
        {
            InitializeComponent();
            feederViewModel = new FeederViewModel(feeder);
            this.DataContext = feederViewModel;
        }
    }
}
