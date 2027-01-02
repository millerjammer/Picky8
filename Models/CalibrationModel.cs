using Newtonsoft.Json;
using OpenCvSharp;
using Picky8.Models;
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

        public bool UsesFallbackCameraToHeadOffset()
        {
            double x = ToolToTarget.X - CamToTarget.X;
            double y = ToolToTarget.Y - CamToTarget.Y;
            return Math.Abs(x) < 0.001 && Math.Abs(y) < 0.001;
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

        public double UpCamRotationDeg { get; set; }
        public bool UpCamRotationSaved { get; set; }
        public bool UpCamPixelMapSaved { get; set; }
        public double UpCamMapA { get; set; }
        public double UpCamMapB { get; set; }
        public double UpCamMapC { get; set; }
        public double UpCamMapD { get; set; }
        public string ZProbeSavedAt { get; set; }
        public string XyStepsSavedAt { get; set; }
        public string UpCamScaleSavedAt { get; set; }
        public string RunoutSavedAt { get; set; }
        public string CamToolSavedAt { get; set; }
        public string VerifySavedAt { get; set; }
        public double ZProbeMean { get; set; }
        public double ZProbeSpread { get; set; }
        public string ZProbeResult { get; set; }
        public string XyStepsResult { get; set; }
        public string UpCamScaleResult { get; set; }
        public string RunoutResult { get; set; }
        public string CamToolResult { get; set; }
        public string VerifyResult { get; set; }

        [JsonIgnore] public List<double> ZProbeSamples { get; } = new List<double>();
        [JsonIgnore] public List<(double machineX, double machineY, double pixX, double pixY)> UpCamScaleSamples { get; } = new List<(double, double, double, double)>();
        [JsonIgnore] public List<Position3D> RunoutSamples { get; } = new List<Position3D>();
        [JsonIgnore] public double PendingZMean { get; set; }
        [JsonIgnore] public double PendingZSpread { get; set; }
        [JsonIgnore] public bool PendingZReady { get; set; }
        [JsonIgnore] public string PendingZResult { get; set; }
        [JsonIgnore] public double PendingScaleX { get; set; }
        [JsonIgnore] public double PendingScaleY { get; set; }
        [JsonIgnore] public double PendingScaleRotation { get; set; }
        [JsonIgnore] public double PendingScaleResidual { get; set; }
        [JsonIgnore] public bool PendingScaleReady { get; set; }
        [JsonIgnore] public string PendingScaleResult { get; set; }
        [JsonIgnore] public double PendingRunoutCenterX { get; set; }
        [JsonIgnore] public double PendingRunoutCenterY { get; set; }
        [JsonIgnore] public double PendingRunoutRadius { get; set; }
        [JsonIgnore] public double PendingRunoutPhase { get; set; }
        [JsonIgnore] public double PendingLightingBias { get; set; }
        [JsonIgnore] public bool PendingRunoutReady { get; set; }
        [JsonIgnore] public string PendingRunoutResult { get; set; }
        [JsonIgnore] public PickToolModel PendingRunoutTool { get; set; }
        [JsonIgnore] public double CamToolTouchX { get; set; }
        [JsonIgnore] public double CamToolTouchY { get; set; }
        [JsonIgnore] public double CamToolContactX { get; set; }
        [JsonIgnore] public double CamToolContactY { get; set; }
        [JsonIgnore] public bool CamToolContactFound { get; set; }
        [JsonIgnore] public double CamToolCameraX { get; set; }
        [JsonIgnore] public double CamToolCameraY { get; set; }
        [JsonIgnore] public double CamToolMarkX { get; set; }
        [JsonIgnore] public double CamToolMarkY { get; set; }
        [JsonIgnore] public bool CamToolMarkFound { get; set; }
        [JsonIgnore] public double PendingCamToolX { get; set; }
        [JsonIgnore] public double PendingCamToolY { get; set; }
        [JsonIgnore] public bool PendingCamToolReady { get; set; }
        [JsonIgnore] public string PendingCamToolResult { get; set; }
        [JsonIgnore] public bool PendingVerifyReady { get; set; }
        [JsonIgnore] public string PendingVerifyResult { get; set; }
        [JsonIgnore] public double CamToolCommandedX { get; set; }
        [JsonIgnore] public double CamToolCommandedY { get; set; }
        [JsonIgnore] public double CamToolOffsetX { get; set; }
        [JsonIgnore] public double CamToolOffsetY { get; set; }
        [JsonIgnore] public string CamToolOffsetSource { get; set; }
        [JsonIgnore] public double CamToolTargetX { get; set; }
        [JsonIgnore] public double CamToolTargetY { get; set; }
        [JsonIgnore] public double CamToolUpCamX { get; set; }
        [JsonIgnore] public double CamToolUpCamY { get; set; }
        [JsonIgnore] public double CamToolHeadX { get; set; }
        [JsonIgnore] public double CamToolHeadY { get; set; }
        [JsonIgnore] public double CamToolGuessX { get; set; }
        [JsonIgnore] public double CamToolGuessY { get; set; }
        [JsonIgnore] public bool CamToolAngleDone { get; set; }
        [JsonIgnore] public bool CamToolAverageOppositeAngles { get; set; }
        [JsonIgnore] public int CamToolIterations { get; set; }
        [JsonIgnore] public double CamToolResidualMm { get; set; }
        [JsonIgnore] public string CamToolWarning { get; set; }
        [JsonIgnore] public List<Position3D> CamToolHeadSamples { get; } = new List<Position3D>();
        [JsonIgnore] public OpenCvSharp.Mat CamToolTemplate { get; set; }
        [JsonIgnore] public Position3D CamToolTemplateHit { get; set; } = new Position3D();

        private string zStepColor = "LightGray";
        public string ZStepColor { get { return zStepColor; } set { zStepColor = value; OnPropertyChanged(nameof(ZStepColor)); } }
        private string zStepTip = "Z probe repeatability has not been run.";
        public string ZStepTip { get { return zStepTip; } set { zStepTip = value; OnPropertyChanged(nameof(ZStepTip)); } }
        private string xyStepColor = "LightGray";
        public string XyStepColor { get { return xyStepColor; } set { xyStepColor = value; OnPropertyChanged(nameof(XyStepColor)); } }
        private string xyStepTip = "XY steps have not been saved.";
        public string XyStepTip { get { return xyStepTip; } set { xyStepTip = value; OnPropertyChanged(nameof(XyStepTip)); } }
        private string scaleStepColor = "LightGray";
        public string ScaleStepColor { get { return scaleStepColor; } set { scaleStepColor = value; OnPropertyChanged(nameof(ScaleStepColor)); } }
        private string scaleStepTip = "Up-camera scale at the sheet has not been saved.";
        public string ScaleStepTip { get { return scaleStepTip; } set { scaleStepTip = value; OnPropertyChanged(nameof(ScaleStepTip)); } }
        private string runoutStepColor = "LightGray";
        public string RunoutStepColor { get { return runoutStepColor; } set { runoutStepColor = value; OnPropertyChanged(nameof(RunoutStepColor)); } }
        private string runoutStepTip = "Tool runout has not been saved.";
        public string RunoutStepTip { get { return runoutStepTip; } set { runoutStepTip = value; OnPropertyChanged(nameof(RunoutStepTip)); } }
        private string camToolStepColor = "LightGray";
        public string CamToolStepColor { get { return camToolStepColor; } set { camToolStepColor = value; OnPropertyChanged(nameof(CamToolStepColor)); } }
        private string camToolStepTip = "Camera-to-tool offset has not been saved.";
        public string CamToolStepTip { get { return camToolStepTip; } set { camToolStepTip = value; OnPropertyChanged(nameof(CamToolStepTip)); } }
        private string verifyStepColor = "LightGray";
        public string VerifyStepColor { get { return verifyStepColor; } set { verifyStepColor = value; OnPropertyChanged(nameof(VerifyStepColor)); } }
        private string verifyStepTip = "Pick verification has not been run.";
        public string VerifyStepTip { get { return verifyStepTip; } set { verifyStepTip = value; OnPropertyChanged(nameof(VerifyStepTip)); } }

        public void RefreshStepStatus()
        {
            SetStep(string.IsNullOrWhiteSpace(ZProbeSavedAt), PendingZReady, ZProbeResult ?? PendingZResult, "Run 5 sheet probes and save the mean.", v => ZStepColor = v, t => ZStepTip = t);
            SetStep(string.IsNullOrWhiteSpace(XyStepsSavedAt), CalculatedStepsPerUnitX > 0, XyStepsResult, "Measure the grid baseline and apply M92.", v => XyStepColor = v, t => XyStepTip = t);
            SetStep(!UpCamRotationSaved, PendingScaleReady, UpCamScaleResult ?? PendingScaleResult, "Touch the sheet at several XY points and save scale and rotation.", v => ScaleStepColor = v, t => ScaleStepTip = t);
            PickToolModel tool = MachineModel.Instance.AttachedTool ?? MachineModel.Instance.SelectedPickTool;
            bool runoutSaved = tool != null && tool.RunoutSaved;
            SetStep(!runoutSaved, PendingRunoutReady, tool?.RunoutResult ?? PendingRunoutResult, "Select a tool, then touch the sheet every 45 degrees.", v => RunoutStepColor = v, t => RunoutStepTip = t);
            bool camSaved = tool != null && tool.CamToToolSaved;
            SetStep(!camSaved, PendingCamToolReady, tool?.CamToToolResult ?? PendingCamToolResult, "Touch the sheet, then locate the same mark with the down camera.", v => CamToolStepColor = v, t => CamToolStepTip = t);
            SetStep(string.IsNullOrWhiteSpace(VerifySavedAt), PendingVerifyReady, VerifyResult ?? PendingVerifyResult, "Save Z, scale, runout, and camera-to-tool, then verify.", v => VerifyStepColor = v, t => VerifyStepTip = t);
            OnPropertyChanged(nameof(ZProbeResult));
            OnPropertyChanged(nameof(UpCamScaleResult));
            OnPropertyChanged(nameof(RunoutResult));
            OnPropertyChanged(nameof(CamToolResult));
            OnPropertyChanged(nameof(VerifyResult));
            OnPropertyChanged(nameof(PendingZResult));
            OnPropertyChanged(nameof(PendingScaleResult));
            OnPropertyChanged(nameof(PendingRunoutResult));
            OnPropertyChanged(nameof(PendingCamToolResult));
            OnPropertyChanged(nameof(PendingVerifyResult));
            if (string.IsNullOrWhiteSpace(PendingZResult)) PendingZResult = ZProbeResult;
            if (string.IsNullOrWhiteSpace(PendingScaleResult)) PendingScaleResult = UpCamScaleResult;
            if (string.IsNullOrWhiteSpace(PendingRunoutResult)) PendingRunoutResult = RunoutResult;
            if (string.IsNullOrWhiteSpace(PendingCamToolResult)) PendingCamToolResult = CamToolResult;
            if (string.IsNullOrWhiteSpace(PendingVerifyResult)) PendingVerifyResult = VerifyResult;
            OnPropertyChanged(nameof(PendingZResult));
            OnPropertyChanged(nameof(PendingScaleResult));
            OnPropertyChanged(nameof(PendingRunoutResult));
            OnPropertyChanged(nameof(PendingCamToolResult));
            OnPropertyChanged(nameof(PendingVerifyResult));
        }

        private static void SetStep(bool missingSave, bool pending, string result, string missingTip, Action<string> setColor, Action<string> setTip)
        {
            if (!missingSave)
            {
                setColor("LightGreen");
                setTip(string.IsNullOrWhiteSpace(result) ? "Saved." : result);
            }
            else if (pending)
            {
                setColor("LightYellow");
                setTip((result ?? "Result ready.") + " Review the residual, then Save.");
            }
            else
            {
                setColor("Orange");
                setTip(missingTip);
            }
        }

        /* Default Send Notification boilerplate - properties that notify use OnPropertyChanged */
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

    }
}
