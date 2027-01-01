using System;
using System.Collections.Generic;
using System.Diagnostics;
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
    public partial class SettingsView : UserControl
    {
        public SettingsModel Settings { get; set; }
        public SettingsViewModel SettingsVM { get; set; }

        public AreaView AreaCtrl;
        
        public SettingsView(SettingsModel _settings)
        {
            InitializeComponent();
            Settings = _settings;
            SettingsVM = new SettingsViewModel(_settings);
            SettingsVM.RefreshDevices();
            this.DataContext = SettingsVM;

            AreaCtrl = new AreaView();
            AreaCtrl.DataContext = SettingsVM;
            MainGrid.Children.Add(AreaCtrl);
        }
    }
}
