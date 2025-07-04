using Picky8.ViewModels;
using Picky8.Views;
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
    public partial class LogListView : UserControl
    {

        public LogListViewModel logVM { get; set; }

        public LogListView(ProjectViewModel projectVM)
        {
            InitializeComponent();
            logVM = new LogListViewModel();
            this.DataContext = logVM;
        }

        private void Image_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Only handle double-clicks
            if (e.ClickCount == 2 && sender is Image img && img.Source is ImageSource imageSource)
            {
                var imageControl = new CameraView(imageSource);
                var ownerWindow = Window.GetWindow(this); // Get parent window

                double targetWidth = imageSource.Width;
                double targetHeight = imageSource.Height;

                var viewerWindow = new SecondaryWindow(null);
                //viewerWindow.Title = "Image Viewer";
                viewerWindow.SecondaryWindowTitle.Text = "Image Viewer";
                viewerWindow.Width = targetWidth;
                viewerWindow.Height = targetHeight + 34;  //TODO dynamically calculate the 'proper' height to consider title bar height
                viewerWindow.Owner = ownerWindow;
                viewerWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                viewerWindow.SecondaryLiveView.Children.Add(imageControl);

                viewerWindow.Show();
            }
        }
    }
}
