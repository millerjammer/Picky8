
using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using System.Diagnostics;
using Picky8.Models;
using System.Reflection.PortableExecutable;
using System.Windows;
using System.Windows.Shapes;
using System.Windows.Media;


namespace Picky8
{
    public sealed class MachineModel : INotifyPropertyChanged
    {
        /* Declare as Singleton */
        private static readonly Lazy<MachineModel> lazy = new Lazy<MachineModel>(() => new MachineModel());
        
        /* Serial Message Queue */
        private ObservableCollection<MachineMessage> messages;
        public ObservableCollection<MachineMessage> Messages
        {
            get { return messages; }
            set { messages = value; OnPropertyChanged(nameof(Messages)); }
        }

        private MachineMessage selectedMachineMessage;
        public MachineMessage SelectedMachineMessage
        {
            get { return selectedMachineMessage; }
            set { selectedMachineMessage = value; OnPropertyChanged(nameof(SelectedMachineMessage)); }
        }
                
        public bool advanceNextMessage = false;
        public bool isMachinePaused { get; set; }
        public bool IsSerialMessageResetRequested { get; set; }

        private bool isHomed = false;
        public bool IsHomed
        {
            get { return isHomed; }
            set { if (isHomed != value) { isHomed = value; OnPropertyChanged(nameof(IsHomed)); } }
        }
       
        /* Calibration */
        public CalibrationModel Cal { get; set; }
              
        /* Settings */
        public SettingsModel Settings { get; set; }

        /* Cameras */
        public CameraModel downCamera { get; set; }
        public CameraModel upCamera { get; set; }

        public SerialInterface Serial { get; set; }

        /* Tool Installed */
        private PickToolModel attachedTool;
        public PickToolModel AttachedTool
        {
            get { return attachedTool; }
            set { attachedTool = value; OnPropertyChanged(nameof(AttachedTool)); }
        }

        private PickToolModel selectedPickTool;
        public PickToolModel SelectedPickTool
        {
            get { return selectedPickTool; }
            set { selectedPickTool = value; OnPropertyChanged(nameof(SelectedPickTool)); }
        }
                       
        private PartModel selectedPickListPart;
        public PartModel SelectedPickListPart
        {
            get { return selectedPickListPart; }
            set { selectedPickListPart = value; OnPropertyChanged(nameof(SelectedPickListPart)); }
        }
        
        /* Cassettes that are installed */
        private CassetteModel selectedCassette;
        public CassetteModel SelectedCassette
        {
            get { return selectedCassette; }
            set { selectedCassette = value; OnPropertyChanged(nameof(SelectedCassette)); }
        }
        
        /* Current machine position - needed because serial port makes changes here */
        private Position3D current = new Position3D();
        public Position3D Current
        {
            get { return current; }
            set { current = value; OnPropertyChanged(nameof(Current)); }
        }
                
        private double currentA = 0;
        public double CurrentA
        {
            get { return currentA; }
            set { currentA = value; OnPropertyChanged(nameof(CurrentA)); }
        }
        private double currentB = 0;
        public double CurrentB
        {
            get { return currentB; }
            set { currentB = value; OnPropertyChanged(nameof(CurrentB)); }
        }
        private double currentP = 0;
        public double CurrentP
        {
            get { return currentP; }
            set { currentP = value; OnPropertyChanged(nameof(CurrentP)); }
        }

        private AreaDefinition currentArea = new AreaDefinition(Constants.AREA_UNKNOWN,new Polygon());
        public AreaDefinition CurrentArea
        {
            get { return currentArea; }
            set { currentArea = value; OnPropertyChanged(nameof(CurrentArea)); } //Notify listeners
        }

        /* Hardware Components */
        public void backIlluminatorActive(bool value)
        {
            if (isIlluminatorActive != value) { isIlluminatorActive = value; OnPropertyChanged(nameof(IsIlluminatorActive)); }
        }
        private bool isIlluminatorActive = false;
        public bool IsIlluminatorActive
        {
            get { return isIlluminatorActive; }
            set { if (isIlluminatorActive != value) { isIlluminatorActive = value; Messages.Add(GCommand.G_EnableIlluminator(value)); OnPropertyChanged(nameof(IsIlluminatorActive)); } }
        }

        public void backCalIlluminatorActive(bool value)
        {
            if (isCalIlluminatorActive != value) { isCalIlluminatorActive = value; OnPropertyChanged(nameof(IsCalIlluminatorActive)); } 
        } 
        private bool isCalIlluminatorActive = false;
        public bool IsCalIlluminatorActive
        {
            get { return isCalIlluminatorActive; }
            set { if (isCalIlluminatorActive != value) { isCalIlluminatorActive = value; Messages.Add(GCommand.G_EnableCalIlluminator(value)); OnPropertyChanged(nameof(IsCalIlluminatorActive)); } }
        }

        public void backPumpActive(bool value)
        {
            if (isPumpActive != value) { isPumpActive = value; OnPropertyChanged(nameof(IsPumpActive)); }
        }
        private bool isPumpActive = false;
        public bool IsPumpActive
        {
            get { return isPumpActive; }
            set { if (isPumpActive == value) return; isPumpActive = value; Messages.Add(GCommand.G_EnablePump(value)); OnPropertyChanged(nameof(IsPumpActive)); }
        }

        public void backValveActive(bool value)
        {
            if (isValveVacuumActive != value) { isValveVacuumActive = value; OnPropertyChanged(nameof(IsValveVacuumActive)); }
        }
        private bool isValveVacuumActive = false;
        public bool IsValveVacuumActive
        {
            get { return isValveVacuumActive; }
            set { if (isValveVacuumActive == value) return; isValveVacuumActive = value; Messages.Add(GCommand.G_EnableVacuum(value)); OnPropertyChanged(nameof(IsValveVacuumActive)); }
        }

        public void backToolStorageOpen(bool value)
        {
            if (isToolStorageOpen != value) { isToolStorageOpen = value; OnPropertyChanged(nameof(IsToolStorageOpen)); }
        }
        
        private bool isToolStorageOpen = false;
        public bool IsToolStorageOpen
        {
            get { return isToolStorageOpen; }
            set { if (isToolStorageOpen == value) return; isToolStorageOpen = value; Messages.Add(GCommand.G_OpenToolStorage(value)); OnPropertyChanged(nameof(IsToolStorageOpen)); }
        }

        private bool isPreviewNoVac = false;
        public bool IsPreviewNoVac
        {
            get { return isPreviewNoVac; }
            set { isPreviewNoVac = value; OnPropertyChanged(nameof(IsPreviewNoVac)); }
        }

        private bool isPreviewNoAdv = false;
        public bool IsPreviewNoAdv
        {
            get { return isPreviewNoAdv; }
            set { isPreviewNoAdv = value; OnPropertyChanged(nameof(IsPreviewNoAdv)); }
        }


        private int rxMessageCount = 0;
        public int RxMessageCount
        {
            get { return rxMessageCount; }
            set { rxMessageCount = value; OnPropertyChanged(nameof(RxMessageCount)); }
        }

        private bool isMachineInMotion = false;
        public bool IsMachineInMotion
        {
            get { return isMachineInMotion; }
            set { isMachineInMotion = value; OnPropertyChanged(nameof(IsMachineInMotion)); }
        }

        /* Limit Switches */
        private bool isZProbeAtLimit = false;
        public bool IsZProbeAtLimit
        {
            get { return isZProbeAtLimit; }
            set { isZProbeAtLimit = value; OnPropertyChanged(nameof(IsZProbeAtLimit)); }
        }
            

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

       
        private void UpdateCurrentArea(object sender, PropertyChangedEventArgs e)
        {
            /*------------------------------------------------------------------------
             * This function updates properties in various objects based on movement
             * Movements set the camera, but only when the Region changes
             * ----------------------------------------------------------------------*/

            if (sender.Equals(Current))
            {
                Point testPoint = new Point(Current.X, Current.Y);
                foreach (var area in Settings.Areas.Skip(1))
                {
                    List<Point> polygonPoints = null;

                    // Ensure access to Polygon.Points on the UI thread
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        polygonPoints = new List<Point>(area.Poly.Points);
                    });

                    if (polygonPoints != null && PolygonHelper.Contains(polygonPoints, testPoint))
                    {
                        if (CurrentArea != area)
                        {
                            Debug.WriteLine($" Entered Area: {area.Name}");
                            // Set Imager Settings
                            if(area.ImageSettings != null)
                                downCamera.Settings = area.ImageSettings.Clone();
                            // Toggle the image processing if we're in rhe right area
                            if (area.Name == Constants.AREA_UPPER_CAL_NAME)
                                upCamera.StartWorker();
                            else
                                upCamera.StopWorker();
                            CurrentArea = area;
                            return;
                        }
                    }
                }
            }
        }

        private MachineModel()
        {
            Messages = new ObservableCollection<MachineMessage>();
            current.PropertyChanged += UpdateCurrentArea;

            string appDataPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
            try
            {
                using (StreamReader file = File.OpenText(appDataPath + "\\" + Constants.SETTINGS_FILE_NAME))
                {
                    JsonSerializer serializer = new JsonSerializer();
                    Settings = ((SettingsModel)serializer.Deserialize(file, typeof(SettingsModel)));
                    Debug.WriteLine("Loaded Settings from " + appDataPath + "\\" + Constants.SETTINGS_FILE_NAME + " LastProjectFile=" + (Settings.LastProjectFile ?? "(null)"));
                    //Settings.SetDefaultAreas();
                }
            }
            catch(Exception e)
            {
                Debug.WriteLine("Error file: " + appDataPath + "\\" + Constants.SETTINGS_FILE_NAME + " Err: " + e.ToString());
                Settings = new SettingsModel();
                Settings.SetDefaultAreas();
            }
                                             
            
            List<VideoDeviceInfo> videoDevices = DeviceEnumerator.GetVideoDevices();
            int downIndex = DeviceEnumerator.ResolveCameraIndex(videoDevices, Settings.DownCameraPath, Settings.DownCameraName, Settings.DownCameraIndex);
            int upIndex = DeviceEnumerator.ResolveCameraIndex(videoDevices, Settings.UpCameraPath, Settings.UpCameraName, Settings.UpCameraIndex);
            downCamera = new CameraModel(downIndex, this);
            downCamera.StartWorker();
            upCamera = new CameraModel(upIndex, this);
            // Let the Area Manager Start/Stop this Camera

            appDataPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
            Directory.CreateDirectory(appDataPath);

            try
            {
                using (StreamReader file = File.OpenText(appDataPath + "\\" + Constants.CALIBRATION_FILE_NAME))
                {
                    JsonSerializer serializer = new JsonSerializer();
                    Cal = ((CalibrationModel)serializer.Deserialize(file, typeof(CalibrationModel)));
                }
            }
            catch (Exception e)
            {
                Debug.WriteLine("Error file: " + appDataPath + "\\" + Constants.CALIBRATION_FILE_NAME + " Err: " + e.ToString());
                Cal = new CalibrationModel();
            }
        }

        public void ApplyDeviceSettings()
        {
            List<VideoDeviceInfo> videoDevices = DeviceEnumerator.GetVideoDevices();
            int downIndex = DeviceEnumerator.ResolveCameraIndex(videoDevices, Settings.DownCameraPath, Settings.DownCameraName, Settings.DownCameraIndex);
            int upIndex = DeviceEnumerator.ResolveCameraIndex(videoDevices, Settings.UpCameraPath, Settings.UpCameraName, Settings.UpCameraIndex);
            downCamera?.Reopen(downIndex);
            upCamera?.Reopen(upIndex);
            Serial?.RequestReconnect();
        }

        public static MachineModel Instance
        {
            get { return lazy.Value; }
        }
    }
}
