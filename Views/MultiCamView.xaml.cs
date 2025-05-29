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

namespace Picky8.Views
{
   
    public partial class MultiCamView : UserControl
    {
        public MultiCamView()
        {
            InitializeComponent();
            MachineModel machine = MachineModel.Instance;

            // Containers for up and down camera
            CameraView upCamView = new CameraView(machine.upCamera);
            CameraView downCamView = new CameraView(machine.downCamera);

            upCam.Content = upCamView;
            downCam.Content = downCamView;

            downCamView.cameraVM.ShowFocusControl = Visibility.Visible;
            upCamView.cameraVM.ShowContrastControl = Visibility.Visible;
            upCamView.cameraVM.ShowBrightnessControl = Visibility.Visible;
            upImageControl.Content = new CameraControl(upCamView.cameraVM);
            downImageControl.Content = new CameraControl(downCamView.cameraVM);

        }
    }
}
