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
using Picky8.ViewModels;

namespace Picky8.Views
{
    public partial class SettingsTab : UserControl
    {
        public SettingsViewModel SettingsVM { get; }
        
        public SettingsTab(SettingsViewModel _settingsVM)
        {
            InitializeComponent();
            SettingsVM = _settingsVM;
            this.DataContext = SettingsVM;
        }
    }
}
