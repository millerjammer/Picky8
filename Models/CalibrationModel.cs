using Newtonsoft.Json;
using OpenCvSharp;
using System.ComponentModel;

namespace Picky8
{
    public class CalibrationModel : INotifyPropertyChanged
    {
        private CalTargetModel target = new CalTargetModel ();
        public CalTargetModel Target
        {
            get { return target; }
            set { target = value; OnPropertyChanged(nameof(Target)); }
        }
        
        /* Used to calculate mm/pixel and different Z using similar triangles */
        private Position3D mmPerPixUpper = new Position3D(Constants.DEFAULT_MM_PER_PIXEL, Constants.DEFAULT_MM_PER_PIXEL);
        public Position3D MMPerPixUpper
        {
            get { return mmPerPixUpper; }
            set { mmPerPixUpper = value; OnPropertyChanged(nameof(MMPerPixUpper)); }
        }

        private Position3D mmPerPixLower = new Position3D(Constants.DEFAULT_MM_PER_PIXEL, Constants.DEFAULT_MM_PER_PIXEL);
        public Position3D MMPerPixLower
        {
            get { return mmPerPixLower; }
            set { mmPerPixLower = value; OnPropertyChanged(nameof(MMPerPixLower)); }
        }

        private Position3D mmPerPixUpCam = new Position3D(Constants.DEFAULT_MM_PER_PIXEL, Constants.DEFAULT_MM_PER_PIXEL);
        public Position3D MMPerPixUpCam
        {
            get { return mmPerPixUpCam; }
            set { mmPerPixUpCam = value; OnPropertyChanged(nameof(MMPerPixUpCam)); }
        }
        
        private Position3D toolUpCamOrigin = new Position3D { X = Constants.DEFAULT_UPCAM_ORIGIN_X, Y = Constants.DEFAULT_UPCAM_ORIGIN_Y };
        public Position3D ToolUpCamOrigin
        {
            get { return toolUpCamOrigin; }
            set { toolUpCamOrigin = value; OnPropertyChanged(nameof(ToolUpCamOrigin)); }
        }

        private Position3D camToTarget = new Position3D();
        public Position3D CamToTarget
        {
            get { return camToTarget; }
            set { camToTarget = value; OnPropertyChanged(nameof(CamToTarget)); }
        }

        private Position3D toolToTarget = new Position3D();
        public Position3D ToolToTarget
        {
            get { return toolToTarget; }
            set { toolToTarget = value; OnPropertyChanged(nameof(ToolToTarget)); }
        }

        private Position3D toolOffset = new Position3D();
        public Position3D ToolOffset
        {
            get { return toolOffset; }
            set { toolOffset = value; OnPropertyChanged(nameof(ToolOffset)); }
        }

        /* Steps Per Unit */
        private double stepsPerUnitX;
        public double StepsPerUnitX
        {
            get { return stepsPerUnitX; }
            set { stepsPerUnitX = value; OnPropertyChanged(nameof(StepsPerUnitX)); }
        }

        private double stepsPerUnitY;
        public double StepsPerUnitY
        {
            get { return stepsPerUnitY; }
            set { stepsPerUnitY = value; OnPropertyChanged(nameof(StepsPerUnitY)); }
        }

        private double stepsPerUnitZ;
        public double StepsPerUnitZ
        {
            get { return stepsPerUnitZ; }
            set { stepsPerUnitZ = value; OnPropertyChanged(nameof(StepsPerUnitZ)); }
        }

        private double stepsPerUnitA;
        public double StepsPerUnitA
        {
            get { return stepsPerUnitA; }
            set { stepsPerUnitA = value; OnPropertyChanged(nameof(StepsPerUnitA)); }
        }

        public Position3D GetCameraToHeadOffset()
        {
            /*--------------------------------------------------------------
             * Camera-to-head XY used for tool attach/return and probing.
             * Prefer the calibrated CamToTarget / ToolToTarget pair.
             * Fall back to the mechanical constants when that pair is unset.
             * ------------------------------------------------------------*/
            double x = ToolToTarget.X - CamToTarget.X;
            double y = ToolToTarget.Y - CamToTarget.Y;
            if (Math.Abs(x) < 0.001 && Math.Abs(y) < 0.001)
                return new Position3D(Constants.CAMERA_TO_HEAD_OFFSET_X_MM, Constants.CAMERA_TO_HEAD_OFFSET_Y_MM);
            return new Position3D(x, y);
        }

        private double calculatedStepsPerUnitX;
        public double CalculatedStepsPerUnitX
        {
            get { return calculatedStepsPerUnitX; }
            set { calculatedStepsPerUnitX = value; OnPropertyChanged(nameof(CalculatedStepsPerUnitX)); }
        }

        private double calculatedStepsPerUnitY;
        public double CalculatedStepsPerUnitY
        {
            get { return calculatedStepsPerUnitY; }
            set { calculatedStepsPerUnitY = value; OnPropertyChanged(nameof(CalculatedStepsPerUnitY)); }
        }

        private double calculatedStepsPerUnitZ;
        public double CalculatedStepsPerUnitZ
        {
            get { return calculatedStepsPerUnitZ; }
            set { calculatedStepsPerUnitZ = value; OnPropertyChanged(nameof(CalculatedStepsPerUnitZ)); }
        }
       
        private string upCamTemplateFileName;
        public string UpCamTemplateFileName
        {
            get { return upCamTemplateFileName; }
            set { upCamTemplateFileName = value; OnPropertyChanged(nameof(UpCamTemplateFileName)); }
        }

        public CameraSettings upCamSettings { get; set; }

        [JsonIgnore]
        public Mat upCamTemplate;
         

        [JsonIgnore]
        private bool isPreviewUpperTargetActive = false;
        [JsonIgnore]
        public bool IsPreviewUpperTargetActive
        {
            get { return isPreviewUpperTargetActive; }
            set {
                MachineModel machine = MachineModel.Instance;
                machine.downCamera.IsTemplatePreviewActive = value; 
                isPreviewUpperTargetActive = value;
                if (value)
                {
                    IsPreviewLowerTargetActive = false; IsPreviewGridActive = false;
                    Target.QueueCalTargetSearch(Target.UpperTemplateFileName, Target.ActualLocUpper, Target.upperSettings, null, 6.0);
                }
                OnPropertyChanged(nameof(IsPreviewUpperTargetActive)); }
        }

        [JsonIgnore]
        private bool isPreviewLowerTargetActive = false;
        [JsonIgnore]
        public bool IsPreviewLowerTargetActive
        {
            get { return isPreviewLowerTargetActive; }
            set {
                MachineModel machine = MachineModel.Instance;
                machine.downCamera.IsTemplatePreviewActive = value;
                isPreviewLowerTargetActive = value;
                if (value)
                {
                    IsPreviewUpperTargetActive = false; IsPreviewGridActive = false;
                    Target.QueueCalTargetSearch(Target.LowerTemplateFileName, Target.ActualLocLower, Target.lowerSettings, null, 5);
                }
                OnPropertyChanged(nameof(IsPreviewLowerTargetActive)); }
        }

        [JsonIgnore]
        private bool isPreviewGridActive = false;
        [JsonIgnore]
        public bool IsPreviewGridActive
        {
            get { return isPreviewGridActive; }
            set {
                MachineModel machine = MachineModel.Instance;
                machine.downCamera.IsTemplatePreviewActive = value;
                isPreviewGridActive = value;
                if (value)
                {
                    Target.QueueCalTargetSearch(Target.GridTemplateFileName, Target.GridOrigin, Target.gridSettings, null, 2);
                    IsPreviewLowerTargetActive = false; IsPreviewUpperTargetActive = false;
                }
                OnPropertyChanged(nameof(IsPreviewGridActive));
            }
        }
             

        /*Calculated */
        public double DownCameraToItemX { get; set; }
        public double DownCameraToItemY { get; set; }
               
        private double downCameraToPickHeadX;
        public double PickHeadToCameraX 
        {
            get { return downCameraToPickHeadX; }
            set { downCameraToPickHeadX = value; OnPropertyChanged(nameof(PickHeadToCameraX)); }
        }

        private double downCameraToPickHeadY;
        public double PickHeadToCameraY
        {
            get { return downCameraToPickHeadY; }
            set { downCameraToPickHeadY = value; OnPropertyChanged(nameof(PickHeadToCameraY)); }
        }
               
                
        public CalibrationModel()
        {
            // Create Target
            Target = new CalTargetModel();
        }
            

        /* Calculate Values Based on Calibration */

        public (double xScale, double yScale) GetScaleMMPerPixAtZ(double z) {
            /*----------------------------------------------------------------------------------
             - Returns the scale in mm/pix at the given Z (in mm) requires the calibration has 
             - been performed. Uses linear interpolation.  z is physical distance camera-to-item
             - WITHOUT A TIP!  From ChatGPT
             -----------------------------------------------------------------------------------*/

            double delta_z = (mmPerPixLower.Z - mmPerPixUpper.Z);
            double slope_x = (mmPerPixLower.X - mmPerPixUpper.X) / delta_z;
            double mmPerPixX = MMPerPixUpper.X + (slope_x * (z - mmPerPixUpper.Z));

            double slope_y = (mmPerPixLower.Y - mmPerPixUpper.Y) / delta_z;
            double mmPerPixY = MMPerPixUpper.Y + (slope_y * (z - mmPerPixUpper.Z));
                       
            return (mmPerPixX, mmPerPixY);
        }

        public OpenCvSharp.Rect GetQRCodeROI()
        {
            /*------------------------------------------------------------------------------------
             * Returns the roi, in pixels based on current position and defined QR code region.
             * The defined region and the current position is in pixels.  If the pixel calculation
             * is beyond the limits of the frame the Rect is bounded at the frame edge.  Also uses
             * scale at the given Z.  Yes, lots going on here!
             * -----------------------------------------------------------------------------------*/

            MachineModel machine = MachineModel.Instance;
            var area = machine.Settings.GetArea(Constants.AREA_FEEDER_QR_NAME);
            var scale = GetScaleMMPerPixAtZ(area.Center.Z);

            int x = 0;

            double y_mm = machine.Current.Y - area.Bounds.Y; 
            double y_pix = y_mm / scale.yScale;
            int y = (y_pix > Constants.CAMERA_FRAME_HEIGHT) ? 0 : (int)((Constants.CAMERA_FRAME_HEIGHT / 2 ) - y_pix);

            int width = Constants.CAMERA_FRAME_WIDTH;

            double height_mm = area.Bounds.Height;
            double height_pix = height_mm / scale.yScale;
            int height = ((height_pix + y) > Constants.CAMERA_FRAME_HEIGHT) ? Constants.CAMERA_FRAME_HEIGHT - y : (int)height_pix;

            OpenCvSharp.Rect rect = new Rect(x, y, width, height);
            
            return rect;
        }

        /* Default Send Notification boilerplate - properties that notify use OnPropertyChanged */
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

    }
}
