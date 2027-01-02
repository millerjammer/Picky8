using OpenCvSharp;
using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Reflection.PortableExecutable;
using System.Runtime.Serialization;
using Picky8.Utilities;
using Picky8.Dialogs;
using Picky8.ViewModels;
using Newtonsoft.Json;
using System.Drawing.Printing;
using System.Windows;
using static Picky8.MachineMessage;

namespace Picky8.Models
{
    public class TipStyle
    {
        public string TipName { get; set; }
        public double TipDia { get; set; }
        public TipStyle(string name, double diameter_mm)
        {
            TipName = name;
            TipDia = diameter_mm;
        }
    }

    public class PickToolModel : INotifyPropertyChanged
    {
        MachineModel machine = MachineModel.Instance;

        public enum TipStates { UNKNOWN, LOADED, READY, STORED, ERROR }
        private static readonly Dictionary<TipStates, string> stateColorMap = new()
{           { TipStates.UNKNOWN, "LightGray" },
            { TipStates.LOADED, "LightBlue" },
            { TipStates.READY, "LightGreen" },
            { TipStates.STORED, "LightGray" },
            { TipStates.ERROR, "IndianRed" }
        };

        public string StateColor
        {
            get
            {
                if (!CalibrationValid)
                    return "Orange";
                if (stateColorMap.TryGetValue(state, out string color) && !string.IsNullOrWhiteSpace(color))
                    return color;
                return "LightGray";
            }
        }

        private TipStates state;
        public TipStates State
        {
            get { return state; }
            set {
                state = value;
                if (state == TipStates.READY || state == TipStates.LOADED)
                    machine.AttachedTool = this;
                else if (state == TipStates.UNKNOWN || state == TipStates.STORED)
                    machine.AttachedTool = null;
                OnPropertyChanged(nameof(State));
                OnPropertyChanged(nameof(StateColor));
                OnPropertyChanged(nameof(StatusTip));
            } //Notify listeners
        }

        public string StatusTip
        {
            get
            {
                if (!CalibrationValid)
                    return TipChanged ? "Tip changed - recalibrate" : "Tool not calibrated";
                if (State == TipStates.READY)
                    return "Tool ready.";
                if (State == TipStates.LOADED)
                    return "Tool loaded.";
                if (State == TipStates.STORED)
                    return "Tool stored.";
                if (State == TipStates.ERROR)
                    return "Tool error.";
                return "Tool not calibrated";
            }
        }


        public List<TipStyle> TipList { get; set; }
        private TipStyle selectedTip;
        public TipStyle SelectedTip
        {
            get { return selectedTip; }
            set
            {
                bool tipChanged = selectedTip != null && value != null && selectedTip.TipName != value.TipName;
                selectedTip = value;
                if (selectedTip != null)
                    Diameter = selectedTip.TipDia;
                if (tipChanged)
                    InvalidateCalibration(true);
                OnPropertyChanged(nameof(SelectedTip));
            }
        }

        private double diameter;
        public double Diameter
        {
            get
            {
                if (diameter > 0)
                    return diameter;
                return selectedTip?.TipDia ?? 1.2;
            }
            set
            {
                if (diameter == value)
                    return;
                diameter = value;
                InvalidateCalibration(true);
                OnPropertyChanged(nameof(Diameter));
            }
        }

        public string UniqueID { get; set; }

        private string description;
        public string Description
        {
            get { return description; }
            set { description = value; OnPropertyChanged(nameof(Description)); }
        }
      
        private Position3D toolStorage;
        public Position3D ToolStorage
        {
            get { return toolStorage; }
            set { toolStorage = value; OnPropertyChanged(nameof(ToolStorage)); }
        }

        private double length;
        public double Length
        {
            get { return length; }
            set
            {
                if (length == value)
                    return;
                length = value;
                if (length > 0)
                    InvalidateCalibration(true);
                OnPropertyChanged(nameof(Length));
            }
        }
        
        private PickToolCalPosition toolCal = new PickToolCalPosition();
        public PickToolCalPosition ToolCal
        {
            get
            {
                if (toolCal == null)
                    toolCal = new PickToolCalPosition();
                return toolCal;
            }
            set
            {
                toolCal = value ?? new PickToolCalPosition();
                OnPropertyChanged(nameof(ToolCal));
            }
        }
        
        public bool RunoutSaved { get; set; }
        public double RunoutCenterX { get; set; }
        public double RunoutCenterY { get; set; }
        public double RunoutRadiusPx { get; set; }
        public double RunoutPhaseDeg { get; set; }
        public string RunoutResult { get; set; } = "";
        public string RunoutSavedAt { get; set; } = "";
        public bool CamToToolSaved { get; set; }
        public double CamToToolX { get; set; }
        public double CamToToolY { get; set; }
        public bool TipOffsetSaved { get; set; }
        public double TipOffsetXmm { get; set; }
        public double TipOffsetYmm { get; set; }
        public string CamToToolResult { get; set; } = "";
        public string CamToToolSavedAt { get; set; } = "";
        public bool CalibrationValid { get; set; }
        public bool TipChanged { get; set; }
        private bool suppressCalibrationInvalidation = true;

        public PickToolModel(string name)
        {
            Description = name;

            /* If name is null - we're being deserialized - don't update UniqueID. */
            if (name != null)
            {
                UniqueID = DateTime.Now.ToString("HHmmss-dd-MM-yy");
            }
            ToolStorage = new Position3D();
            ToolCal = new PickToolCalPosition();
            state = TipStates.UNKNOWN;

            TipList = new List<TipStyle>
            {
                new TipStyle("28GA <Fine>", 1.2),
                new TipStyle("24GA <Small>", 1.5),
                new TipStyle("20GA <Medium>", 2.2),
                new TipStyle("18GA <Large>", 3.5),
            };
            SelectedTip = TipList.FirstOrDefault();
            Diameter = SelectedTip?.TipDia ?? 1.2;
            CalibrationValid = false;
            suppressCalibrationInvalidation = false;
        }

        public void InvalidateCalibration(bool tipChanged)
        {
            if (suppressCalibrationInvalidation)
                return;
            CalibrationValid = false;
            TipChanged = tipChanged;
            OnPropertyChanged(nameof(CalibrationValid));
            OnPropertyChanged(nameof(StateColor));
            OnPropertyChanged(nameof(StatusTip));
        }

        public void MarkCalibrationValid()
        {
            CalibrationValid = true;
            TipChanged = false;
            OnPropertyChanged(nameof(CalibrationValid));
            OnPropertyChanged(nameof(StateColor));
            OnPropertyChanged(nameof(StatusTip));
        }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            suppressCalibrationInvalidation = true;
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            // We have to manually set a combo box because the object reference is different on load
            if (TipList == null || TipList.Count == 0)
            {
                TipList = new List<TipStyle>
                {
                    new TipStyle("28GA <Fine>", 1.2),
                    new TipStyle("24GA <Small>", 1.5),
                    new TipStyle("20GA <Medium>", 2.2),
                    new TipStyle("18GA <Large>", 3.5),
                };
            }
            double savedDiameter = diameter;
            SelectedTip = TipList.FirstOrDefault(t => t.TipName == SelectedTip?.TipName) ?? TipList.FirstOrDefault();
            if (savedDiameter > 0)
                Diameter = savedDiameter;
            else             if (diameter <= 0)
                Diameter = SelectedTip?.TipDia ?? 1.2;
            if (!CalibrationValid && (TipOffsetSaved || CamToToolSaved || RunoutSaved))
                CalibrationValid = true;
            suppressCalibrationInvalidation = false;
            if (ToolStorage == null)
                ToolStorage = new Position3D();
            EnsureCalibration();

            double height = Constants.CAMERA_FRAME_HEIGHT/2;
            double width = Constants.CAMERA_FRAME_WIDTH/2;
            double x = (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2);
            double y = (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2);
            ToolCal.toolROI = new OpenCvSharp.Rect((int)x, (int)y, (int)width, (int)height);
        }

        /* Default Send Notification boilerplate - properties that notify use OnPropertyChanged */
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void EnsureCalibration()
        {
            if (toolCal == null)
                toolCal = new PickToolCalPosition();
            if (toolCal.TipPoints == null)
                toolCal.TipPoints = new List<Position3D>();
            if (toolCal.CalCircle == null)
                toolCal.CalCircle = new Position3D();
            RunoutResult ??= "";
            RunoutSavedAt ??= "";
            CamToToolResult ??= "";
            CamToToolSavedAt ??= "";
        }

        public void Rename()
        {
            var dialog = new EditDialog();
            dialog.DataContext = new DialogViewModel
            {
                Title = "Rename Tool",
                BodyMessage = "Enter a new name for the tool:",
                InputText = Description,
                Button1Text = "OK",
                Button2Text = "Cancel",
                Button1Command = new RelayCommand(() => dialog.DialogResult = true),
                Button2Command = new RelayCommand(() => dialog.DialogResult = false),
            };
            dialog.Owner = Application.Current.Windows.OfType<System.Windows.Window>().SingleOrDefault(w => w.IsActive);
            dialog.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;

            if (dialog.ShowDialog() == true)
            {
                if (dialog.DataContext is DialogViewModel vm)
                {
                    Description = vm.InputText;
                }
            }
        }

        public void PreviewCalibrateTool(ToolsTabViewModel exitPreview)
        {
            /*--------------------------------------------------------------
             * Called by GUI to preview calibrationl. Used to test tracking  
             * ------------------------------------------------------------*/

            MachineModel machine = MachineModel.Instance;
            double offset_to_head_x = Constants.CAMERA_TO_HEAD_OFFSET_X_MM;
            double offset_to_head_y = Constants.CAMERA_TO_HEAD_OFFSET_Y_MM;
            Mat template = ImageFile.TryRead(ToolCal.ToolTemplateFileName);
            if (template == null)
                return;
            Position3D calPixPos = new Position3D();
           
            // Down Camera
            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_EnableCalIlluminator(true));
            machine.Messages.Add(GCommand.SetCamera(ToolCal.ImageSettings, machine.upCamera));

            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.ToolUpCamOrigin.X, machine.Cal.ToolUpCamOrigin.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.FindTemplate(machine.upCamera, template, ToolCal.toolROI, calPixPos, exitPreview));
           
            machine.Messages.Add(GCommand.G_SetZPosition(0));
            machine.Messages.Add(GCommand.SetToolState(machine.SelectedPickTool, TipStates.READY));
        }

        public void CalibrateTool()
        {
            /*--------------------------------------------------------------
             * Called by GUI to calibrate this tool.  Must have previously
             * set the CameraSettings, and Set CalDeck and CalPad locations.
             * Will update the tip position (x, y and z (in mm)) for use with
             * accurate picking commands.
             * ------------------------------------------------------------*/

            MachineModel machine = MachineModel.Instance;
            machine.SelectedPickTool = this;
            Picky8.CalibrationSteps.QueueToolCalibration(this);
        }
              

        public Position3D GetToolTipOffsetAtR(double rotationDeg)
        {
            /*----------------------------------------------------
             * Camera-to-tip offset added to a down-camera position.
             * Sign: head position to put the tip over point Q =
             *   head position that centers the down camera on Q + cameraToTip.
             * cameraToTip = UPCAM_CENTER_TO_SURFACE_TARGET (X 0, Y +23.241 mm)
             *   + tool tip offset (runout circle center)
             *   + runout at the requested rotation R.
             * --------------------------------------------------*/
            MachineModel machine = MachineModel.Instance;
            double tipX = 0;
            double tipY = 0;
            double runoutX = 0;
            double runoutY = 0;

            if (RunoutSaved)
            {
                var centerMm = Picky8.Utilities.UpCamGeometry.PixelOffsetToMachineMm(RunoutCenterX, RunoutCenterY, machine.Cal);
                tipX = TipOffsetSaved ? TipOffsetXmm : centerMm.xMm;
                tipY = TipOffsetSaved ? TipOffsetYmm : centerMm.yMm;

                double rad = (rotationDeg + RunoutPhaseDeg) * Math.PI / 180.0;
                double tipPixX = RunoutCenterX + (RunoutRadiusPx * Math.Cos(rad));
                double tipPixY = RunoutCenterY + (RunoutRadiusPx * Math.Sin(rad));
                var tipMm = Picky8.Utilities.UpCamGeometry.PixelOffsetToMachineMm(tipPixX, tipPixY, machine.Cal);
                runoutX = tipMm.xMm - centerMm.xMm;
                runoutY = tipMm.yMm - centerMm.yMm;
            }
            else if (TipOffsetSaved)
            {
                tipX = TipOffsetXmm;
                tipY = TipOffsetYmm;
            }

            return new Position3D
            {
                X = Constants.UPCAM_CENTER_TO_SURFACE_TARGET_X_MM + tipX + runoutX,
                Y = Constants.UPCAM_CENTER_TO_SURFACE_TARGET_Y_MM + tipY + runoutY,
                Angle = rotationDeg
            };
        }
    }
}
