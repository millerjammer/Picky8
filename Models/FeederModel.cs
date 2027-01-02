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
using DirectShowLib;
using System.Drawing;
using System.Text.Json.Serialization;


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
            set { nextPartPickLocation = value; OnPropertyChanged(nameof(NextPartPickLocation)); }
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

        public string Status
        {
            get { return getCurrentFeederState()?.Name ?? "Not Ready"; }
        }

        public bool IsAssigned
        {
            get { return Part != null; }
        }

        public string StatusTip
        {
            get { return string.IsNullOrWhiteSpace(GetStatusTip()) ? "Status unavailable" : GetStatusTip(); }
        }

        [JsonIgnore]
        private static List<Position3D> _opticalSamples = new List<Position3D>();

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

        public string GetStatusTip()
        {
            var missing = new List<string>();
            if (string.IsNullOrEmpty(PickTool?.Description))
                missing.Add("No pick tool assigned");
            if (TapeCapacity <= 0)
                missing.Add("Tape capacity is not set");
            if (string.IsNullOrEmpty(QRCode))
                missing.Add("No QR code");
            if (missing.Count == 0)
                return "Feeder ready: tool, tape capacity, and QR code are set.";
            return string.Join(". ", missing) + ".";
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

            if (!machine.IsHomed)
            {
                Debug.WriteLine("PickPart blocked: machine is not homed.");
                return;
            }
            if (machine.AttachedTool == null || PickTool == null || machine.AttachedTool.Description != PickTool.Description)
            {
                Debug.WriteLine("Error: The Attached Tip doesn't match the Assigned Tip");
                return;
            }
            if (!machine.AttachedTool.CalibrationValid)
                Debug.WriteLine("Warning: picking with an uncalibrated tool. " + machine.AttachedTool.StatusTip);

            double z_probe = machine.Cal.Target.LowerPad.Z + Constants.ZOFFSET_LOWER_CAL_PAD_TO_FEEDER_TAPE_MM + 1 - machine.AttachedTool.Length;

            if (machine.IsPreviewNoAdv == false)
            {
                AdvanceTape();
                TapeCapacity--;
            }
            machine.Messages.Add(GCommand.G_SetPosition(Origin.X, Origin.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            if (machine.IsPreviewNoVac == false)
            {
                machine.Messages.Add(GCommand.G_EnablePump(true));
                machine.Messages.Add(GCommand.G_EnableVacuum(true));
            }
            machine.Messages.Add(GCommand.SetNextPickPosition(this));
            machine.Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
            machine.Messages.Add(GCommand.G_ProbeZ(z_probe - Constants.PICK_TERMINAL_TRAVEL, machine.Settings.ProbeRate));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(z_probe, 100));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(100));
            machine.Messages.Add(GCommand.G_SetZPosition(0));
        }

        public void AdvanceTape()
        {
            /*----------------------------------------------------------
             * Advance the Tape. Goes to the front of the zone for 
             * straight approach. Returns to Feeder Origin
             * --------------------------------------------------------*/

            AreaDefinition area = machine.Settings.GetArea(Constants.AREA_FEEDER_DRIVE_NAME);
            // Go To Tape Advance
            machine.Messages.Add(GCommand.G_SetPosition(Origin.X, area.Bounds.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_SetPosition(Origin.X, area.Bounds.Y + area.Bounds.Height, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            // Advance Tape
            machine.Messages.Add(GCommand.DriveTapeAdvance(this));
            // Return to head of this feeder
            machine.Messages.Add(GCommand.G_SetPosition(Origin.X, Origin.Y, 0, 0, 0));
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
            MachineModel machine = MachineModel.Instance;
            if (machine.AttachedTool == null)
                return;

            Position3D offset_mm = machine.AttachedTool.GetToolTipOffsetAtR(0);
            double correctedX = NextPartOpticalLocation.X + offset_mm.X;
            double correctedY = NextPartOpticalLocation.Y + offset_mm.Y;

            if (NextPartPickLocation.Quality == 0)
            {
                _opticalSamples.Add(new Position3D(correctedX, correctedY));

                if (_opticalSamples.Count < 10)
                    return; // wait until we have 20 samples

                // Group samples into Y-based clusters
                double yThreshold = TapeInterval / 2.0;
                List<List<Position3D>> clusters = new List<List<Position3D>>();

                foreach (var sample in _opticalSamples.OrderBy(p => p.Y))
                {
                    bool added = false;
                    foreach (var cluster in clusters)
                    {
                        if (Math.Abs(cluster[0].Y - sample.Y) <= yThreshold)
                        {
                            cluster.Add(sample);
                            added = true;
                            break;
                        }
                    }
                    if (!added)
                        clusters.Add(new List<Position3D> { sample });
                }

                // Pick the cluster with the smallest average Y value
                var bestCluster = clusters
                    .OrderBy(c => c.Average(p => p.Y))
                    .FirstOrDefault();

                if (bestCluster != null && bestCluster.Count > 3)
                {
                    double avgX = bestCluster.Average(p => p.X);
                    double avgY = bestCluster.Average(p => p.Y);

                    // Standard deviation for quality scoring
                    double stdDevX = Math.Sqrt(bestCluster.Average(p => Math.Pow(p.X - avgX, 2)));
                    double stdDevY = Math.Sqrt(bestCluster.Average(p => Math.Pow(p.Y - avgY, 2)));
                    double maxStdDev = Math.Max(stdDevX, stdDevY);

                    // Map standard deviation to quality: lower is better
                    // Assume 0.01 mm = perfect quality (100), 1.0 mm = lowest acceptable (1)
                    double scaled = 100 - (maxStdDev / 0.01); // tweak divisor for sensitivity
                    int quality = (int)Math.Clamp(scaled, 1, 100);

                    NextPartPickLocation.X = avgX;
                    NextPartPickLocation.Y = avgY;
                    NextPartPickLocation.Quality = quality;

                    foreach (Position3D pos in bestCluster)
                    {
                        Debug.WriteLine("Optical Sample: " + pos.ToString());
                    }
                    Debug.WriteLine("Optical Pick Averaged Result: " + NextPartPickLocation.ToString());
                    if(NextPartPickLocation.Quality < 75)
                    {
                        Debug.WriteLine("Quality [" + NextPartPickLocation.Quality + "] Not Sufficient, Re-trying");
                        NextPartPickLocation.Quality = 0;
                    }
                }
                else
                {
                    Debug.WriteLine("No valid cluster found.");
                    NextPartPickLocation.Quality = 0;
                }

                _opticalSamples.Clear();
            }
        }


        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e));
        }
    }
}
