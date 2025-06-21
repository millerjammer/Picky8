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
using System.Runtime.Serialization;
using Picky8.Utilities;


namespace Picky8.Models
{
    public class FeederModel : INotifyPropertyChanged
    {
        MachineModel machine = MachineModel.Instance;
        ProjectModel project = ProjectModel.Instance;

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

        private double tapeInterval = Constants.FEEDER_DEFAULT_INTERVAL_MM;
        public double TapeInterval
        {
            get { return tapeInterval; }
            set { tapeInterval = value; OnPropertyChanged(nameof(TapeInterval)); }
        }

        private double width = Constants.FEEDER_DEFAULT_WIDTH_MM;
        public double Width
        {
            get { return width; }
            set { width = value; OnPropertyChanged(nameof(Width)); }
        }

        private double tapeWidth = Constants.FEEDER_DEFAULT_WIDTH_MM;
        public double TapeWidth
        {
            get { return tapeWidth; }
            set { tapeWidth = value; OnPropertyChanged(nameof(TapeWidth)); }
        }

        private double tapeCapacity;
        public double TapeCapacity
        {
            get { return tapeCapacity; }
            set { tapeCapacity = value; OnPropertyChanged(nameof(TapeCapacity)); OnPropertyChanged(nameof(State)); }
        }

        private double partOffset = Constants.FEEDER_DEFAULT_PART_OFFSET;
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
            set { qrCode = value; OnPropertyChanged(nameof(QRCode)); OnPropertyChanged(nameof(State)); }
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
            set { pickTool = value; OnPropertyChanged(nameof(PickTool)); OnPropertyChanged(nameof(State)); }
        }

        private CameraSettings captureSettings = new CameraSettings();
        public CameraSettings CaptureSettings
        {
            get { return captureSettings; }
            set { captureSettings = value; OnPropertyChanged(nameof(captureSettings)); }
        }

        public StateFactory State
        {
            get { return getCurrentFeederState(); }
        } 

        public FeederModel()
        {
            part = new PartModel();
        }

        public FeederModel(PartModel _part)
        {
            part = _part;
        }

        public StateFactory getCurrentFeederState()
        {
            if (!string.IsNullOrEmpty(PickTool?.Description) && TapeCapacity > 0 && !string.IsNullOrEmpty(QRCode)) 
                return StateFactory.CreateReady();
            return StateFactory.CreateNotReady();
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

        public void PickPart()
        {
            /*----------------------------------------------------------
             * Pick next part.  Does not check for correct tip or calibration.
             * NOTE: Based on experimentation this will move the head to the
             * next pick location then it will do this again - the reason for
             * this is accuracy the camera may not be perfectly aligned so pick
             * in the same orientation as the calibration is performed.  TODO
             * if the calibration changes this might need to change.
             * --------------------------------------------------------*/

            if ((machine.AttachedTool.Description != PickTool.Description) || (machine.AttachedTool == null))
            {
                Debug.WriteLine("Error: The Attached Tip doesn't match the Assigned Tip");
                return;
            }

            //AdvanceTape();
            //machine.Messages.Add(GCommand.G_EnablePump(true));
            // machine.Messages.Add(GCommand.G_EnableValve(false));
            machine.Messages.Add(GCommand.G_SetPosition(NextPartPickLocation.X, NextPartPickLocation.Y, 0, 0, 0)); // Course
            machine.Messages.Add(GCommand.Delay(1500));
            machine.Messages.Add(GCommand.SetPosition(NextPartPickLocation)); // Fine 
            machine.Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
            machine.Messages.Add(GCommand.G_ProbeZ(NextPartPickLocation.Z, machine.Settings.ProbeRate));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(NextPartPickLocation.Z + Constants.PICK_TERMINAL_TRAVEL, 100));
            machine.Messages.Add(GCommand.G_FinishMoves());
            //TapeCapacity--;
            machine.Messages.Add(GCommand.G_SetPosition(NextPartPickLocation.X, NextPartPickLocation.Y, 0, 0, 0));
        }

        public void AdvanceTape()
        {
            /*----------------------------------------------------------
             * Advance the Tape and Get Location of next Pick. Goes to
             * the front of the zone for straight approach.
             * --------------------------------------------------------*/

            AreaDefinition area = machine.Settings.GetArea(Constants.AREA_FEEDER_DRIVE_NAME);
            // Go To Tape Advance
            machine.Messages.Add(GCommand.G_SetPosition(Origin.X, area.Bounds.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_SetPosition(Origin.X, area.Bounds.Y + area.Bounds.Height, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            // Advance Tape
            machine.Messages.Add(GCommand.G_DriveTapeAdvance((int)TapeInterval * 10));
            machine.Messages.Add(GCommand.Delay(2000));
            // Go To Feeder Origin, Select Feeder and Aquire Next Pick
            foreach (var cassette in project.Cassettes)
            {
                foreach(var feeder in cassette.Feeders)
                {
                    if(feeder.Name == Name)
                    {
                        machine.SelectedCassette = cassette;
                        cassette.SelectedFeeder = this;
                    }
                }
            }
    
            machine.Messages.Add(GCommand.G_SetPosition(Origin.X, Origin.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(1000));
        }

        public Position3D GetPickROI()
        {
            /*----------------------------------------------------------
             * Return the ROI for picking parts from this feeder in 
             * terms of mm referenced to the global frame. Returned ROI
             * is in mm.  The Pick ROI will not exceed with of Feeder
             * --------------------------------------------------------*/
            MachineModel machine = MachineModel.Instance;
            var area = machine.Settings.GetArea(Constants.AREA_FEEDER_CHANNEL_NAME);

            double x = Origin.X + (Width / 2) - PartOffset;
            double y = area.Bounds.Y;
            double z = area.Center.Z;
            /* Limit pick ROI width to width of feeder */
           
            return new Position3D { X = x, Y = y, Z = z, Width = (Width - PartOffset), Height = area.Bounds.Height};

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
            if (machine.AttachedTool == null)
                return;
            Position3D calPad = machine.Settings.GetArea(Constants.AREA_UPPER_CAL_NAME).Center;
            Position3D offset_mm = machine.AttachedTool.GetToolTipOffsetAtR(0);
            NextPartPickLocation.X = NextPartOpticalLocation.X + offset_mm.X;
            NextPartPickLocation.Y = NextPartOpticalLocation.Y + offset_mm.Y;
            NextPartPickLocation.Z = calPad.Z + Constants.ZOFFSET_CAL_PAD_TO_FEEDER_TAPE - machine.AttachedTool.Length;
        }
               

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e));
        }
    }
}
