using OpenCvSharp;
using Picky8.Models;
using Picky8.Utilities;
using System;
using System.Diagnostics;
using System.Text;

namespace Picky8
{
    public class ShowSurfaceTargetOverlayCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly Position3D hit;

        public ShowSurfaceTargetOverlayCommand(Position3D hit)
        {
            this.hit = hit;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Show Surface Target Overlay\n");
        }

        public MachineMessage GetMessage() => msg;
        public bool PreMessageCommand(MachineMessage msg) => true;

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineModel machine = MachineModel.Instance;
            bool found = hit.Quality > 0;
            machine.downCamera.SetCalibrationOverlay(new CalibrationOverlay
            {
                Active = true,
                Found = found,
                DownCamera = true,
                StepName = "camtool",
                ContactX = found ? hit.X : 0,
                ContactY = found ? hit.Y : 0,
                CommandedX = machine.Cal.CamToTarget.X,
                CommandedY = machine.Cal.CamToTarget.Y,
                OffsetSource = "surface target"
            });
            if (!found)
            {
                CameraModel camera = MachineModel.Instance.downCamera;
                camera.SetCalibrationOverlay(new CalibrationOverlay
                {
                    Active = true,
                    Found = false,
                    DownCamera = true,
                    StepName = "camtool",
                    NotFoundText = "Template not found",
                    BestScore = camera.LastTemplateScore,
                    BestX = camera.LastTemplateX,
                    BestY = camera.LastTemplateY,
                    CommandedX = MachineModel.Instance.Cal.CamToTarget.X,
                    CommandedY = MachineModel.Instance.Cal.CamToTarget.Y,
                    OffsetSource = "surface target"
                });
                MachineModel.Instance.Cal.PendingCamToolReady = false;
                MachineModel.Instance.Cal.PendingCamToolResult = "Camera-to-tool failed: down camera did not find the surface target.";
                Debug.WriteLine(string.Format(
                    "Surface target template was not found. Best score {0:F3} at {1:F1},{2:F1}.",
                    camera.LastTemplateScore, camera.LastTemplateX, camera.LastTemplateY));
                try
                {
                    Mat source = camera.CaptureImage != null && !camera.CaptureImage.Empty() ? camera.CaptureImage : camera.ColorImage;
                    if (source != null && !source.Empty())
                    {
                        using Mat annotated = source.Clone();
                        CalibrationOverlayPainter.Draw(annotated, new CalibrationOverlay
                        {
                            Active = true,
                            Found = false,
                            DownCamera = true,
                            NotFoundText = "Template not found",
                            BestScore = camera.LastTemplateScore,
                            BestX = camera.LastTemplateX,
                            BestY = camera.LastTemplateY
                        });
                        ProjectModel project = ProjectModel.Instance;
                        string folder = string.IsNullOrWhiteSpace(project.Path)
                            ? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME, Constants.PROJECT_LOG_FOLDER_NAME)
                            : System.IO.Path.Combine(project.Path, Constants.PROJECT_LOG_FOLDER_NAME);
                        System.IO.Directory.CreateDirectory(folder);
                        string filename = System.IO.Path.Combine(folder, "cal-camtool-down-missing-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".png");
                        Cv2.ImWrite(filename, annotated);
                        Debug.WriteLine("Calibration frame saved: " + filename);
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Could not save missing-template frame: " + ex.Message);
                }
            }
            return true;
        }
    }

    public class RecordUpCamCenterCommand : MessageRelayCommand
    {
        public MachineMessage msg;

        public RecordUpCamCenterCommand()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Record Up Cam Center\n");
        }

        public MachineMessage GetMessage() => msg;
        public bool PreMessageCommand(MachineMessage msg) => true;

        public bool PostMessageCommand(MachineMessage msg)
        {
            CalibrationModel cal = MachineModel.Instance.Cal;
            if (cal.CamToolTemplateHit == null || cal.CamToolTemplateHit.Quality <= 0)
            {
                cal.PendingCamToolReady = false;
                cal.PendingCamToolResult = "Camera-to-tool failed: down camera did not find the surface target.";
                return true;
            }
            cal.CamToolTargetX = MachineModel.Instance.Current.X;
            cal.CamToolTargetY = MachineModel.Instance.Current.Y;
            cal.CamToolUpCamX = cal.CamToolTargetX - Constants.UPCAM_CENTER_TO_SURFACE_TARGET_X_MM;
            cal.CamToolUpCamY = cal.CamToolTargetY - Constants.UPCAM_CENTER_TO_SURFACE_TARGET_Y_MM;
            cal.CamToolCommandedX = cal.CamToolTargetX;
            cal.CamToolCommandedY = cal.CamToolTargetY;
            Debug.WriteLine(string.Format("Surface target T {0:F3},{1:F3} up-cam center U {2:F3},{3:F3}",
                cal.CamToolTargetX, cal.CamToolTargetY, cal.CamToolUpCamX, cal.CamToolUpCamY));
            return true;
        }
    }

    public class PrepareCamToToolTouchCommand : MessageRelayCommand
    {
        public MachineMessage msg;

        public PrepareCamToToolTouchCommand()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Prepare Cam To Tool Touch\n");
        }

        public MachineMessage GetMessage() => msg;
        public bool PreMessageCommand(MachineMessage msg) => true;

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineModel machine = MachineModel.Instance;
            int index = machine.Messages.IndexOf(msg);
            MachineMessage move = machine.Messages.ElementAt(index + 1);
            MachineMessage probe = machine.Messages.ElementAt(index + 3);
            bool failed = !string.IsNullOrWhiteSpace(machine.Cal.PendingCamToolResult) && machine.Cal.PendingCamToolResult.StartsWith("Camera-to-tool failed");
            if (machine.Cal.CamToolAngleDone || failed)
            {
                move.target.x = machine.Current.X;
                move.target.y = machine.Current.Y;
                move.cmd = GCodeFormat.Bytes("G0 X{0} Y{1} F{2}\n", move.target.x, move.target.y, CalibrationTour.XyFeed);
                probe.cmd = GCodeFormat.Bytes("G0 Z{0}\n", machine.Current.Z);
                return true;
            }

            move.target.x = machine.Cal.CamToolGuessX;
            move.target.y = machine.Cal.CamToolGuessY;
            move.cmd = GCodeFormat.Bytes("G0 X{0} Y{1} F{2}\n", move.target.x, move.target.y, CalibrationTour.XyFeed);
            return true;
        }
    }

    public class RefineCamToToolCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly Position3D contact;
        private readonly double angle;
        private readonly bool lastIteration;

        public RefineCamToToolCommand(Position3D contact, double angle, bool lastIteration)
        {
            this.contact = contact;
            this.angle = angle;
            this.lastIteration = lastIteration;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Refine Cam To Tool\n");
        }

        public MachineMessage GetMessage() => msg;
        public bool PreMessageCommand(MachineMessage msg) => true;

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineModel machine = MachineModel.Instance;
            CalibrationModel cal = machine.Cal;
            if (cal.CamToolAngleDone)
                return true;

            cal.CamToolIterations++;
            if (contact.Quality <= 0)
            {
                cal.PendingCamToolReady = false;
                cal.PendingCamToolResult = "Camera-to-tool failed: up-camera contact was not found.";
                cal.CamToolAngleDone = true;
                return true;
            }

            double pixDx = (Constants.CAMERA_FRAME_WIDTH / 2.0) - contact.X;
            double pixDy = (Constants.CAMERA_FRAME_HEIGHT / 2.0) - contact.Y;
            UpCamGeometry.TryPixelDeltaToMachineMm(pixDx, pixDy, cal, out double corrX, out double corrY, out string warning);
            if (!string.IsNullOrWhiteSpace(warning))
                cal.CamToolWarning = warning;

            double residual = Math.Sqrt((corrX * corrX) + (corrY * corrY));
            cal.CamToolResidualMm = residual;
            Debug.WriteLine(string.Format("Cam-to-tool A{0} residual {1:F4} mm correction {2:F4},{3:F4}", angle, residual, corrX, corrY));

            if (residual > 2.0)
            {
                CalibrationTour.Abort(string.Format(
                    "Camera-to-tool aborted: correction {0:F3} mm is larger than 2 mm. Check the tip template and up-camera scale.",
                    residual));
                return true;
            }

            if (residual <= 0.02 || lastIteration)
            {
                cal.CamToolHeadSamples.Add(new Position3D(machine.Current.X, machine.Current.Y) { Angle = angle });
                cal.CamToolAngleDone = true;
                return true;
            }

            // corr is the head move that shifts the contact pixel to the image center.
            cal.CamToolGuessX = machine.Current.X + corrX;
            cal.CamToolGuessY = machine.Current.Y + corrY;
            return true;
        }
    }

    public class BeginCamToToolAngleCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly double angle;

        public BeginCamToToolAngleCommand(double angle)
        {
            this.angle = angle;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Begin Cam To Tool Angle\n");
        }

        public MachineMessage GetMessage() => msg;
        public bool PreMessageCommand(MachineMessage msg) => true;

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineModel machine = MachineModel.Instance;
            CalibrationModel cal = machine.Cal;
            PickToolModel tool = machine.AttachedTool ?? machine.SelectedPickTool;
            cal.CamToolAngleDone = false;

            double guessX;
            double guessY;
            if (tool != null && tool.CamToToolSaved)
            {
                guessX = tool.CamToToolX;
                guessY = tool.CamToToolY;
                cal.CamToolOffsetSource = "saved tool CamToTool offset";
            }
            else
            {
                var offset = cal.GetCameraToHeadOffset();
                guessX = offset.X;
                guessY = offset.Y;
                cal.CamToolOffsetSource = cal.UsesFallbackCameraToHeadOffset()
                    ? "fallback constants CAMERA_TO_HEAD_OFFSET_X/Y_MM"
                    : "calibrated CamToTarget/ToolToTarget offset";
            }

            if (tool != null && tool.RunoutSaved && !cal.CamToolAverageOppositeAngles)
            {
                double rad = (angle + tool.RunoutPhaseDeg) * Math.PI / 180.0;
                double tipX = tool.RunoutCenterX + (tool.RunoutRadiusPx * Math.Cos(rad));
                double tipY = tool.RunoutCenterY + (tool.RunoutRadiusPx * Math.Sin(rad));
                var tipMm = UpCamGeometry.PixelOffsetToMachineMm(tipX, tipY, cal);
                var centerMm = UpCamGeometry.PixelOffsetToMachineMm(tool.RunoutCenterX, tool.RunoutCenterY, cal);
                guessX += tipMm.xMm - centerMm.xMm;
                guessY += tipMm.yMm - centerMm.yMm;
            }

            cal.CamToolGuessX = cal.CamToolUpCamX + guessX;
            cal.CamToolGuessY = cal.CamToolUpCamY + guessY;
            return true;
        }
    }

    public class PrepareCamToolHeadTouchCommand : MessageRelayCommand
    {
        public MachineMessage msg;

        public PrepareCamToolHeadTouchCommand()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Prepare Cam Tool Head Touch\n");
        }

        public MachineMessage GetMessage() => msg;
        public bool PreMessageCommand(MachineMessage msg) => true;

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineModel machine = MachineModel.Instance;
            CalibrationModel cal = machine.Cal;
            if (!cal.PendingCamToolReady)
            {
                CalibrationTour.Abort(string.IsNullOrWhiteSpace(cal.PendingCamToolResult)
                    ? "Camera-to-tool did not finish. Tool calibration stopped before the next touch."
                    : cal.PendingCamToolResult);
                return true;
            }

            int index = machine.Messages.IndexOf(msg);
            MachineMessage move = machine.Messages.ElementAt(index + 1);
            move.target.x = cal.CamToolHeadX;
            move.target.y = cal.CamToolHeadY;
            move.cmd = GCodeFormat.Bytes("G0 X{0} Y{1} F{2}\n", move.target.x, move.target.y, CalibrationTour.XyFeed);
            return true;
        }
    }

    public class AbortIfCamToolNotReadyCommand : MessageRelayCommand
    {
        public MachineMessage msg;

        public AbortIfCamToolNotReadyCommand()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Abort If Cam Tool Not Ready\n");
        }

        public MachineMessage GetMessage() => msg;
        public bool PreMessageCommand(MachineMessage msg) => true;

        public bool PostMessageCommand(MachineMessage msg)
        {
            CalibrationModel cal = MachineModel.Instance.Cal;
            if (cal.PendingCamToolReady)
                return true;
            CalibrationTour.Abort(string.IsNullOrWhiteSpace(cal.PendingCamToolResult)
                ? "Camera-to-tool did not finish. Tool calibration stopped before runout and length."
                : cal.PendingCamToolResult);
            return true;
        }
    }
}
