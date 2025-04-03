using OpenCvSharp;
using System;
using System.ComponentModel;
using System.Windows.Input;
using System.IO;
using System.Diagnostics;
using System.Reflection.PortableExecutable;
using Picky8.Dialogs;
using Picky8.ViewModels;
using System.Windows;
using System.Xml.Linq;


namespace Picky8.Models
{
    public class FeederModel : INotifyPropertyChanged
    {
        /* Calibration GridOrigin Size and Location of 1st */
        public static double FEEDER_DEFAULT_WIDTH_MM = 12.5;
        public static double FEEDER_DEFAULT_PART_OFFSET = 3.5;
        public static double FEEDER_DEFAULT_INTERVAL_MM = 5;
        public static double MACHINE_DRIVELINE_TO_FEEDER_DRIVE_YOFFSET_MM = 0;
        public static double FEEDER_ORIGIN_TO_DRIVE_XOFFSET_MM = 0;
        public static double PICK_TERMINAL_TRAVEL = 3.0;
        public static double PICK_CHANNEL_HEIGHT = 40;
        public static double DRIVE_APPROACH_FEED_FACTOR = 0.25;
        /* The motor controller runs the motor for a specific time as it doesn't
         * have feedback.  So, adjust this so that when advance is called you get 
         * something close */
        public static double DISTANCE_TO_TRAVEL_TIME = 13;


        private string name;
        public string Name
        {
            get { return name; }
            set { name = value; OnPropertyChanged(nameof(Name)); }
        }
                
        private PartModel part;
        public PartModel Part
        {
            get { return part; }
            set { part = value; OnPropertyChanged(nameof(Part)); }
        }

        private double tapeInterval = FEEDER_DEFAULT_INTERVAL_MM;
        public double TapeInterval
        {
            get { return tapeInterval; }
            set { tapeInterval = value; OnPropertyChanged(nameof(TapeInterval)); }
        }

        private double width = FEEDER_DEFAULT_WIDTH_MM;
        public double Width
        {
            get { return width; }
            set { width = value; OnPropertyChanged(nameof(Width)); }
        }

        private double tapeWidth = FEEDER_DEFAULT_WIDTH_MM;
        public double TapeWidth
        {
            get { return tapeWidth; }
            set { tapeWidth = value; OnPropertyChanged(nameof(TapeWidth)); }
        }

        private double tapeCapacity;
        public double TapeCapacity
        {
            get { return tapeCapacity; }
            set { tapeCapacity = value; OnPropertyChanged(nameof(TapeCapacity)); }
        }

        private double partOffset = FEEDER_DEFAULT_PART_OFFSET;
        public double PartOffset
        {
            get { return partOffset; }
            set { partOffset = value; OnPropertyChanged(nameof(PartOffset)); }
        }
               
        private Position3D nextPartOpticalLocation = new Position3D(0, 0, 0);
        public Position3D NextPartOpticalLocation
        {
            get { return nextPartOpticalLocation; }
            set { if (nextPartOpticalLocation != value) { nextPartOpticalLocation = value; updatePartPickLocation(); OnPropertyChanged(nameof(NextPartOpticalLocation)); } }
        }

        public Position3D nextPartPickLocation = new Position3D(0, 0);
        public Position3D NextPartPickLocation
        {
            get { return nextPartPickLocation; }
            set { nextPartOpticalLocation = value; OnPropertyChanged(nameof(NextPartPickLocation)); }
        }

        private Position3D origin = new Position3D(0, 0, 0);
        public Position3D Origin
        {
            get { return origin; }
            set { origin = value; OnPropertyChanged(nameof(Origin)); }
        }

        private string qrCode;
        public string QRCode
        {
            get { return qrCode; }
            set { qrCode = value; OnPropertyChanged(nameof(QRCode)); }
        }

        public Point2d QRLocation { get; set; }

        /* Drive offset.Y is in reference to Machine.DriveLineY */
        private Position3D driveOffset = new Position3D(0, 0);
        public Position3D DriveOffset
        {
            get { return driveOffset; }
            set { driveOffset = value; OnPropertyChanged(nameof(DriveOffset)); }
        }


        private PickToolModel pickTool;
        public PickToolModel PickTool
        {
            get { return pickTool; }
            set { pickTool = value; OnPropertyChanged(nameof(PickTool)); }
        }

        private CameraSettings captureSettings = new CameraSettings();
        public CameraSettings CaptureSettings
        {
            get { return captureSettings; }
            set { captureSettings = value; OnPropertyChanged(nameof(captureSettings)); }
        }

        public FeederModel()
        {
            part = new PartModel();
        }

        public FeederModel(PartModel _part)
        {
            part = _part;
        }

        public void Rename()
        {
            var dialog = new EditDialog();
            dialog.DataContext = new DialogViewModel
            {
                Title = "Rename Feeder",
                BodyMessage = "Enter a new name for the feeder:",
                InputText = Name,
                Button1Text = "OK",
                Button2Text = "Cancel",
                Button1Command = new RelayCommand(() => dialog.DialogResult = true),
                Button2Command = new RelayCommand(() => dialog.DialogResult = false),

            };
            dialog.Owner = Application.Current.Windows.OfType<System.Windows.Window>().SingleOrDefault(w => w.IsActive);
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;

            if (dialog.ShowDialog() == true)
            {
                if (dialog.DataContext is DialogViewModel vm)
                {
                    Name = vm.InputText;
                }
            }
        }

        public Position3D GetPickROI()
        {
            /*----------------------------------------------------------
             * Return the ROI for picking parts from this feeder in 
             * terms of mm referenced to the global frame. Returned ROI
             * is in mm.  The Pick ROI will not exceed with of Feeder
             * --------------------------------------------------------*/
            MachineModel machine = MachineModel.Instance;

            double x = Origin.X + (Width / 2) - PartOffset;
            double y = machine.Settings.GetAreaRect(Constants.AREA_FEEDER_CHANNEL_NAME).Y;
            double z = machine.Settings.GetArea(Constants.AREA_UPPER_CAL_NAME).Center.Z + Constants.ZOFFSET_CAL_PAD_TO_FEEDER_TAPE;
            /* Limit pick ROI width to width of feeder */
            double width = Width - PartOffset;
            double height = PICK_CHANNEL_HEIGHT;

            return new Position3D { X = x, Y = y, Z = z, Width = width, Height = height };

        }

        private void updatePartPickLocation()
        {
            /*-----------------------------------------------------------
             * When the optical pick location is updated this routine will
             * update the Part Pick Location based on the current PicK Tool
             * and only fires when the optical location changes. TODO:
             * notify when Part Pick Tool isn't what's installed.  The offset
             * in Y that's applied is based on the fact that the tip is 
             * represented as a circle at is actually offset by it's radius
             * to the actual tip.
             * ---------------------------------------------------------*/
            MachineModel machine = MachineModel.Instance;
            Position3D calPad = machine.Settings.GetArea(Constants.AREA_UPPER_CAL_NAME).Center;
            Position3D offset_mm = machine.SelectedPickTool.GetToolTipOffsetAtZ(calPad.Z + Constants.ZOFFSET_CAL_PAD_TO_FEEDER_TAPE);
            NextPartPickLocation.X = NextPartOpticalLocation.X - offset_mm.X;
            NextPartPickLocation.Y = NextPartOpticalLocation.Y + offset_mm.Y;
            NextPartPickLocation.Z = calPad.Z + Constants.ZOFFSET_CAL_PAD_TO_FEEDER_TAPE - machine.SelectedPickTool.Length;
        }
               

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e));
        }

        public ICommand AdvanceNextComponentCommand { get { return new RelayCommand(AdvanceNextComponent); } }
        private void AdvanceNextComponent()
        {
            MachineModel machine = MachineModel.Instance;

            double y = (machine.Settings.GetAreaRect(Constants.AREA_FEEDER_DRIVE_NAME).Y + DriveOffset.Y);
            int low_feed = (int)(DRIVE_APPROACH_FEED_FACTOR * machine.Settings.RateXY);
            int advance_distance = (int)(DISTANCE_TO_TRAVEL_TIME * TapeInterval);
            machine.Messages.Add(GCommand.G_SetPosition(Origin.X, y - 5, 0, 0, 0));
            machine.Messages.Add(GCommand.G_SetXYPosition(Origin.X, y, low_feed));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_DriveTapeAdvance(advance_distance));
            machine.Messages.Add(GCommand.Delay((int)(advance_distance * Constants.TAPE_DISTANCE_TO_TIME_MULTIPLIER)));
            machine.Messages.Add(GCommand.G_SetPosition(Origin.X, Origin.Y, 0, 0, 0));

        }

        public ICommand GoToNextComponentCommand { get { return new RelayCommand(GoToNextComponent); } }
        private void GoToNextComponent()
        {
            MachineModel machine = MachineModel.Instance;

            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_SetPosition(NextPartOpticalLocation.X, NextPartOpticalLocation.Y, 0, 0, 0));
        }

        public ICommand GoToNextPickComponentCommand { get { return new RelayCommand(GoToNextPickComponent); } }
        private void GoToNextPickComponent()
        {
            MachineModel machine = MachineModel.Instance;

            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_EnableValve(false));
            machine.Messages.Add(GCommand.G_SetPosition(NextPartPickLocation.X, NextPartPickLocation.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_ProbeZ(NextPartPickLocation.Z, machine.Settings.ProbeRate));
        }

        public ICommand PickNextComponentCommand { get { return new RelayCommand(PickNextComponent); } }
        public void PickNextComponent()
        {
            MachineModel machine = MachineModel.Instance;

            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_EnablePump(true));
            machine.Messages.Add(GCommand.G_EnableValve(false));
            machine.Messages.Add(GCommand.G_SetPosition(NextPartPickLocation.X, NextPartPickLocation.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_ProbeZ(NextPartPickLocation.Z, machine.Settings.ProbeRate));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(NextPartPickLocation.Z + PICK_TERMINAL_TRAVEL, 100));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_SetPosition(NextPartPickLocation.X, NextPartPickLocation.Y, 0, 0, 0));
        }

        public ICommand GoToFeederCommand { get { return new RelayCommand(GoToFeeder); } }
        public void GoToFeeder()
        {
            MachineModel machine = MachineModel.Instance;
            double y = machine.Settings.GetAreaRect(Constants.AREA_FEEDER_CHANNEL_NAME).Y;

            machine.Messages.Add(GCommand.G_SetZPosition(0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_SetPosition(Origin.X, y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
        }

        public ICommand SetCameraCaptureCommand { get { return new RelayCommand(SetCameraCapture); } }
        private void SetCameraCapture()
        {
            MachineModel machine = MachineModel.Instance;

            CaptureSettings = machine.downCamera.Settings.Clone();
        }

        public ICommand SetPartTemplateCommand { get { return new RelayCommand(SetPartTemplate); } }
        private void SetPartTemplate()
        {
            MachineModel machine = MachineModel.Instance;

            Debug.WriteLine("Set Part Template");
            Mat mat = new Mat();
            Mat part_mat = new Mat();
            Cv2.CopyTo(machine.downCamera.CaptureImage, mat);
            using (OpenCvSharp.Window window = new OpenCvSharp.Window("Select ROI"))
            {
                window.Image = mat;

                // Use SelectROI to interactively select a region
                try
                {
                    OpenCvSharp.Rect roi = Cv2.SelectROI("Select ROI", mat);
                    // Capture the selected ROI
                    part_mat = new Mat(machine.downCamera.ColorImage, roi);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Ouch - Memory Exception: " + ex.ToString());
                }

                // Write Part template to file
                DateTime now = DateTime.Now;
                String path = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                String filename = FileUtils.ConvertToHashedFilename(QRCode, Constants.FEEDER_TEMPLATE_FILE_EXTENTION);
                Cv2.ImWrite(filename, part_mat);
                while (File.Open(filename, FileMode.Open, FileAccess.Read, FileShare.Read) == null) { }
                Part.TemplateFileName = filename;

                string msg = string.Format("Part Template Saved Successfully.\n{0}", filename);
                //ConfirmationDialog dlg = new ConfirmationDialog(msg);
                //dlg.ShowDialog();
            }
        }
    }
}
