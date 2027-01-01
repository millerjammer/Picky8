using Microsoft.Win32;
using Newtonsoft.Json;
using Picky8.Dialogs;
using Picky8;
using Picky8.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Picky8.ViewModels
{
    public class SettingsViewModel(SettingsModel settings) : INotifyPropertyChanged
    {
        public MachineModel Machine = MachineModel.Instance;
        public SettingsModel Settings { get; } = settings;

        public ObservableCollection<SerialPortInfo> AvailableSerialPorts { get; } = new ObservableCollection<SerialPortInfo>();
        private bool refreshingPorts;
        public ObservableCollection<VideoDeviceInfo> AvailableCameras { get; } = new ObservableCollection<VideoDeviceInfo>();
        public ObservableCollection<int> AvailableBaudRates { get; } = new ObservableCollection<int> { 115200, 250000 };

        private string selectedSerialPort = settings.SerialPortName;
        public string SelectedSerialPort
        {
            get { return selectedSerialPort; }
            set
            {
                selectedSerialPort = value;
                if (!refreshingPorts && !string.IsNullOrWhiteSpace(value))
                    Settings.SerialPortName = DeviceEnumerator.NormalizePortName(value);
                OnPropertyChanged(nameof(SelectedSerialPort));
            }
        }

        private VideoDeviceInfo? selectedDownCamera;
        public VideoDeviceInfo? SelectedDownCamera
        {
            get { return selectedDownCamera; }
            set
            {
                selectedDownCamera = value;
                if (value != null)
                {
                    Settings.DownCameraIndex = value.Index;
                    Settings.DownCameraName = value.Name;
                    Settings.DownCameraPath = value.DevicePath;
                }
                OnPropertyChanged(nameof(SelectedDownCamera));
            }
        }

        private VideoDeviceInfo? selectedUpCamera;
        public VideoDeviceInfo? SelectedUpCamera
        {
            get { return selectedUpCamera; }
            set
            {
                selectedUpCamera = value;
                if (value != null)
                {
                    Settings.UpCameraIndex = value.Index;
                    Settings.UpCameraName = value.Name;
                    Settings.UpCameraPath = value.DevicePath;
                }
                OnPropertyChanged(nameof(SelectedUpCamera));
            }
        }

        private string deviceStatus = "Pick a COM port and cameras, then Apply.";
        public string DeviceStatus
        {
            get { return deviceStatus; }
            set { deviceStatus = value; OnPropertyChanged(nameof(DeviceStatus)); }
        }

        private double lastWidth = 0;
        private double lastHeight = 0;

        private AreaDefinition selectedArea = settings.Areas[0];
        public AreaDefinition SelectedArea
        {
            get { return selectedArea; }
            set { selectedArea = value;
                
                foreach (var area in Settings.Areas)
                {
                    area.SetAreaSelected(false);
                }
                SelectedArea.SetAreaSelected(true);
                OnPropertyChanged(nameof(SelectedArea));
                OnPropertyChanged(nameof(SelectedOriginX));
                OnPropertyChanged(nameof(SelectedOriginY));
                OnPropertyChanged(nameof(SelectedExtentX));
                OnPropertyChanged(nameof(SelectedExtentY));
            }
        }

        private bool probeSelectedState = false;
        public bool ProbeSelectedState
        {
            get { return probeSelectedState; }
            set { probeSelectedState = value; SetPreviewState(value); OnPropertyChanged(nameof(ProbeSelectedState)); }
        }

        public double SelectedOriginX 
        {
            get
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                    return SelectedArea.Poly.Points[0].X;
                return 0; // Default value
            }
            set
            {

                if (SelectedArea?.Poly?.Points?.Count == 4)
                {
                    // Get the Area in Areas
                    var points = SelectedArea.Poly.Points;

                    points[0] = new Point(value, points[0].Y);
                    points[3] = new Point(value, points[3].Y);
                    SelectedArea.Poly.Points = new PointCollection(points);
                    ScalePolygons(lastWidth, lastHeight);
                    
                    OnPropertyChanged(nameof(SelectedOriginX));
                }
            }
        }

        public double SelectedOriginY
        {
            get
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                    return SelectedArea.Poly.Points[0].Y;
                return 0; 
            }
            set
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                {
                    // Create new Points to trigger UI updates properly
                    var points = SelectedArea.Poly.Points;
                                        
                    points[0] = new Point(points[0].X, value);
                    points[1] = new Point(points[1].X, value);
                    SelectedArea.Poly.Points = new PointCollection(points);
                    ScalePolygons(lastWidth, lastHeight);
                    OnPropertyChanged(nameof(SelectedOriginX));
                }
            }
        }

        public double SelectedExtentX
        {
            get
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                    return SelectedArea.Poly.Points[2].X;
                return 0; 
            }
            set
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                {
                    // Create new Points to trigger UI updates properly
                    var points = SelectedArea.Poly.Points;

                    points[2] = new Point(value, points[2].Y);
                    points[1] = new Point(value, points[1].Y);
                    SelectedArea.Poly.Points = new PointCollection(points);
                    ScalePolygons(lastWidth, lastHeight);
                    OnPropertyChanged(nameof(SelectedOriginX));
                }
            }
        }

        public double SelectedExtentY
        {
            get
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                    return SelectedArea.Poly.Points[2].Y;
                return 0; 
            }
            set
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                {
                    // Create new Points to trigger UI updates properly
                    var points = SelectedArea.Poly.Points;

                    points[2] = new Point(points[2].X, value);
                    points[3] = new Point(points[3].X, value);
                    SelectedArea.Poly.Points = new PointCollection(points);
                    ScalePolygons(lastWidth, lastHeight);
                    OnPropertyChanged(nameof(SelectedOriginX));
                }
            }
        }

        private void SetPreviewState(bool state)
        {
            MachineModel Machine = MachineModel.Instance;
            if (state)
            {
                if (SelectedArea.ImageSettings == null)
                    SelectedArea.ImageSettings = new CameraSettings();
                Machine.downCamera.Settings = SelectedArea.ImageSettings.Clone();
                Position3D previewOffset = Machine.Cal.GetCameraToHeadOffset();
                Machine.Messages.Add(GCommand.G_SetPosition(SelectedArea.Center.X + previewOffset.X, SelectedArea.Center.Y + previewOffset.Y, 0, 0, 0));
                Machine.Messages.Add(GCommand.G_FinishMoves());
                Machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            }
            else
            {
                Machine.Messages.Add(GCommand.G_SetZPosition(0));
                Machine.Messages.Add(GCommand.G_FinishMoves());
                Machine.Messages.Add(GCommand.G_SetPosition(SelectedArea.Center.X, SelectedArea.Center.Y, 0, 0, 0));
            }
        }
        
        public ICommand CalibrateSelectedZCommand { get { return new RelayCommand(CalibrateSelectedZ); } }
        public void CalibrateSelectedZ()
        {
            // offset if no head because the 'head' then is big
            double y_offset = Machine.AttachedTool == null ? Constants.HEAD_RADIUS_MM : 0;
            Position3D headOffset = Machine.AttachedTool != null
                ? Machine.AttachedTool.GetToolTipOffsetAtR(Machine.CurrentA)
                : Machine.Cal.GetCameraToHeadOffset();
            if (SelectedArea.Name == Constants.AREA_UPPER_CAL_NAME)
                Machine.Messages.Add(GCommand.G_SetPosition(SelectedArea.Bounds.X, SelectedArea.Bounds.Y, 0, 0, 0));
            else if (SelectedArea.Name == Constants.AREA_DECK_PAD_NAME)
                Machine.Messages.Add(GCommand.G_SetPosition(SelectedArea.Center.X + headOffset.X, SelectedArea.Center.Y + headOffset.Y + y_offset, 0, 0, 0));
            else
                Machine.Messages.Add(GCommand.G_SetPosition(Machine.Current.X + headOffset.X, Machine.Current.Y + headOffset.Y, 0, 0, 0));
            Machine.Messages.Add(GCommand.G_FinishMoves());
            Machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            GCommand.QueueCaptureZProbe(SelectedArea.Center);
            Machine.Messages.Add(GCommand.G_SetZPosition(0));
            Machine.Messages.Add(GCommand.G_FinishMoves());
            Machine.Messages.Add(GCommand.G_SetPosition(Machine.Current.X, Machine.Current.Y, 0, 0, 0));
        }

        public ICommand SetSelectedOriginCommand { get { return new RelayCommand(SetSelectedOrigin); } }
        public void SetSelectedOrigin()
        {
            SelectedOriginX = Machine.Current.X;
            SelectedOriginY = Machine.Current.Y;
        }

        public ICommand GoToSelectedOriginCommand { get { return new RelayCommand(GoToSelectedOrigin); } }
        public void GoToSelectedOrigin()
        {
            Machine.Messages.Add(GCommand.G_SetPosition(SelectedOriginX, SelectedOriginY, 0, 0, 0));
        }

        public ICommand SetSelectedExtentCommand { get { return new RelayCommand(SetSelectedExtent); } }
        public void SetSelectedExtent()
        {
            SelectedExtentX = Machine.Current.X;
            SelectedExtentY = Machine.Current.Y;
        }

        public ICommand GoToSelectedExtentCommand { get { return new RelayCommand(GoToSelectedExtent); } }
        public void GoToSelectedExtent()
        {
            Machine.Messages.Add(GCommand.G_SetPosition(SelectedExtentX, SelectedExtentY, 0, 0, 0));
        }

     //   public ICommand ProbeSelectedCommand { get { return new RelayCommand(ProbeSelected); } }
     //   public void ProbeSelected()
     //   {
    //        Position3D pos = SelectedArea.Center; 
   //         Machine.Messages.Add(GCommand.G_SetPosition(pos.X, pos.Y, 0, 0, 0));
   //     }

        public ICommand SetSelectedImageSettingsCommand { get { return new RelayCommand(SetSelectedImageSettings); } }
        public void SetSelectedImageSettings()
        {
            SelectedArea.ImageSettings = Machine.downCamera.Settings.Clone();
        }

        public void ScalePolygons(double newWidth, double newHeight)
        {
            if (newHeight == 0 || newWidth == 0) return;
            if (Settings.Areas.Count == 0) return;

            lastWidth = newWidth; lastHeight = newHeight;

            // Use the first area's bounding box as the reference
            var referencePolygon = Settings.Areas[0].Poly;
            double refMinX = double.MaxValue, refMinY = double.MaxValue;
            double refMaxX = double.MinValue, refMaxY = double.MinValue;

            foreach (var point in referencePolygon.Points)
            {
                if (point.X < refMinX) refMinX = point.X;
                if (point.Y < refMinY) refMinY = point.Y;
                if (point.X > refMaxX) refMaxX = point.X;
                if (point.Y > refMaxY) refMaxY = point.Y;
            }

            double referenceWidth = refMaxX - refMinX;
            double referenceHeight = refMaxY - refMinY;

            if (referenceWidth == 0 || referenceHeight == 0) return; // Prevent division by zero

            // Calculate scaling factors based on the first polygon
            double scaleX = newWidth / referenceWidth;
            double scaleY = newHeight / referenceHeight;

            foreach (var area in Settings.Areas)
            {
                var polygon = area.Poly;
                var scaledPoints = new PointCollection();

                foreach (var point in polygon.Points)
                {
                    double scaledX = (point.X - refMinX) * scaleX;
                    double scaledY = (point.Y - refMinY) * scaleY;
                    scaledPoints.Add(new Point(scaledX, scaledY));
                }

                area.ScaledPoly.Points = new PointCollection(scaledPoints);
            }
        }

        public ICommand RefreshDevicesCommand { get { return new RelayCommand(RefreshDevices); } }
        public void RefreshDevices()
        {
            string savedPort = DeviceEnumerator.NormalizePortName(Settings.SerialPortName);
            refreshingPorts = true;
            try
            {
                AvailableSerialPorts.Clear();
                foreach (SerialPortInfo port in DeviceEnumerator.GetSerialPorts(savedPort))
                    AvailableSerialPorts.Add(port);

                SelectedSerialPort = savedPort;
                Settings.SerialPortName = savedPort;
            }
            finally
            {
                refreshingPorts = false;
            }

            if (!DeviceEnumerator.PortIsPresent(savedPort))
                DeviceStatus = DeviceEnumerator.DescribeMissingPort(savedPort);

            List<VideoDeviceInfo> cameras = DeviceEnumerator.GetVideoDevices();
            AvailableCameras.Clear();
            foreach (VideoDeviceInfo camera in cameras)
                AvailableCameras.Add(camera);

            SelectedDownCamera = EnsureCameraChoice(Settings.DownCameraPath, Settings.DownCameraName, Settings.DownCameraIndex);
            SelectedUpCamera = EnsureCameraChoice(Settings.UpCameraPath, Settings.UpCameraName, Settings.UpCameraIndex);
            if (DeviceEnumerator.PortIsPresent(savedPort))
                DeviceStatus = string.Format("Found {0} COM port(s) and {1} camera(s). Selected {2}.", AvailableSerialPorts.Count, cameras.Count, savedPort);
        }

        private VideoDeviceInfo? EnsureCameraChoice(string path, string name, int index)
        {
            VideoDeviceInfo? match = DeviceEnumerator.FindDevice(AvailableCameras, path, name, index);
            if (match == null)
                return null;

            VideoDeviceInfo? existing = AvailableCameras.FirstOrDefault(d =>
                d.Index == match.Index &&
                string.Equals(d.DevicePath, match.DevicePath, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
                return existing;

            AvailableCameras.Add(match);
            return match;
        }

        public ICommand ApplyDevicesCommand { get { return new RelayCommand(ApplyDevices); } }
        private void ApplyDevices()
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(SelectedSerialPort))
                    Settings.SerialPortName = DeviceEnumerator.NormalizePortName(SelectedSerialPort);
                WriteSettingsFile();
                Machine.ApplyDeviceSettings();
                DeviceStatus = string.Format("Applied {0} @ {1}. Cameras reopened. Home the machine before moving.", Settings.SerialPortName, Settings.SerialBaudRate);
            }
            catch (Exception ex)
            {
                DeviceStatus = "Apply failed: " + ex.Message;
            }
        }

        private void WriteSettingsFile()
        {
            string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
            Directory.CreateDirectory(appDataPath);
            string filename = appDataPath + "\\" + Constants.SETTINGS_FILE_NAME;
            File.WriteAllText(filename, JsonConvert.SerializeObject(Settings, new JsonSerializerSettings
                { Formatting = Formatting.Indented, ReferenceLoopHandling = ReferenceLoopHandling.Ignore }));
        }

        public ICommand SaveSettingsCommand { get { return new RelayCommand(SaveSettings); } }
        private void SaveSettings()
        {
            MachineModel machine = MachineModel.Instance;

                var dialog = new ConfirmationDialog();
                try
                {
                string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
                Directory.CreateDirectory(appDataPath);

                string filename = appDataPath + "\\" + Constants.SETTINGS_FILE_NAME;
                WriteSettingsFile();

                    dialog.DataContext = new DialogViewModel
                    {
                        Title = "Success",
                        BodyMessage = string.Format("Settings Saved\r{0}", filename),
                        Button1Text = "OK",
                        Button1Command = new RelayCommand(() => dialog.Close())
                    };
                }
                catch (Exception ex)
                {
                    dialog.DataContext = new DialogViewModel
                    {
                        Title = "Error",
                        BodyMessage = ex.ToString(),
                        Button1Text = "OK",
                        Button1Command = new RelayCommand(() => dialog.Close())
                    };
                }
                dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dialog.Show();
            }
        

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
