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
    /// <summary>
    /// Interaction logic for CamerasTab.xaml
    /// </summary>
    public partial class CamerasView : UserControl
    {
        public CamerasView()
        {
            InitializeComponent();
            MachineModel machine = MachineModel.Instance;

            CameraView upCamView = new CameraView(machine.upCamera);
            CameraView downCamView = new CameraView(machine.downCamera);

            upCam.Content = upCamView;
            downCam.Content = downCamView;

            upImageControl.Content = new ImageTab(upCamView.cameraVM);
            downImageControl.Content = new ImageTab(downCamView.cameraVM);

        }
    }
}
