using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using OpenCvSharp;
using Picky8.Models;

namespace Picky8.ViewModels
{
    class PickToolViewModel : INotifyPropertyChanged
    {

        public MachineModel machine { get; set; }

        private PickToolModel pickTool;
        public PickToolModel PickTool
        {
            get { return pickTool; }
            set { pickTool = value; OnPropertyChanged(nameof(PickTool)); }
        }

        public PickToolViewModel(PickToolModel pickTool)
        {
            this.PickTool = pickTool;
            machine = MachineModel.Instance;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }


        public ICommand SetAsStorageLocationCommand { get { return new RelayCommand(SetAsStorageLocation); } }
        private void SetAsStorageLocation()
        {
            if (machine.SelectedPickTool != null)
            {
                machine.SelectedPickTool.ToolStorage.X = machine.Current.X;
                machine.SelectedPickTool.ToolStorage.Y = machine.Current.Y;
                machine.SelectedPickTool.ToolStorage.Z = Constants.TOOL_NOMINAL_Z_DRIVE_MM;
            }
        }

        public ICommand GoToStorageLocationCommand { get { return new RelayCommand(GoToStorageLocation); } }
        private void GoToStorageLocation()
        {
            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_SetPosition(machine.SelectedPickTool.ToolStorage.X, machine.SelectedPickTool.ToolStorage.Y, 0, 0, 0));
        }
               

        public ICommand CalibrateToolCommand { get { return new RelayCommand(CalibrateTool); } }
        private void CalibrateTool()
        {
            if (pickTool == null)
                return;
            machine.SelectedPickTool = pickTool;
            pickTool.EnsureCalibration();
            pickTool.CalibrateTool();
        }

        public ICommand StopCalibrationCommand { get { return new RelayCommand(StopCalibration); } }
        private void StopCalibration()
        {
            Picky8.Utilities.CalibrationTour.Stop();
        }

        public ICommand CaptureToolTipTemplateCommand { get { return new RelayCommand(CaptureToolTipTemplate); } }
        public void CaptureToolTipTemplate()
        {
            Mat mat = new Mat();
            Mat tip_mat = new Mat();
            Cv2.CopyTo(machine.upCamera.CaptureImage, mat);

            // Use SelectROI to interactively select a region
            try
            {
                OpenCvSharp.Rect roi = Cv2.SelectROI("Select ROI", mat);
                // Capture the selected ROI
                tip_mat = new Mat(machine.upCamera.ColorImage, roi);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ouch - Memory Exception: " + ex.ToString());
            }
                        
            if (string.IsNullOrWhiteSpace(pickTool.ToolCal.ToolTemplateFileName))
            {
                string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
                Directory.CreateDirectory(appDataPath);
                pickTool.ToolCal.ToolTemplateFileName = Path.Combine(appDataPath, "toolTemplate-" + DateTime.Now.ToString("MMddHHmmss") + ".png");
            }
            Cv2.ImWrite(pickTool.ToolCal.ToolTemplateFileName, tip_mat);
            pickTool.ToolCal.ToolTemplateImage = BitmapSource.Create(tip_mat.Width, tip_mat.Height, 96, 96, PixelFormats.Bgr24, null, tip_mat.Data, (int)(tip_mat.Step() * tip_mat.Height), (int)tip_mat.Step());
            string msg = string.Format("Part Template Saved Successfully.\n{0}", pickTool.ToolCal.ToolTemplateFileName);
        }
    }
}
