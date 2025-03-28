using Picky8.Models;
using Picky8.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using System.Windows.Ink;

namespace Picky8.Views
{

    public partial class AreaView : UserControl
    {

        public AreaView()
        {
            InitializeComponent();
            this.SizeChanged += AreaView_SizeChanged; // Register event handler for resizing

        }

        private void AreaView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // Get the new width and height of the UserControl (or canvas)
            double newWidth = e.NewSize.Width;
            double newHeight = e.NewSize.Height;

            // Update the TranslateTransform to keep the origin at the upper-right
            CanvasTranslateTransform.X = newWidth;  // Move to the right
            CanvasTranslateTransform.Y = 0;         // No vertical shift

            // Scale the polygons in the DataContext
            var vm = (SettingsViewModel)this.DataContext;
            vm.ScalePolygons(-newWidth, newHeight);
        }
    }
}
