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

        public string StateColor { get; set; }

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
                StateColor = stateColorMap[state];
                OnPropertyChanged(nameof(State));
                OnPropertyChanged(nameof(StateColor));
                OnPropertyChanged(nameof(StatusTip));
            } //Notify listeners
        }

        public string StatusTip
        {
            get
            {
                if (State == TipStates.READY)
                    return "Tool ready.";
                if (State == TipStates.LOADED)
                    return "Tool loaded.";
                if (State == TipStates.STORED)
                    return "Tool stored. Not calibrated for placement.";
                if (State == TipStates.ERROR)
                    return "Tool error.";
                return "Tool not calibrated.";
            }
        }


        public List<TipStyle> TipList { get; set; }
        private TipStyle selectedTip;
        public TipStyle SelectedTip
        {
            get { return selectedTip; }
            set { selectedTip = value; OnPropertyChanged(nameof(SelectedTip)); } //Notify listeners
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
            set { if (length != value) { length = value; OnPropertyChanged(nameof(Length)); } }
        }
        
        private PickToolCalPosition toolCal;
        public PickToolCalPosition ToolCal
        {
            get { return toolCal; }
            set { toolCal = value; OnPropertyChanged(nameof(ToolCal)); }
        }
        
        public PickToolModel(string name)
        {
            Description = name;

            /* If name is null - we're being deserialized - don't update UniqueID. */
            if (name != null)
            {
                UniqueID = DateTime.Now.ToString("HHmmss-dd-MM-yy");
            }
            ToolStorage = new Position3D();
            state = TipStates.UNKNOWN;

            TipList = new List<TipStyle>
            {
                new TipStyle("28GA <Fine>", 1.2),
                new TipStyle("24GA <Small>", 1.5),
                new TipStyle("20GA <Medium>", 2.2),
                new TipStyle("18GA <Large>", 3.5),
            };
            SelectedTip = TipList.FirstOrDefault();
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            // We have to manually set a combo box because the object reference is different on load
            SelectedTip = TipList.FirstOrDefault(t => t.TipName == SelectedTip?.TipName);
            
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
            Mat template = Cv2.ImRead(ToolCal.ToolTemplateFileName, ImreadModes.Color);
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
            double offset_to_head_x = Constants.CAMERA_TO_HEAD_OFFSET_X_MM;
            double offset_to_head_y = Constants.CAMERA_TO_HEAD_OFFSET_Y_MM;
            Mat template = Cv2.ImRead(ToolCal.ToolTemplateFileName, ImreadModes.Color);
            toolCal.TipPoints = new List<Position3D>();
            toolCal.TipPoints.Add(new Position3D { Angle = 0 });
            toolCal.TipPoints.Add(new Position3D { Angle = 90 });
            toolCal.TipPoints.Add(new Position3D { Angle = 180 });
            toolCal.TipPoints.Add(new Position3D { Angle = 270 });

            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_EnableCalIlluminator(true));
            machine.Messages.Add(GCommand.SetCamera(ToolCal.ImageSettings, machine.upCamera));
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.ToolUpCamOrigin.X, machine.Cal.ToolUpCamOrigin.Y, 0, 0, 0));

            // Get position at 4 points to get calibration circle and imagery
            foreach (Position3D pos in toolCal.TipPoints)
            {
                machine.Messages.Add(GCommand.G_SetRotation(pos.Angle));
                machine.Messages.Add(GCommand.G_FinishMoves());
                machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
                machine.Messages.Add(GCommand.G_FinishMoves());
                machine.Messages.Add(GCommand.FindTemplate(machine.upCamera, template, ToolCal.toolROI, pos));
                machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(false));
                machine.Messages.Add(GCommand.G_SetZPosition(-10));
                machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(true));
                machine.Messages.Add(GCommand.G_FinishMoves());
            }
            machine.Messages.Add(GCommand.G_SetRotation(0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.SnapshotToolCalibration(this));

            // Get Length
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.Target.UpperPad.X, machine.Cal.Target.UpperPad.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.CalculateToolLength(this, machine.Cal.Target.UpperPad));
            machine.Messages.Add(GCommand.G_SetZPosition(0));
            machine.Messages.Add(GCommand.G_FinishMoves());

            // Finish
            machine.Messages.Add(GCommand.SetToolState(machine.SelectedPickTool, TipStates.READY));
            machine.Messages.Add(GCommand.G_EnableCalIlluminator(false));
        }
              

        public Position3D GetToolTipOffsetAtR(double rotationDeg)
        {
            /*----------------------------------------------------
             * Given a rotation in degrees this returns the x, y
             * camera-to-tip offet which includes the calibrated 
             * machine offset and the tool specific calibration.
             * --------------------------------------------------*/
            MachineModel machine = MachineModel.Instance;
            double tipOffset_mm_x; double tipOffset_mm_y;

            // Try to find a TipPoint that exactly matches the rotationDeg
            var exactTip = ToolCal.TipPoints.FirstOrDefault(p => Math.Abs(p.Angle - rotationDeg) < 1e-6);  // use tolerance for floating point

            if (exactTip != null)
            {
                // Use the exact point
                tipOffset_mm_x = machine.Cal.MMPerPixUpCam.X * (exactTip.X - (Constants.CAMERA_FRAME_WIDTH / 2.0));
                tipOffset_mm_y = machine.Cal.MMPerPixUpCam.Y * (exactTip.Y - (Constants.CAMERA_FRAME_HEIGHT / 2.0));
            }
            else
            {
                // No exact match — fall back to circle fit
                var fit = CircleFitter.FitCircle(ToolCal.TipPoints, outlierThreshold: 5.0); ; // adjust threshold as needed
                ToolCal.CalCircle.X = fit.CenterX; ToolCal.CalCircle.Y = fit.CenterY; ToolCal.CalCircle.Radius = fit.Radius;
                (double tipPixX, double tipPixY) = fit.GetPointAtAngleDeg(rotationDeg);

                tipOffset_mm_x = machine.Cal.MMPerPixUpCam.X * (tipPixX - (Constants.CAMERA_FRAME_WIDTH / 2.0));
                tipOffset_mm_y = machine.Cal.MMPerPixUpCam.Y * (tipPixY - (Constants.CAMERA_FRAME_HEIGHT / 2.0));
            }

            // Add the DownCam-To-Tip offset in mm and the tipOffset
            // Apply offset in mm to downward persepective, x, y swapped!
            double x_offset = (machine.Cal.ToolToTarget.X - machine.Cal.CamToTarget.X) + tipOffset_mm_y;
            double y_offset = (machine.Cal.ToolToTarget.Y - machine.Cal.CamToTarget.Y) - tipOffset_mm_x;
            
            return new Position3D { X = x_offset, Y = y_offset, Angle = rotationDeg };
        }
    }
}
