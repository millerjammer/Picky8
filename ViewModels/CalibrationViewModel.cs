using MS.WindowsAPICodePack.Internal;
using OpenCvSharp;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Controls;
using System.Windows.Input;


namespace Picky8
{
    public class CalibrationViewModel : INotifyPropertyChanged
    {
        public MachineModel machine { get; set; }
                                
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public CalibrationViewModel()
        {
            machine = MachineModel.Instance;
        }

        /*-----------------*/

        public ICommand SetCamToTargetCommand { get { return new RelayCommand(SetCamToTarget); } }
        private void SetCamToTarget()
        {
            machine.Cal.CamToTarget.X = machine.Current.X; machine.Cal.CamToTarget.Y = machine.Current.Y;
        }

        public ICommand GoToCamToTargetCommand { get { return new RelayCommand(GoToCamToTarget); } }
        private void GoToCamToTarget()
        {
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.CamToTarget.X, machine.Cal.CamToTarget.Y, 0, 0, 0));
        }

        public ICommand SetToolToTargetCommand { get { return new RelayCommand(SetToolToTarget); } }
        private void SetToolToTarget()
        {
            machine.Cal.ToolToTarget.X = machine.Current.X; machine.Cal.ToolToTarget.Y = machine.Current.Y; machine.Cal.ToolToTarget.Z = machine.Current.Z;
        }

        public ICommand GoToToolToTargetCommand { get { return new RelayCommand(GoToToolToTarget); } }
        private void GoToToolToTarget()
        {
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.ToolToTarget.X, machine.Cal.ToolToTarget.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            machine.Messages.Add(GCommand.Delay(2000));
            machine.Messages.Add(GCommand.G_SetZPosition(0));
        }

        public ICommand SetUpperZTargetCommand { get { return new RelayCommand(SetUpperZTarget); } }
        private void SetUpperZTarget()
        {
            machine.Cal.Target.UpperPad.X = machine.Current.X; machine.Cal.Target.UpperPad.Y = machine.Current.Y;
        }

        public ICommand GoToUpperZTargetCommand { get { return new RelayCommand(GoToUpperZTarget); } }
        private void GoToUpperZTarget()
        {
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.Target.UpperPad.X, machine.Cal.Target.UpperPad.Y, 0, 0, 0));
        }

        public ICommand SetLowerZTargetCommand { get { return new RelayCommand(SetLowerZTarget); } }
        private void SetLowerZTarget()
        {
            machine.Cal.Target.LowerPad.X = machine.Current.X; machine.Cal.Target.LowerPad.Y = machine.Current.Y;
        }

        public ICommand GoToLowerZTargetCommand { get { return new RelayCommand(GoToLowerZTarget); } }
        private void GoToLowerZTarget()
        {
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.Target.LowerPad.X, machine.Cal.Target.LowerPad.Y, 0, 0, 0));
        }

        public ICommand SetToolCameraAlignmentCommand { get { return new RelayCommand(SetToolCameraAlignment); } }
        private void SetToolCameraAlignment()
        {
            SetToolCameraOffset();
        }

        public ICommand GoToToolCameraAlignmentCommand { get { return new RelayCommand(GoToToolCameraAlignment); } }
        private void GoToToolCameraAlignment()
        {
            machine.upCamera.Settings = machine.Cal.upCamSettings.Clone();
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.ToolUpCamOrigin.X, machine.Cal.ToolUpCamOrigin.Y, 0, 0, 0));
        }


        public ICommand CalibrateUpperMMPerPixCommand { get { return new RelayCommand(CalibrateUpperMMPerPix); } }
        private void CalibrateUpperMMPerPix()
        {
            resetPreviewToggles();
            machine.Cal.Target.CalibrateMMPerPixelAtZ(true);
        }

        public ICommand CalibrateLowerMMPerPixCommand { get { return new RelayCommand(CalibrateLowerMMPerPix); } }
        private void CalibrateLowerMMPerPix()
        {
            resetPreviewToggles();
            machine.Cal.Target.CalibrateMMPerPixelAtZ(false);
        }

        public ICommand TestUpperMMPerPixCommand { get { return new RelayCommand(TestUpperMMPerPix); } }
        private void TestUpperMMPerPix()
        {
            machine.Cal.Target.TestMMPerPixelAtZ(true);
        }

        public ICommand TestLowerMMPerPixCommand { get { return new RelayCommand(TestLowerMMPerPix); } }
        private void TestLowerMMPerPix()
        {
            machine.Cal.Target.TestMMPerPixelAtZ(false);
        }

        public ICommand CalibrateMMPerStepCommand { get { return new RelayCommand(CalibrateMMPerStep); } }
        private void CalibrateMMPerStep()
        {
            machine.Cal.Target.CalibrateMMPerStep();
        }

        public ICommand TestUpCamMMPerPixCommand { get { return new RelayCommand(TestUpCamMMPerPix); } }
        private void TestUpCamMMPerPix()
        {
            //Initial Position, Lights on, Camera over target
            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_EnableCalIlluminator(true));
            machine.Messages.Add(GCommand.SetCamera(machine.Cal.upCamSettings, machine.upCamera));
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.CamToTarget.X, machine.Cal.CamToTarget.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());

            machine.Messages.Add(GCommand.Delay(2000));

            double x = machine.Cal.CamToTarget.X;
            double y = machine.Cal.CamToTarget.Y;
            // Get the tool offset for this part and apply
            var offset = machine.AttachedTool.GetToolTipOffsetAtR(0);
            x += offset.X;
            y += offset.Y;
            machine.Messages.Add(GCommand.G_SetPosition(x, y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            machine.Messages.Add(GCommand.Delay(2000));
            machine.Messages.Add(GCommand.G_SetZPosition(0));

        }

        public ICommand CalibrateUpCamMMPerPixCommand { get { return new RelayCommand(CalibrateUpCamMMPerPix); } }
        private void CalibrateUpCamMMPerPix()
        {
            int iterations = 3; // Number of iterations for template alignment
            Position3D center = new Position3D();
            Position3D offset_x = new Position3D();
            Position3D offset_y = new Position3D();
            double mm_x = (Constants.UPCAM_CAL_SQUARE_MM / 3);
            double mm_y = (Constants.UPCAM_CAL_SQUARE_MM / 3);

            // Load Template
            Mat template = Cv2.ImRead(machine.Cal.UpCamTemplateFileName, ImreadModes.Color);

            // Search Area 
            int width = (int)(Constants.CAMERA_FRAME_WIDTH / 2);
            int height = (int)(Constants.CAMERA_FRAME_HEIGHT / 2);
            int x = (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2);
            int y = (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2);
            OpenCvSharp.Rect search_roi = new OpenCvSharp.Rect(x, y, width, height);

            //Initial Position, Lights on, Probe down
            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_EnableCalIlluminator(true));
            machine.Messages.Add(GCommand.SetCamera(machine.Cal.upCamSettings, machine.upCamera));
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.ToolUpCamOrigin.X, machine.Cal.ToolUpCamOrigin.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            
            //Center on center of Template Location
            for (int i = 0; i < iterations; i++)
            {
                machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
                machine.Messages.Add(GCommand.FindTemplate(machine.upCamera, template, search_roi, center));
                machine.Messages.Add(GCommand.G_SetZPosition(machine.Cal.ToolUpCamOrigin.Z - 5));
                machine.Messages.Add(GCommand.G_FinishMoves());
                machine.Messages.Add(GCommand.SetPositionFromPixelOffset(center, 0.85));
                machine.Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
                machine.Messages.Add(GCommand.G_FinishMoves());
            }
            // Jog +X, touch the sheet, and record the tip image. This sample is the X scale.
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(false));
            machine.Messages.Add(GCommand.G_SetPosition(mm_x, 0, 0, 0, 0));
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(true));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.FindTemplate(machine.upCamera, template, search_roi, offset_x));
            machine.Messages.Add(GCommand.G_SetZPosition(machine.Cal.ToolUpCamOrigin.Z - 5));
            machine.Messages.Add(GCommand.G_FinishMoves());
            // Return to center, jog +Y, touch the sheet, and record the tip image. This sample is the Y scale.
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(false));
            machine.Messages.Add(GCommand.G_SetPosition(-mm_x, mm_y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(true));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.FindTemplate(machine.upCamera, template, search_roi, offset_y));
            machine.Messages.Add(GCommand.G_SetZPosition(0));
            machine.Messages.Add(GCommand.CalculateMMPerPix(center, mm_x, offset_x, mm_y, offset_y, machine.Cal.MMPerPixUpCam));
        }

        public ICommand TestMMPerStepCommand { get { return new RelayCommand(TestMMPerStep); } }
        private void TestMMPerStep()
        {
            Position3D grid = machine.Cal.Target.GridOrigin;
            machine.Messages.Add(GCommand.SetCamera(machine.Cal.Target.gridSettings, machine.downCamera));
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(true));
            // For the x = 0, y = 0 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X, grid.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            // For the x = 0, y = 1 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X, grid.Y + grid.Height, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            //For the x = 1, y = 1 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X + grid.Width, grid.Y + grid.Height, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            //For the x = 1, y = 0 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X + grid.Width, grid.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            // Back to Start
            machine.Messages.Add(GCommand.G_SetPosition(grid.X, grid.Y, 0, 0, 0));
        }

        public ICommand CalibrateZProbeCommand { get { return new RelayCommand(CalibrateZProbe); } }
        private void CalibrateZProbe()
        {
            machine.Messages.Add(GCommand.G_GetStepsPerUnit());
            // Upper
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.Target.UpperPad.X, machine.Cal.Target.UpperPad.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            GCommand.QueueCaptureZProbe(machine.Cal.Target.UpperPad);
            machine.Messages.Add(GCommand.G_SetZPosition(0));
            // Lower
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.Target.LowerPad.X, machine.Cal.Target.LowerPad.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            GCommand.QueueCaptureZProbe(machine.Cal.Target.LowerPad);
            machine.Messages.Add(GCommand.G_SetZPosition(0));
            // Update
            machine.Messages.Add(GCommand.CalculateZStepsPerMM());
        }

        private void resetPreviewToggles()
        {
            machine.Cal.IsPreviewLowerTargetActive = false;
            machine.Cal.IsPreviewUpperTargetActive = false;
            machine.Cal.IsPreviewGridActive = false;
        }

        private void SetToolCameraOffset()
        {
            // Save position
            machine.Cal.ToolUpCamOrigin = new Position3D { X = machine.Current.X, Y = machine.Current.Y, Z = machine.Current.Z };
            // Save upCamera settings
            machine.Cal.upCamSettings = machine.upCamera.Settings.Clone();
            // Save template
            int width = (Constants.CAMERA_FRAME_WIDTH / 6);
            int height = (Constants.CAMERA_FRAME_HEIGHT / 6);
            int x = (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2);
            int y = (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2);

            OpenCvSharp.Rect roi = new OpenCvSharp.Rect(x, y, width, height);

            // Write Part template to file
            DateTime now = DateTime.Now;
            string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
            Directory.CreateDirectory(appDataPath); // Ensures the folder exists

            machine.Cal.UpCamTemplateFileName = appDataPath + "\\calTemplate-" + now.ToString("MMddHHmmss") + ".png";
            Cv2.ImWrite(machine.Cal.UpCamTemplateFileName, new Mat(machine.upCamera.ColorImage, roi));
            while (File.Open(machine.Cal.UpCamTemplateFileName, FileMode.Open, FileAccess.Read, FileShare.Read) == null) { }
            Debug.WriteLine("Set Cal Target Template: " + machine.Cal.UpCamTemplateFileName);
        }
    }
}
