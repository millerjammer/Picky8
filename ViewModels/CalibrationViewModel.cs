using MS.WindowsAPICodePack.Internal;
using Newtonsoft.Json;
using OpenCvSharp;
using Picky8.Dialogs;
using Picky8.Models;
using Picky8.Utilities;
using Picky8.ViewModels;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;


namespace Picky8
{
    public class CalibrationViewModel : INotifyPropertyChanged
    {
        public MachineModel machine { get; set; }
                                
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public CalibrationViewModel()
        {
            machine = MachineModel.Instance;
            machine.Cal.RefreshStepStatus();
        }

        public ICommand RunZRepeatCommand { get { return new RelayCommand(() => CalibrationSteps.QueueZRepeat()); } }
        public ICommand SaveZRepeatCommand { get { return new RelayCommand(() => SaveStep("z")); } }
        public ICommand RunXyStepsCommand { get { return new RelayCommand(() => machine.Cal.Target.CalibrateMMPerStep()); } }
        public ICommand SaveXyStepsCommand { get { return new RelayCommand(() => SaveStep("xy")); } }
        public ICommand RunSheetScaleCommand { get { return new RelayCommand(() => CalibrationSteps.QueueSheetScale()); } }
        public ICommand SaveSheetScaleCommand { get { return new RelayCommand(() => SaveStep("scale")); } }
        public ICommand RunRunoutCommand { get { return new RelayCommand(() => CalibrationSteps.QueueRunout()); } }
        public ICommand SaveRunoutCommand { get { return new RelayCommand(() => SaveStep("runout")); } }
        public ICommand RunCamToolCommand { get { return new RelayCommand(() => CalibrationSteps.QueueCamToTool()); } }
        public ICommand SaveCamToolCommand { get { return new RelayCommand(() => SaveStep("camtool")); } }
        public ICommand RunVerifyCommand { get { return new RelayCommand(() => CalibrationSteps.QueueVerify()); } }
        public ICommand SaveVerifyCommand { get { return new RelayCommand(() => SaveStep("verify")); } }
        public ICommand StopCalibrationCommand { get { return new RelayCommand(() => CalibrationTour.Stop()); } }

        private void SaveStep(string step)
        {
            CalibrationModel cal = machine.Cal;
            string body;
            if (step == "z")
            {
                if (!cal.PendingZReady) { ShowNote("Nothing to save", "Run Z probe repeatability first."); return; }
                body = cal.PendingZResult;
            }
            else if (step == "xy")
            {
                if (cal.CalculatedStepsPerUnitX <= 0) { ShowNote("Nothing to save", "Run XY steps calibration first."); return; }
                body = string.Format("Save XY steps result X {0:F3} Y {1:F3}? EEPROM is written only from the Apply dialog.", cal.CalculatedStepsPerUnitX, cal.CalculatedStepsPerUnitY);
            }
            else if (step == "scale")
            {
                if (!cal.PendingScaleReady) { ShowNote("Nothing to save", "Run up-camera scale at the sheet first."); return; }
                body = cal.PendingScaleResult;
            }
            else if (step == "runout")
            {
                if (!cal.PendingRunoutReady) { ShowNote("Nothing to save", "Run tool runout first."); return; }
                body = cal.PendingRunoutResult;
            }
            else if (step == "camtool")
            {
                if (!cal.PendingCamToolReady) { ShowNote("Nothing to save", "Run camera-to-tool first."); return; }
                body = cal.PendingCamToolResult;
            }
            else
            {
                if (!cal.PendingVerifyReady) { ShowNote("Nothing to save", "Run verify first."); return; }
                body = cal.PendingVerifyResult;
            }

            var dialog = new ConfirmationDialog();
            dialog.DataContext = new DialogViewModel
            {
                Title = "Save calibration",
                BodyMessage = body + "\n\nSave this result?",
                Button1Text = "Save",
                Button1Command = new RelayCommand(() =>
                {
                    ApplySave(step);
                    dialog.Close();
                }),
                Button2Text = "Cancel",
                Button2Command = new RelayCommand(() => dialog.Close())
            };
            dialog.Owner = Application.Current.Windows.OfType<System.Windows.Window>().SingleOrDefault(w => w.IsActive);
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            dialog.Show();
        }

        private void ApplySave(string step)
        {
            CalibrationModel cal = machine.Cal;
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            PickToolModel tool = machine.AttachedTool ?? machine.SelectedPickTool ?? cal.PendingRunoutTool;
            if (step == "z")
            {
                cal.ZProbeMean = cal.PendingZMean;
                cal.ZProbeSpread = cal.PendingZSpread;
                cal.ZProbeResult = cal.PendingZResult;
                cal.ZProbeSavedAt = now;
                cal.Target.UpperPad.Z = cal.PendingZMean;
            }
            else if (step == "xy")
            {
                cal.XyStepsResult = string.Format("X {0:F3} Y {1:F3} steps/mm", cal.CalculatedStepsPerUnitX, cal.CalculatedStepsPerUnitY);
                cal.XyStepsSavedAt = now;
            }
            else if (step == "scale")
            {
                cal.MMPerPixUpCam.X = cal.PendingScaleX;
                cal.MMPerPixUpCam.Y = cal.PendingScaleY;
                cal.UpCamRotationDeg = cal.PendingScaleRotation;
                cal.UpCamRotationSaved = true;
                cal.UpCamPixelMapSaved = true;
                cal.UpCamScaleResult = cal.PendingScaleResult;
                cal.UpCamScaleSavedAt = now;
            }
            else if (step == "runout" && tool != null)
            {
                tool.RunoutCenterX = cal.PendingRunoutCenterX;
                tool.RunoutCenterY = cal.PendingRunoutCenterY;
                tool.RunoutRadiusPx = cal.PendingRunoutRadius;
                tool.RunoutPhaseDeg = cal.PendingRunoutPhase;
                tool.RunoutResult = cal.PendingRunoutResult;
                tool.RunoutSaved = true;
                tool.RunoutSavedAt = now;
                cal.RunoutResult = cal.PendingRunoutResult;
                cal.RunoutSavedAt = now;
            }
            else if (step == "camtool" && tool != null)
            {
                tool.CamToToolX = cal.PendingCamToolX;
                tool.CamToToolY = cal.PendingCamToolY;
                tool.CamToToolResult = cal.PendingCamToolResult;
                tool.CamToToolSaved = true;
                tool.CamToToolSavedAt = now;
                cal.CamToolResult = cal.PendingCamToolResult;
                cal.CamToolSavedAt = now;
                cal.ToolUpCamOrigin = new Position3D(cal.CamToolHeadX, cal.CamToolHeadY, cal.ToolUpCamOrigin.Z);
            }
            else if (step == "verify")
            {
                cal.VerifyResult = cal.PendingVerifyResult;
                cal.VerifySavedAt = now;
            }

            WriteCalibrationFile();
            cal.RefreshStepStatus();
        }

        private static void WriteCalibrationFile()
        {
            MachineModel machine = MachineModel.Instance;
            string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
            Directory.CreateDirectory(appDataPath);
            string filename = Path.Combine(appDataPath, Constants.CALIBRATION_FILE_NAME);
            File.WriteAllText(filename, JsonConvert.SerializeObject(machine.Cal, new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore
            }));
        }

        private static void ShowNote(string title, string body)
        {
            var dialog = new ConfirmationDialog();
            dialog.DataContext = new DialogViewModel
            {
                Title = title,
                BodyMessage = body,
                Button1Text = "OK",
                Button1Command = new RelayCommand(() => dialog.Close())
            };
            dialog.Owner = Application.Current.Windows.OfType<System.Windows.Window>().SingleOrDefault(w => w.IsActive);
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            dialog.Show();
        }

        /*-----------------*/

        public ICommand SetCamToTargetCommand { get { return new RelayCommand(SetCamToTarget); } }
        private void SetCamToTarget()
        {
            machine.Cal.CamToTarget.X = machine.Current.X; machine.Cal.CamToTarget.Y = machine.Current.Y;
        }

        public ICommand GoToCamToTargetCommand { get { return new RelayCommand(GoToCamToTarget); } }
        private void GoToCamToTarget()
        {
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.CamToTarget.X, machine.Cal.CamToTarget.Y, 0, 0, 0));
        }

        public ICommand SetToolToTargetCommand { get { return new RelayCommand(SetToolToTarget); } }
        private void SetToolToTarget()
        {
            machine.Cal.ToolToTarget.X = machine.Current.X; machine.Cal.ToolToTarget.Y = machine.Current.Y; machine.Cal.ToolToTarget.Z = machine.Current.Z;
        }

        public ICommand GoToToolToTargetCommand { get { return new RelayCommand(GoToToolToTarget); } }
        private void GoToToolToTarget()
        {
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.ToolToTarget.X, machine.Cal.ToolToTarget.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            machine.Messages.Add(GCommand.Delay(2000));
            machine.Messages.Add(GCommand.G_SetZPosition(0));
        }

        public ICommand SetUpperZTargetCommand { get { return new RelayCommand(SetUpperZTarget); } }
        private void SetUpperZTarget()
        {
            machine.Cal.Target.UpperPad.X = machine.Current.X; machine.Cal.Target.UpperPad.Y = machine.Current.Y;
        }

        public ICommand GoToUpperZTargetCommand { get { return new RelayCommand(GoToUpperZTarget); } }
        private void GoToUpperZTarget()
        {
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.Target.UpperPad.X, machine.Cal.Target.UpperPad.Y, 0, 0, 0));
        }

        public ICommand SetLowerZTargetCommand { get { return new RelayCommand(SetLowerZTarget); } }
        private void SetLowerZTarget()
        {
            machine.Cal.Target.LowerPad.X = machine.Current.X; machine.Cal.Target.LowerPad.Y = machine.Current.Y;
        }

        public ICommand GoToLowerZTargetCommand { get { return new RelayCommand(GoToLowerZTarget); } }
        private void GoToLowerZTarget()
        {
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.Target.LowerPad.X, machine.Cal.Target.LowerPad.Y, 0, 0, 0));
        }

        public ICommand SetToolCameraAlignmentCommand { get { return new RelayCommand(SetToolCameraAlignment); } }
        private void SetToolCameraAlignment()
        {
            SetToolCameraOffset();
        }

        public ICommand GoToToolCameraAlignmentCommand { get { return new RelayCommand(GoToToolCameraAlignment); } }
        private void GoToToolCameraAlignment()
        {
            machine.upCamera.Settings = machine.Cal.upCamSettings.Clone();
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.ToolUpCamOrigin.X, machine.Cal.ToolUpCamOrigin.Y, 0, 0, 0));
        }


        public ICommand CalibrateUpperMMPerPixCommand { get { return new RelayCommand(CalibrateUpperMMPerPix); } }
        private void CalibrateUpperMMPerPix()
        {
            resetPreviewToggles();
            machine.Cal.Target.CalibrateMMPerPixelAtZ(true);
        }

        public ICommand CalibrateLowerMMPerPixCommand { get { return new RelayCommand(CalibrateLowerMMPerPix); } }
        private void CalibrateLowerMMPerPix()
        {
            resetPreviewToggles();
            machine.Cal.Target.CalibrateMMPerPixelAtZ(false);
        }

        public ICommand TestUpperMMPerPixCommand { get { return new RelayCommand(TestUpperMMPerPix); } }
        private void TestUpperMMPerPix()
        {
            machine.Cal.Target.TestMMPerPixelAtZ(true);
        }

        public ICommand TestLowerMMPerPixCommand { get { return new RelayCommand(TestLowerMMPerPix); } }
        private void TestLowerMMPerPix()
        {
            machine.Cal.Target.TestMMPerPixelAtZ(false);
        }

        public ICommand CalibrateMMPerStepCommand { get { return new RelayCommand(CalibrateMMPerStep); } }
        private void CalibrateMMPerStep()
        {
            machine.Cal.Target.CalibrateMMPerStep();
        }

        public ICommand TestUpCamMMPerPixCommand { get { return new RelayCommand(TestUpCamMMPerPix); } }
        private void TestUpCamMMPerPix()
        {
            //Initial Position, Lights on, Camera over target
            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_EnableCalIlluminator(true));
            machine.Messages.Add(GCommand.SetCamera(machine.Cal.upCamSettings, machine.upCamera));
            // The surface target is offset from the up-camera center.
            // upCamCenter = CamToTarget - UPCAM_CENTER_TO_SURFACE_TARGET.
            double upCamX = machine.Cal.CamToTarget.X - Constants.UPCAM_CENTER_TO_SURFACE_TARGET_X_MM;
            double upCamY = machine.Cal.CamToTarget.Y - Constants.UPCAM_CENTER_TO_SURFACE_TARGET_Y_MM;
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.CamToTarget.X, machine.Cal.CamToTarget.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());

            machine.Messages.Add(GCommand.Delay(2000));

            double x = upCamX;
            double y = upCamY;
            // Get the tool offset for this part and apply
            var offset = machine.AttachedTool.GetToolTipOffsetAtR(0);
            x += offset.X;
            y += offset.Y;
            machine.Messages.Add(GCommand.G_SetPosition(x, y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            machine.Messages.Add(GCommand.Delay(2000));
            machine.Messages.Add(GCommand.G_SetZPosition(0));

        }

        public ICommand CalibrateUpCamMMPerPixCommand { get { return new RelayCommand(CalibrateUpCamMMPerPix); } }
        private void CalibrateUpCamMMPerPix()
        {
            int iterations = 3; // Number of iterations for template alignment
            Position3D center = new Position3D();
            Position3D offset_x = new Position3D();
            Position3D offset_y = new Position3D();
            double mm_x = (Constants.UPCAM_CAL_SQUARE_MM / 3);
            double mm_y = (Constants.UPCAM_CAL_SQUARE_MM / 3);

            // Load Template
            Mat template = ImageFile.TryRead(machine.Cal.UpCamTemplateFileName);
            if (template == null)
                return;

            // Search Area 
            int width = (int)(Constants.CAMERA_FRAME_WIDTH / 2);
            int height = (int)(Constants.CAMERA_FRAME_HEIGHT / 2);
            int x = (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2);
            int y = (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2);
            OpenCvSharp.Rect search_roi = new OpenCvSharp.Rect(x, y, width, height);

            //Initial Position, Lights on, Probe down
            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_EnableCalIlluminator(true));
            machine.Messages.Add(GCommand.SetCamera(machine.Cal.upCamSettings, machine.upCamera));
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.ToolUpCamOrigin.X, machine.Cal.ToolUpCamOrigin.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            
            //Center on center of Template Location
            for (int i = 0; i < iterations; i++)
            {
                machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
                machine.Messages.Add(GCommand.FindTemplate(machine.upCamera, template, search_roi, center));
                machine.Messages.Add(GCommand.AbortCalibrationIfMissing(center, "Up-camera template not found."));
                machine.Messages.Add(GCommand.G_SetZPosition(machine.Cal.ToolUpCamOrigin.Z - 5));
                machine.Messages.Add(GCommand.G_FinishMoves());
                machine.Messages.Add(GCommand.SetPositionFromPixelOffset(center, 0.85));
                machine.Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
                machine.Messages.Add(GCommand.G_FinishMoves());
            }
            // Jog +X, touch the sheet, and record the tip image. This sample is the X scale.
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(false));
            machine.Messages.Add(GCommand.G_SetPosition(mm_x, 0, 0, 0, 0));
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(true));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.FindTemplate(machine.upCamera, template, search_roi, offset_x));
            machine.Messages.Add(GCommand.AbortCalibrationIfMissing(offset_x, "Up-camera template not found."));
            machine.Messages.Add(GCommand.G_SetZPosition(machine.Cal.ToolUpCamOrigin.Z - 5));
            machine.Messages.Add(GCommand.G_FinishMoves());
            // Return to center, jog +Y, touch the sheet, and record the tip image. This sample is the Y scale.
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(false));
            machine.Messages.Add(GCommand.G_SetPosition(-mm_x, mm_y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(true));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.FindTemplate(machine.upCamera, template, search_roi, offset_y));
            machine.Messages.Add(GCommand.AbortCalibrationIfMissing(offset_y, "Up-camera template not found."));
            machine.Messages.Add(GCommand.G_SetZPosition(0));
            machine.Messages.Add(GCommand.CalculateMMPerPix(center, mm_x, offset_x, mm_y, offset_y, machine.Cal.MMPerPixUpCam));
        }

        public ICommand TestMMPerStepCommand { get { return new RelayCommand(TestMMPerStep); } }
        private void TestMMPerStep()
        {
            Position3D grid = machine.Cal.Target.GridOrigin;
            machine.Messages.Add(GCommand.SetCamera(machine.Cal.Target.gridSettings, machine.downCamera));
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(true));
            // For the x = 0, y = 0 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X, grid.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            // For the x = 0, y = 1 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X, grid.Y + grid.Height, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            //For the x = 1, y = 1 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X + grid.Width, grid.Y + grid.Height, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            //For the x = 1, y = 0 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X + grid.Width, grid.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            // Back to Start
            machine.Messages.Add(GCommand.G_SetPosition(grid.X, grid.Y, 0, 0, 0));
        }

        public ICommand CalibrateZProbeCommand { get { return new RelayCommand(CalibrateZProbe); } }
        private void CalibrateZProbe()
        {
            machine.Messages.Add(GCommand.G_GetStepsPerUnit());
            // Upper
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.Target.UpperPad.X, machine.Cal.Target.UpperPad.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            GCommand.QueueCaptureZProbe(machine.Cal.Target.UpperPad);
            machine.Messages.Add(GCommand.G_SetZPosition(0));
            // Lower
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.Target.LowerPad.X, machine.Cal.Target.LowerPad.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            GCommand.QueueCaptureZProbe(machine.Cal.Target.LowerPad);
            machine.Messages.Add(GCommand.G_SetZPosition(0));
            // Update
            machine.Messages.Add(GCommand.CalculateZStepsPerMM());
        }

        private void resetPreviewToggles()
        {
            machine.Cal.IsPreviewLowerTargetActive = false;
            machine.Cal.IsPreviewUpperTargetActive = false;
            machine.Cal.IsPreviewGridActive = false;
        }

        private void SetToolCameraOffset()
        {
            // Save position
            machine.Cal.ToolUpCamOrigin = new Position3D { X = machine.Current.X, Y = machine.Current.Y, Z = machine.Current.Z };
            // Save upCamera settings
            machine.Cal.upCamSettings = machine.upCamera.Settings.Clone();
            // Save template
            int width = (Constants.CAMERA_FRAME_WIDTH / 6);
            int height = (Constants.CAMERA_FRAME_HEIGHT / 6);
            int x = (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2);
            int y = (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2);

            OpenCvSharp.Rect roi = new OpenCvSharp.Rect(x, y, width, height);

            // Write Part template to file
            DateTime now = DateTime.Now;
            string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
            Directory.CreateDirectory(appDataPath); // Ensures the folder exists

            machine.Cal.UpCamTemplateFileName = appDataPath + "\\calTemplate-" + now.ToString("MMddHHmmss") + ".png";
            Cv2.ImWrite(machine.Cal.UpCamTemplateFileName, new Mat(machine.upCamera.ColorImage, roi));
            while (File.Open(machine.Cal.UpCamTemplateFileName, FileMode.Open, FileAccess.Read, FileShare.Read) == null) { }
            Debug.WriteLine("Set Cal Target Template: " + machine.Cal.UpCamTemplateFileName);
        }
    }
}
