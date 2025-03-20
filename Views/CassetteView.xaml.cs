using Picky8.Models;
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
    public partial class CassetteView : UserControl
    {
        public CassetteModel Cassette { get; }
        public CassetteViewModel CassetteVM { get; } 

        public CassetteView(CassetteModel _cassette)
        {
            InitializeComponent();
            Cassette = _cassette;
            CassetteVM = new CassetteViewModel(_cassette);
            this.DataContext = CassetteVM;
        } 
    }
}
