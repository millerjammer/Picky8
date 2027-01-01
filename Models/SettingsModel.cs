using Picky8.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows;
using System.Diagnostics;
using Picky8.Models;



namespace Picky8
{
    public class SettingsModel : INotifyPropertyChanged
    {
        /* Machine Areas */
        public ObservableCollection<AreaDefinition> Areas { get; set; }

        private int rateXY;
        public int RateXY
        {
            get { return rateXY; }
            set { rateXY = value; OnPropertyChanged(nameof(RateXY)); }
        }

        private int probeRate;
        public int ProbeRate
        {
            get { return probeRate; }
            set { probeRate = value; OnPropertyChanged(nameof(ProbeRate)); }
        }

        private int feederRate;
        public int FeederRate
        {
            get { return feederRate; }
            set { feederRate = value; OnPropertyChanged(nameof(FeederRate)); }
        }

        private int rotationRate;
        public int RotationRate
        {
            get { return rotationRate; }
            set { rotationRate = value; OnPropertyChanged(nameof(RotationRate)); }
        }

        private int serialBaudRate = Constants.SERIAL_BAUD;
        public int SerialBaudRate
        {
            get { return serialBaudRate; }
            set { serialBaudRate = value; OnPropertyChanged(nameof(SerialBaudRate)); }
        }

        private string serialPortName = Constants.SERIAL_PORT;
        public string SerialPortName
        {
            get { return serialPortName; }
            set { serialPortName = value; OnPropertyChanged(nameof(SerialPortName)); }
        }

        private string lastProjectFile = "";
        public string LastProjectFile
        {
            get { return lastProjectFile; }
            set { lastProjectFile = value; OnPropertyChanged(nameof(LastProjectFile)); }
        }

        private string downCameraName = "";
        public string DownCameraName
        {
            get { return downCameraName; }
            set { downCameraName = value; OnPropertyChanged(nameof(DownCameraName)); }
        }

        private string upCameraName = "";
        public string UpCameraName
        {
            get { return upCameraName; }
            set { upCameraName = value; OnPropertyChanged(nameof(UpCameraName)); }
        }

        private string downCameraPath = "";
        public string DownCameraPath
        {
            get { return downCameraPath; }
            set { downCameraPath = value; OnPropertyChanged(nameof(DownCameraPath)); }
        }

        private string upCameraPath = "";
        public string UpCameraPath
        {
            get { return upCameraPath; }
            set { upCameraPath = value; OnPropertyChanged(nameof(UpCameraPath)); }
        }

        private int downCameraIndex = Constants.DOWN_CAMERA_INDEX;
        public int DownCameraIndex
        {
            get { return downCameraIndex; }
            set { downCameraIndex = value; OnPropertyChanged(nameof(DownCameraIndex)); }
        }

        private int upCameraIndex = Constants.UP_CAMERA_INDEX;
        public int UpCameraIndex
        {
            get { return upCameraIndex; }
            set { upCameraIndex = value; OnPropertyChanged(nameof(UpCameraIndex)); }
        }

        private string response;
        public string Response
        {
            get { return response; }
            set { response = value; OnPropertyChanged(nameof(Response)); }
        }

        private string gCodeCommand;
        public string GCodeCommand
        {
            get { return gCodeCommand; }
            set { gCodeCommand = value; OnPropertyChanged(nameof(GCodeCommand)); }
        }

        private int led0;
        public int LED0
        {
            get { return led0; }
            set { led0 = setLED(value); setLEDoutput(); OnPropertyChanged(nameof(LED0)); }
        }

        private int led1;
        public int LED1
        {
            get { return led1; }
            set { led1 = setLED(value); setLEDoutput(); OnPropertyChanged(nameof(LED1)); }
        }

        private int led2;
        public int LED2
        {
            get { return led2; }
            set { led2 = setLED(value); setLEDoutput(); OnPropertyChanged(nameof(LED2)); }
        }

        private bool deserial_complete = false;

        public SettingsModel()
        {
            SerialPortName = Constants.SERIAL_PORT;
            SerialBaudRate = Constants.SERIAL_BAUD;
            DownCameraIndex = Constants.DOWN_CAMERA_INDEX;
            UpCameraIndex = Constants.UP_CAMERA_INDEX;
        }

        private int setLED(int value)
        {
            if (value < 0) return 0;
            if (value > 255) return 255;
            return value;
        }

        private void setLEDoutput()
        {
            if (deserial_complete == false)
                return;
            MachineModel machine = MachineModel.Instance;
            if (machine.IsCalIlluminatorActive)
            {
                machine.Messages.Add(GCommand.G_EnableCalIlluminator(true));
            }
        }


        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            deserial_complete = true;
            if (Areas == null)
                SetDefaultAreas();
            if (SerialBaudRate <= 0)
                SerialBaudRate = Constants.SERIAL_BAUD;
            SerialPortName = DeviceEnumerator.NormalizePortName(SerialPortName);
            if (DownCameraIndex < 0)
                DownCameraIndex = Constants.DOWN_CAMERA_INDEX;
            if (UpCameraIndex < 0)
                UpCameraIndex = Constants.UP_CAMERA_INDEX;
        }
                
        public AreaDefinition GetArea(string areaName)
        {
            return Areas.FirstOrDefault(item => item.Name == areaName);
        }

        public Rect GetAreaRect(string areaName)
        {
            return GetArea(areaName).Bounds;
        }

        public CameraSettings GetAreaCameraSettings(string areaName)
        {
            return GetArea(areaName).ImageSettings;
        }

        public void SetDefaultAreas()
        {
            Debug.WriteLine("Creating Default Areas...");
            Areas = new ObservableCollection<AreaDefinition>();
            Areas.Add(new AreaDefinition("Machine", new Polygon
            {
                Points = new PointCollection
                {

                    new Point(0, 0),
                    new Point(Constants.TRAVEL_LIMIT_X_MM, 0),
                    new Point(Constants.TRAVEL_LIMIT_X_MM, Constants.TRAVEL_LIMIT_Y_MM),
                    new Point(0, Constants.TRAVEL_LIMIT_Y_MM),
                },
                Stroke = Brushes.White,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.White, 0.1)
            }));

            Areas.Add(new AreaDefinition(Constants.AREA_TOOLS_NAME, new Polygon
            {
                Points = new PointCollection
                {
                    new Point(Constants.AREA_TOOL_ORIGIN_X, Constants.AREA_TOOL_ORIGIN_Y),
                    new Point(Constants.AREA_TOOL_EXTENT_X, Constants.AREA_TOOL_ORIGIN_Y),
                    new Point(Constants.AREA_TOOL_EXTENT_X, Constants.AREA_TOOL_EXTENT_Y),
                    new Point(Constants.AREA_TOOL_ORIGIN_X, Constants.AREA_TOOL_EXTENT_Y),
                },
                Stroke = Brushes.Green,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.Green, 0.1)
            }));

            Areas.Add(new AreaDefinition(Constants.AREA_FEEDER_QR_NAME, new Polygon
            {
                Points = new PointCollection
                {
                    new Point(0, Constants.AREA_QR_ORIGIN_Y),
                    new Point(Constants.TRAVEL_LIMIT_X_MM, Constants.AREA_QR_ORIGIN_Y),
                    new Point(Constants.TRAVEL_LIMIT_X_MM, Constants.AREA_QR_EXTENT_Y),
                    new Point(0, Constants.AREA_QR_EXTENT_Y),
                },
                Stroke = Brushes.Orange,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.Orange, 0.1)
            }));

            Areas.Add(new AreaDefinition(Constants.AREA_UPPER_CAL_NAME, new Polygon
            {
                Points = new PointCollection
                {
                    new Point(Constants.AREA_UPPER_CAL_ORIGIN_X, Constants.AREA_UPPER_CAL_ORIGIN_Y),
                    new Point(Constants.AREA_UPPER_CAL_EXTENT_X, Constants.AREA_UPPER_CAL_ORIGIN_Y),
                    new Point(Constants.AREA_UPPER_CAL_EXTENT_X, Constants.AREA_UPPER_CAL_EXTENT_Y),
                    new Point(Constants.AREA_UPPER_CAL_ORIGIN_X, Constants.AREA_UPPER_CAL_EXTENT_Y),
                },
                Stroke = Brushes.Red,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.Red, 0.1)
            }));

            Areas.Add(new AreaDefinition(Constants.AREA_DECK_PAD_NAME, new Polygon
            {
                Points = new PointCollection
                {
                    new Point(Constants.AREA_LOWER_CAL_ORIGIN_X, Constants.AREA_LOWER_CAL_ORIGIN_Y),
                    new Point(Constants.AREA_LOWER_CAL_EXTENT_X, Constants.AREA_LOWER_CAL_ORIGIN_Y),
                    new Point(Constants.AREA_LOWER_CAL_EXTENT_X, Constants.AREA_LOWER_CAL_EXTENT_Y),
                    new Point(Constants.AREA_LOWER_CAL_ORIGIN_X, Constants.AREA_LOWER_CAL_EXTENT_Y),
                },
                Stroke = Brushes.Yellow,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.Yellow, 0.1)
            }));

            Areas.Add(new AreaDefinition(Constants.AREA_FEEDER_CHANNEL_NAME, new Polygon
            {
                Points = new PointCollection
                {
                    new Point(0, Constants.AREA_FEEDER_ORIGIN_Y),
                    new Point(Constants.TRAVEL_LIMIT_X_MM, Constants.AREA_FEEDER_ORIGIN_Y),
                    new Point(Constants.TRAVEL_LIMIT_X_MM, Constants.AREA_FEEDER_EXTENT_Y),
                    new Point(0, Constants.AREA_FEEDER_EXTENT_Y),
                },
                Stroke = Brushes.Purple,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.Purple, 0.1)
            }));

            Areas.Add(new AreaDefinition(Constants.AREA_FEEDER_DRIVE_NAME, new Polygon
            {
                Points = new PointCollection
                {
                    new Point(0, Constants.AREA_DRIVE_ORIGIN_Y),
                    new Point(Constants.TRAVEL_LIMIT_X_MM, Constants.AREA_DRIVE_ORIGIN_Y),
                    new Point(Constants.TRAVEL_LIMIT_X_MM, Constants.AREA_DRIVE_EXTENT_Y),
                    new Point(0, Constants.AREA_DRIVE_EXTENT_Y),
                },
                Stroke = Brushes.Blue,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.Blue, 0.1)
            }));

        }

        private SolidColorBrush GetBrush(Brush baseBrush, double opacity)
        {
            // Extract the color from the given brush
            Color color = ((SolidColorBrush)baseBrush).Color;

            // Apply the opacity (0-1 scale, so multiply by 255 for ARGB)
            color = Color.FromArgb((byte)(opacity * 255), color.R, color.G, color.B);

            return new SolidColorBrush(color);
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e));
        }
    }
}