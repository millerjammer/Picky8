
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
       
        /* Calibration */
        public CalibrationModel Cal { get; set; }
              
        /* Settings */
        public SettingsModel Settings { get; set; }

        /* Cameras */
        public CameraModel downCamera { get; set; }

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
                       
        private PartModel _selectedPickListPart;
        public PartModel selectedPickListPart
        {
            get { return _selectedPickListPart; }
            set { _selectedPickListPart = value; OnPropertyChanged(nameof(selectedPickListPart)); }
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
        private bool isIlluminatorActive = false;
        public bool IsIlluminatorActive
        {
            get { return isIlluminatorActive; }
            set { if(isIlluminatorActive == value) return; isIlluminatorActive = value; Messages.Add(GCommand.G_EnableIlluminator(value));  OnPropertyChanged(nameof(IsIlluminatorActive)); }
        }

        private bool isUpIlluminatorActive = false;
        public bool IsUpIlluminatorActive
        {
            get { return isUpIlluminatorActive; }
            set { isUpIlluminatorActive = value; OnPropertyChanged(nameof(IsUpIlluminatorActive)); }
        }

        private bool isPumpActive = false;
        public bool IsPumpActive
        {
            get { return isPumpActive; }
            set { if (isPumpActive == value) return; isPumpActive = value; Messages.Add(GCommand.G_EnablePump(value)); OnPropertyChanged(nameof(IsPumpActive)); }
        }

        private bool isValveActive = false;
        public bool IsValveActive
        {
            get { return isValveActive; }
            set { if (isValveActive == value) return; isValveActive = value; Messages.Add(GCommand.G_EnableValve(value)); OnPropertyChanged(nameof(IsValveActive)); }
        }

        private bool isToolStorageOpen = false;
        public bool IsToolStorageOpen
        {
            get { return isToolStorageOpen; }
            set { if (isToolStorageOpen == value) return; isToolStorageOpen = value; Messages.Add(GCommand.G_OpenToolStorage(value)); OnPropertyChanged(nameof(IsToolStorageOpen)); }
        }

        private bool isCameraCalibrated = false;
        public bool IsCameraCalibrated
        {
            get { return isCameraCalibrated; }
            set { isCameraCalibrated = value; OnPropertyChanged(nameof(IsCameraCalibrated)); }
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
                        if(CurrentArea != area)
                        { 
                            Debug.WriteLine($"Entered Area: {area.Name}");
                            CurrentArea = area;
                        }
                        if (area.ImageSettings != null) { 
                            if (downCamera.Settings != area.ImageSettings) // Only update if it's a new area
                            {
                                downCamera.Settings = area.ImageSettings;
                            }
                        }
                        return;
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
                    Debug.WriteLine("Loaded Settings...");
                    //Settings.SetDefaultAreas();
                }
            }
            catch(Exception e)
            {
                Debug.WriteLine("Error file: " + appDataPath + "\\" + Constants.SETTINGS_FILE_NAME + " Err: " + e.ToString());
                Settings = new SettingsModel();
                Settings.SetDefaultAreas();
            }
                                             
            
            downCamera = new CameraModel(Constants.DOWN_CAMERA_INDEX, this);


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

        public static MachineModel Instance
        {
            get { return lazy.Value; }
        }
     
      
      
        public bool AddFeederPickToQueue(FeederModel feeder)
        {
            MachineModel machine = MachineModel.Instance;
            //Go to FeederModel Origin
            Messages.Add(GCommand.SetCameraManualFocus(downCamera, true, Constants.FOCUS_FEEDER_QR_CODE));
            Messages.Add(GCommand.G_SetPosition(feeder.Origin.X, feeder.Origin.Y, 0, 0, 0));
            Messages.Add(GCommand.G_FinishMoves());
            Messages.Add(GCommand.SetCameraManualFocus(downCamera, true, Constants.FOCUS_FEEDER_PART));
            //Messages.Add(GCommand.OpticallyAlignToPart(feeder));
            Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
            //Messages.Add(GCommand.OffsetCameraToPick(FeederModel.Part, machine.selectedPickTool.TipOffsetLower.BestCircle.Z + 2.0));
            Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
            Messages.Add(GCommand.G_ProbeZ(Constants.PART_NOMINAL_Z_DRIVE_MM));
            Messages.Add(GCommand.G_FinishMoves());
            //Messages.Add(GCommand.G_EnablePump(true));
            //Messages.Add(GCommand.G_EnableValve(false));
            Messages.Add(GCommand.Delay(100));
            Messages.Add(GCommand.G_SetZPosition(0));
            Messages.Add(GCommand.G_FinishMoves());
            return true;
        }

        public bool AddPartPlacementToQueue(PartModel part)
        {
            MachineModel machine = MachineModel.Instance;
            /* Sets PLACE location */
            //double part_x = Board.PcbOriginX + (Convert.ToDouble(part.CenterX) * Constants.MIL_TO_MM);
            //double part_y = Board.PcbOriginY + (Convert.ToDouble(part.CenterY) * Constants.MIL_TO_MM);
            //Messages.Add(GCommand.G_SetXYPosition(part_x, part_y));
            //Messages.Add(GCommand.OffsetCameraToPick(Part, machine.selectedPickTool.TipOffsetLower.BestCircle.Z - 2.0));
            Messages.Add(GCommand.G_SetXYPosition(0, 0));
            Messages.Add(GCommand.G_SetRotation(Convert.ToDouble(part.Rotation)));
            Messages.Add(GCommand.G_FinishMoves());
            Messages.Add(GCommand.G_ProbeZ(Constants.PCB_NOMINAL_Z_DRIVE_MM));
            Messages.Add(GCommand.G_FinishMoves());
            Messages.Add(GCommand.G_EnablePump(false));
            Messages.Add(GCommand.G_EnableValve(false));
            Messages.Add(GCommand.Delay(10));
            Messages.Add(GCommand.G_SetZPosition(0));
            return true;
        }
    }
}
