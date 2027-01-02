using OpenCvSharp;
using Picky8.Models;
using Picky8.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Picky8
{
    public static class CalibrationSteps
    {
        public const double ZSpreadWarnMm = 0.05;

        public static Mat LoadTipTemplate(out string missingMessage)
        {
            missingMessage = null;
            MachineModel machine = MachineModel.Instance;
            PickToolModel tool = machine.AttachedTool ?? machine.SelectedPickTool;
            Mat template = null;
            if (tool?.ToolCal != null)
                template = ImageFile.TryRead(tool.ToolCal.ToolTemplateFileName);
            if (template == null)
                template = ImageFile.TryRead(machine.Cal.UpCamTemplateFileName);
            if (template == null)
                missingMessage = "Capture the tip template first (tool page > Template).";
            else if (template.Width > Constants.CAMERA_FRAME_WIDTH || template.Height > Constants.CAMERA_FRAME_HEIGHT)
            {
                missingMessage = "Tip template is larger than the camera frame. Capture the tip template again.";
                template = null;
            }
            return template;
        }

        public static OpenCvSharp.Rect TipSearchRoi(Mat template)
        {
            int width = Math.Min(Constants.CAMERA_FRAME_WIDTH, Math.Max(template.Width * 3, template.Width));
            int height = Math.Min(Constants.CAMERA_FRAME_HEIGHT, Math.Max(template.Height * 3, template.Height));
            int x = Math.Max(0, (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2));
            int y = Math.Max(0, (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2));
            if (x + width > Constants.CAMERA_FRAME_WIDTH)
                width = Constants.CAMERA_FRAME_WIDTH - x;
            if (y + height > Constants.CAMERA_FRAME_HEIGHT)
                height = Constants.CAMERA_FRAME_HEIGHT - y;
            return new OpenCvSharp.Rect(x, y, width, height);
        }

        public static void QueueZRepeat()
        {
            MachineModel machine = MachineModel.Instance;
            CalibrationTour.Begin();
            machine.Cal.ZProbeSamples.Clear();
            double x = machine.Cal.ToolUpCamOrigin.X;
            double y = machine.Cal.ToolUpCamOrigin.Y;
            CalibrationTour.Queue(GCommand.G_SetZPosition(0));
            CalibrationTour.MoveXY(x, y);
            CalibrationTour.Queue(GCommand.G_FinishMoves());
            for (int i = 0; i < 5; i++)
            {
                CalibrationTour.Queue(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
                CalibrationTour.Queue(GCommand.G_FinishMoves());
                CalibrationTour.Queue(GCommand.G_QueryPosition());
                CalibrationTour.Queue(GCommand.AppendZSample());
                CalibrationTour.Queue(GCommand.G_SetZPosition(0));
                CalibrationTour.Queue(GCommand.G_FinishMoves());
            }
            CalibrationTour.Queue(GCommand.FinishCalibrationStep("z"));
        }

        public static void QueueSheetScale()
        {
            MachineModel machine = MachineModel.Instance;
            Mat tipTemplate = LoadTipTemplate(out string missingTip);
            if (tipTemplate == null)
            {
                machine.Cal.PendingScaleReady = false;
                machine.Cal.PendingScaleResult = missingTip;
                machine.Cal.RefreshStepStatus();
                return;
            }
            machine.Cal.CamToolTemplate = tipTemplate;
            var tipRoi = TipSearchRoi(tipTemplate);

            CalibrationTour.Begin();
            machine.Cal.UpCamScaleSamples.Clear();
            double ox = machine.Cal.ToolUpCamOrigin.X;
            double oy = machine.Cal.ToolUpCamOrigin.Y;
            double[][] points =
            {
                new[] { 0.0, 0.0 },
                new[] { 1.5, 0.0 },
                new[] { -1.5, 0.0 },
                new[] { 0.0, 1.5 },
                new[] { 0.0, -1.5 },
                new[] { 1.5, 1.5 },
                new[] { -1.5, -1.5 }
            };
            CalibrationTour.Queue(GCommand.G_EnableCalIlluminator(true));
            CalibrationTour.Queue(GCommand.SetCamera(machine.Cal.upCamSettings ?? machine.upCamera.Settings, machine.upCamera));
            foreach (double[] point in points)
            {
                Position3D contact = new Position3D();
                Position3D shadow = new Position3D();
                CalibrationTour.Queue(GCommand.G_SetZPosition(0));
                CalibrationTour.MoveXY(ox + point[0], oy + point[1]);
                CalibrationTour.Queue(GCommand.G_FinishMoves());
                CalibrationTour.Queue(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
                CalibrationTour.Queue(GCommand.G_FinishMoves());
                CalibrationTour.Queue(GCommand.Delay(250));
                CalibrationTour.Queue(GCommand.FindTemplate(machine.upCamera, tipTemplate, tipRoi, contact));
                CalibrationTour.Queue(GCommand.ShowTipMatchOverlay(contact, tipRoi, "scale"));
                CalibrationTour.Queue(GCommand.AbortCalibrationIfMissing(contact, "Tip template not found during scale calibration."));
                CalibrationTour.Queue(GCommand.RecordScaleSample(contact));
                CalibrationTour.Queue(GCommand.G_SetZPosition(0));
            }
            CalibrationTour.Queue(GCommand.FinishCalibrationStep("scale"));
        }

        public static void QueueRunout(bool restart = true, bool touchAtCamToolHead = false)
        {
            MachineModel machine = MachineModel.Instance;
            Mat tipTemplate = LoadTipTemplate(out string missingTip);
            if (tipTemplate == null)
            {
                machine.Cal.PendingRunoutReady = false;
                machine.Cal.PendingRunoutResult = missingTip;
                machine.Cal.RefreshStepStatus();
                return;
            }
            machine.Cal.CamToolTemplate = tipTemplate;
            var tipRoi = TipSearchRoi(tipTemplate);

            if (restart)
                CalibrationTour.Begin();
            machine.Cal.RunoutSamples.Clear();
            double ox = machine.Cal.ToolUpCamOrigin.X;
            double oy = machine.Cal.ToolUpCamOrigin.Y;
            CalibrationTour.Queue(GCommand.G_EnableCalIlluminator(true));
            CalibrationTour.Queue(GCommand.SetCamera(machine.Cal.upCamSettings ?? machine.upCamera.Settings, machine.upCamera));
            CalibrationTour.Queue(GCommand.G_SetZPosition(0));
            if (touchAtCamToolHead)
            {
                CalibrationTour.Queue(GCommand.PrepareCamToolHeadTouch());
                CalibrationTour.MoveXY(0, 0);
            }
            else
            {
                CalibrationTour.MoveXY(ox, oy);
            }
            for (int angle = 0; angle < 360; angle += 45)
            {
                CalibrationTour.Queue(GCommand.G_SetZPosition(0));
                CalibrationTour.Queue(GCommand.G_SetRotation(angle));
                CalibrationTour.Queue(GCommand.G_FinishMoves());
                for (int touch = 0; touch < 3; touch++)
                {
                    Position3D contact = new Position3D();
                    Position3D shadow = new Position3D();
                    CalibrationTour.Queue(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
                    CalibrationTour.Queue(GCommand.G_FinishMoves());
                    CalibrationTour.Queue(GCommand.Delay(250));
                    CalibrationTour.Queue(GCommand.FindTemplate(machine.upCamera, tipTemplate, tipRoi, contact));
                    CalibrationTour.Queue(GCommand.ShowTipMatchOverlay(contact, tipRoi, "runout"));
                    CalibrationTour.Queue(GCommand.AbortCalibrationIfMissing(contact, "Tip template not found during runout calibration."));
                    CalibrationTour.Queue(GCommand.RecordRunoutSample(angle, contact, shadow));
                    CalibrationTour.Queue(GCommand.G_SetZPosition(0));
                    CalibrationTour.Queue(GCommand.G_FinishMoves());
                }
            }
            CalibrationTour.Queue(GCommand.G_SetRotation(0));
            CalibrationTour.Queue(GCommand.FinishCalibrationStep("runout"));
        }

        public static bool QueueCamToTool(bool restart = true, bool averageOppositeAngles = false)
        {
            MachineModel machine = MachineModel.Instance;
            CalibrationModel cal = machine.Cal;
            PickToolModel tool = machine.AttachedTool ?? machine.SelectedPickTool;
            if (restart)
                CalibrationTour.Begin();

            cal.CamToolAverageOppositeAngles = averageOppositeAngles;

            if (LoadTipTemplate(out string missingTip) == null)
            {
                cal.PendingCamToolReady = false;
                cal.PendingCamToolResult = missingTip;
                cal.RefreshStepStatus();
                return false;
            }

            bool targetUnset = Math.Abs(cal.CamToTarget.X) < 0.001 && Math.Abs(cal.CamToTarget.Y) < 0.001;
            Mat template = ImageFile.TryRead(cal.Target.UpperTemplateFileName);
            if (targetUnset || template == null)
            {
                cal.PendingCamToolReady = false;
                cal.PendingCamToolResult = targetUnset
                    ? "Set Down Camera-to-Surface Tool Target on the Calibration tab first, then calibrate the tool."
                    : "Surface target template is missing. Apply the upper calibration target on the Calibration tab so the down camera can find it.";
                cal.RefreshStepStatus();
                return false;
            }

            cal.CamToolTemplate = template;
            cal.CamToolTemplateHit = new Position3D();
            cal.CamToolHeadSamples.Clear();
            cal.CamToolIterations = 0;
            cal.CamToolResidualMm = 0;
            cal.CamToolWarning = null;
            cal.PendingCamToolReady = false;

            if (template.Width > Constants.CAMERA_FRAME_WIDTH || template.Height > Constants.CAMERA_FRAME_HEIGHT)
            {
                cal.PendingCamToolReady = false;
                cal.PendingCamToolResult = "Surface target template is larger than the camera frame. Recapture the template with Apply on the Calibration tab.";
                cal.RefreshStepStatus();
                return false;
            }

            int width = Math.Min(Constants.CAMERA_FRAME_WIDTH, Math.Max(template.Width * 3, template.Width));
            int height = Math.Min(Constants.CAMERA_FRAME_HEIGHT, Math.Max(template.Height * 3, template.Height));
            int x = Math.Max(0, (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2));
            int y = Math.Max(0, (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2));
            if (x + width > Constants.CAMERA_FRAME_WIDTH)
                width = Constants.CAMERA_FRAME_WIDTH - x;
            if (y + height > Constants.CAMERA_FRAME_HEIGHT)
                height = Constants.CAMERA_FRAME_HEIGHT - y;
            var roi = new OpenCvSharp.Rect(x, y, width, height);

            CalibrationTour.Queue(GCommand.G_SetZPosition(0));
            CalibrationTour.Queue(GCommand.G_EnableIlluminator(true));
            CalibrationTour.Queue(GCommand.SetCamera(cal.Target.upperSettings ?? machine.downCamera.Settings, machine.downCamera));
            CalibrationTour.MoveXY(cal.CamToTarget.X, cal.CamToTarget.Y);
            CalibrationTour.Queue(GCommand.G_FinishMoves());
            CalibrationTour.Queue(GCommand.Delay(300));
            CalibrationTour.Queue(GCommand.FindTemplate(machine.downCamera, template, roi, cal.CamToolTemplateHit));
            CalibrationTour.Queue(GCommand.ShowSurfaceTargetOverlay(cal.CamToolTemplateHit));
            CalibrationTour.Queue(GCommand.AbortCalibrationIfMissing(
                cal.CamToolTemplateHit,
                string.Format(
                    "Surface target not found by the down camera. Set or recapture Down Camera-to-Surface Tool Target on the Calibration tab. Check the target is in view at CamToTarget ({0:F3},{1:F3}), and that lighting/camera settings match when the template was captured.",
                    cal.CamToTarget.X, cal.CamToTarget.Y)));
            CalibrationTour.Queue(GCommand.SetPositionFromPixelOffset(cal.CamToolTemplateHit, 1.0, downCamera: true));
            CalibrationTour.Queue(GCommand.G_SetPosition(0, 0, 0, 0, 0));
            CalibrationTour.Queue(GCommand.G_FinishMoves());
            CalibrationTour.Queue(GCommand.G_QueryPosition());
            CalibrationTour.Queue(GCommand.RecordUpCamCenter());

            double[] angles = !averageOppositeAngles && tool != null && tool.RunoutSaved ? new[] { 0.0 } : new[] { 0.0, 180.0 };
            CalibrationTour.Queue(GCommand.G_EnableCalIlluminator(true));
            Mat tipTemplate = LoadTipTemplate(out _);
            cal.CamToolTemplate = tipTemplate;
            var tipRoi = TipSearchRoi(tipTemplate);
            CalibrationTour.Queue(GCommand.SetCamera(cal.upCamSettings ?? machine.upCamera.Settings, machine.upCamera));
            foreach (double angle in angles)
            {
                CalibrationTour.Queue(GCommand.G_SetZPosition(0));
                CalibrationTour.Queue(GCommand.G_SetRotation(angle));
                CalibrationTour.Queue(GCommand.G_FinishMoves());
                CalibrationTour.Queue(GCommand.BeginCamToToolAngle(angle));
                for (int iteration = 1; iteration <= 3; iteration++)
                {
                    Position3D contact = new Position3D();
                    Position3D shadow = new Position3D();
                    CalibrationTour.Queue(GCommand.PrepareCamToToolTouch());
                    CalibrationTour.MoveXY(0, 0);
                    CalibrationTour.Queue(GCommand.G_FinishMoves());
                    CalibrationTour.Queue(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
                    CalibrationTour.Queue(GCommand.G_FinishMoves());
                    CalibrationTour.Queue(GCommand.Delay(250));
                    CalibrationTour.Queue(GCommand.FindTemplate(machine.upCamera, tipTemplate, tipRoi, contact));
                    CalibrationTour.Queue(GCommand.ShowTipMatchOverlay(contact, tipRoi, "camtool"));
                    CalibrationTour.Queue(GCommand.AbortCalibrationIfMissing(contact, "Tip template not found during camera-to-tool calibration."));
                    CalibrationTour.Queue(GCommand.RefineCamToTool(contact, angle, iteration == 3));
                    CalibrationTour.Queue(GCommand.G_SetZPosition(0));
                    CalibrationTour.Queue(GCommand.G_FinishMoves());
                }
            }
            CalibrationTour.Queue(GCommand.G_SetRotation(0));
            CalibrationTour.Queue(GCommand.FinishCalibrationStep("camtool"));
            return true;
        }

        public static void QueueToolCalibration(PickToolModel tool)
        {
            /*--------------------------------------------------------------
             * Tool-page calibrate. First motion is the saved surface target.
             * Camera-to-tool averages 0 and 180 deg so H is the rotation axis
             * without needing a prior runout. Runout and length then touch at H.
             * ------------------------------------------------------------*/
            MachineModel machine = MachineModel.Instance;
            CalibrationModel cal = machine.Cal;
            machine.SelectedPickTool = tool;

            if (LoadTipTemplate(out string missingTip) == null)
            {
                FailToolCalibration(missingTip);
                return;
            }

            bool targetUnset = cal.CamToTarget == null
                || (Math.Abs(cal.CamToTarget.X) < 0.001 && Math.Abs(cal.CamToTarget.Y) < 0.001);
            if (targetUnset)
            {
                FailToolCalibration("Set Down Camera-to-Surface Tool Target on the Calibration tab first, then calibrate the tool.");
                return;
            }

            if (ImageFile.TryRead(cal.Target.UpperTemplateFileName) == null)
            {
                FailToolCalibration("Surface target template is missing. Apply the upper calibration target on the Calibration tab so the down camera can find it.");
                return;
            }

            CalibrationTour.Begin();
            if (!QueueCamToTool(restart: false, averageOppositeAngles: true))
                return;

            CalibrationTour.Queue(GCommand.AbortIfCamToolNotReady());
            QueueRunout(restart: false, touchAtCamToolHead: true);

            CalibrationTour.Queue(GCommand.G_SetZPosition(0));
            CalibrationTour.Queue(GCommand.G_SetRotation(0));
            CalibrationTour.Queue(GCommand.PrepareCamToolHeadTouch());
            CalibrationTour.MoveXY(0, 0);
            CalibrationTour.Queue(GCommand.G_FinishMoves());
            CalibrationTour.Queue(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            CalibrationTour.Queue(GCommand.G_FinishMoves());
            CalibrationTour.Queue(GCommand.CalculateToolLength(tool, machine.Cal.Target.UpperPad));
            CalibrationTour.Queue(GCommand.G_SetZPosition(0));
            CalibrationTour.Queue(GCommand.G_FinishMoves());

            CalibrationTour.Queue(GCommand.SetToolState(tool, PickToolModel.TipStates.READY));
            CalibrationTour.Queue(GCommand.G_EnableCalIlluminator(false));
            CalibrationTour.Queue(GCommand.FinishToolCalibration(tool));
        }

        private static void FailToolCalibration(string message)
        {
            CalibrationModel cal = MachineModel.Instance.Cal;
            cal.PendingCamToolReady = false;
            cal.PendingRunoutReady = false;
            cal.PendingCamToolResult = message;
            cal.PendingRunoutResult = message;
            cal.RefreshStepStatus();
        }

        public static void QueueVerify()
        {
            MachineModel machine = MachineModel.Instance;
            Mat tipTemplate = LoadTipTemplate(out string missingTip);
            if (tipTemplate == null)
            {
                machine.Cal.PendingVerifyReady = false;
                machine.Cal.PendingVerifyResult = missingTip;
                machine.Cal.RefreshStepStatus();
                return;
            }
            machine.Cal.CamToolTemplate = tipTemplate;
            var tipRoi = TipSearchRoi(tipTemplate);

            CalibrationTour.Begin();
            machine.Cal.RunoutSamples.Clear();
            double ox = machine.Cal.ToolUpCamOrigin.X;
            double oy = machine.Cal.ToolUpCamOrigin.Y;
            CalibrationTour.Queue(GCommand.G_EnableCalIlluminator(true));
            CalibrationTour.Queue(GCommand.SetCamera(machine.Cal.upCamSettings ?? machine.upCamera.Settings, machine.upCamera));
            foreach (double angle in new[] { 0.0, 90.0, 180.0 })
            {
                Position3D contact = new Position3D();
                Position3D shadow = new Position3D();
                CalibrationTour.Queue(GCommand.G_SetZPosition(0));
                CalibrationTour.MoveXY(ox, oy);
                CalibrationTour.Queue(GCommand.G_SetRotation(angle));
                CalibrationTour.Queue(GCommand.G_FinishMoves());
                CalibrationTour.Queue(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
                CalibrationTour.Queue(GCommand.G_FinishMoves());
                CalibrationTour.Queue(GCommand.Delay(250));
                CalibrationTour.Queue(GCommand.FindTemplate(machine.upCamera, tipTemplate, tipRoi, contact));
                CalibrationTour.Queue(GCommand.ShowTipMatchOverlay(contact, tipRoi, "verify"));
                CalibrationTour.Queue(GCommand.AbortCalibrationIfMissing(contact, "Tip template not found during verify."));
                CalibrationTour.Queue(GCommand.RecordRunoutSample(angle, contact, shadow));
                CalibrationTour.Queue(GCommand.G_SetZPosition(0));
            }
            CalibrationTour.Queue(GCommand.G_SetRotation(0));
            CalibrationTour.Queue(GCommand.FinishCalibrationStep("verify"));
        }

        public static void Finish(string step)
        {
            MachineModel machine = MachineModel.Instance;
            switch (step)
            {
                case "z":
                    FinishZ(machine);
                    break;
                case "scale":
                    FinishScale(machine);
                    break;
                case "runout":
                    FinishRunout(machine);
                    break;
                case "camtool":
                    FinishCamTool(machine);
                    break;
                case "verify":
                    FinishVerify(machine);
                    break;
            }
            machine.Cal.RefreshStepStatus();
            machine.upCamera?.HoldCalibrationOverlay(TimeSpan.FromSeconds(5));
            machine.downCamera?.HoldCalibrationOverlay(TimeSpan.FromSeconds(5));
        }

        private static void FinishZ(MachineModel machine)
        {
            List<double> samples = machine.Cal.ZProbeSamples.ToList();
            if (samples.Count < 3)
            {
                machine.Cal.PendingZResult = "Z repeatability failed: fewer than 3 probes.";
                machine.Cal.PendingZReady = false;
                return;
            }

            List<double> ordered = samples.OrderBy(v => v).ToList();
            double median = ordered[ordered.Count / 2];
            List<double> kept = samples.Where(v => Math.Abs(v - median) <= 0.08).ToList();
            if (kept.Count < 3)
                kept = ordered.Skip(1).Take(ordered.Count - 2).ToList();

            double mean = kept.Average();
            double spread = kept.Max() - kept.Min();
            machine.Cal.PendingZMean = mean;
            machine.Cal.PendingZSpread = spread;
            machine.Cal.PendingZReady = true;
            string warn = spread > ZSpreadWarnMm ? " WARNING: spread exceeds 0.05 mm." : "";
            machine.Cal.PendingZResult = string.Format(
                "Mean Z {0:F3} mm, spread {1:F3} mm, kept {2} of {3} probes.{4}",
                mean, spread, kept.Count, samples.Count, warn);
        }

        private static void FinishScale(MachineModel machine)
        {
            var samples = machine.Cal.UpCamScaleSamples;
            if (!UpCamGeometry.FitScaleAndRotation(samples, out double sx, out double sy, out double rot, out double residual))
            {
                machine.Cal.PendingScaleResult = "Up-camera scale failed: not enough sheet touch points.";
                machine.Cal.PendingScaleReady = false;
                return;
            }

            machine.Cal.PendingScaleX = sx;
            machine.Cal.PendingScaleY = sy;
            machine.Cal.PendingScaleRotation = rot;
            machine.Cal.UpCamMapA = UpCamGeometry.LastMapA;
            machine.Cal.UpCamMapB = UpCamGeometry.LastMapB;
            machine.Cal.UpCamMapC = UpCamGeometry.LastMapC;
            machine.Cal.UpCamMapD = UpCamGeometry.LastMapD;
            machine.Cal.UpCamPixelMapSaved = true;
            machine.Cal.PendingScaleResidual = residual;
            machine.Cal.PendingScaleReady = true;
            machine.Cal.PendingScaleResult = string.Format(
                "Scale X {0:F5} mm/px, Y {1:F5} mm/px, rotation {2:F2} deg, residual {3:F3} mm, {4} touches.",
                sx, sy, rot, residual, samples.Count);
        }

        private static void FinishRunout(MachineModel machine)
        {
            PickToolModel tool = machine.AttachedTool ?? machine.SelectedPickTool;
            var groups = machine.Cal.RunoutSamples.GroupBy(p => Math.Round(p.Angle)).ToList();
            if (tool == null || groups.Count < 6)
            {
                machine.Cal.PendingRunoutResult = "Runout failed: need a selected tool and contacts at most angles.";
                machine.Cal.PendingRunoutReady = false;
                return;
            }

            List<Position3D> averaged = new List<Position3D>();
            List<(double dx, double dy)> bias = new List<(double dx, double dy)>();
            foreach (var group in groups)
            {
                averaged.Add(new Position3D
                {
                    X = group.Average(p => p.X),
                    Y = group.Average(p => p.Y),
                    Angle = group.Key
                });
                bias.Add((group.Average(p => p.Z - p.X), group.Average(p => p.Width - p.Y)));
            }

            CircleFitResult fit;
            try
            {
                fit = CircleFitter.FitCircle(averaged, outlierThreshold: 8.0);
            }
            catch (Exception ex)
            {
                machine.Cal.PendingRunoutResult = "Runout circle fit failed: " + ex.Message;
                machine.Cal.PendingRunoutReady = false;
                return;
            }

            Position3D zero = averaged.OrderBy(p => Math.Abs(p.Angle)).First();
            double phase = Math.Atan2(zero.Y - fit.CenterY, zero.X - fit.CenterX) * 180.0 / Math.PI;
            double biasX = bias.Average(b => b.dx);
            double biasY = bias.Average(b => b.dy);
            double biasSpread = bias.Max(b => Math.Sqrt(((b.dx - biasX) * (b.dx - biasX)) + ((b.dy - biasY) * (b.dy - biasY))));
            double biasMag = Math.Sqrt((biasX * biasX) + (biasY * biasY));
            string biasNote = biasMag > 2 && biasSpread < 3
                ? string.Format(" Constant lighting bias about {0:F1} px; contact blob was used.", biasMag)
                : string.Format(" Shadow-to-contact offset {0:F1} px, variation {1:F1} px.", biasMag, biasSpread);

            machine.Cal.PendingRunoutCenterX = fit.CenterX;
            machine.Cal.PendingRunoutCenterY = fit.CenterY;
            machine.Cal.PendingRunoutRadius = fit.Radius;
            machine.Cal.PendingRunoutPhase = phase;
            machine.Cal.PendingLightingBias = biasMag;
            machine.Cal.PendingRunoutReady = true;
            machine.Cal.PendingRunoutTool = tool;
            machine.Cal.PendingRunoutResult = string.Format(
                "Runout center {0:F1},{1:F1} px, radius {2:F2} px, phase {3:F1} deg, {4} angles.{5}",
                fit.CenterX, fit.CenterY, fit.Radius, phase, averaged.Count, biasNote);
        }

        private static void FinishCamTool(MachineModel machine)
        {
            CalibrationModel cal = machine.Cal;
            if (!string.IsNullOrWhiteSpace(cal.PendingCamToolResult) && !cal.PendingCamToolReady && cal.CamToolHeadSamples.Count == 0)
                return;
            if (cal.CamToolHeadSamples.Count == 0)
            {
                cal.PendingCamToolResult = "Camera-to-tool failed: the tip was not centered on the up camera.";
                cal.PendingCamToolReady = false;
                return;
            }

            double headX = cal.CamToolHeadSamples.Average(p => p.X);
            double headY = cal.CamToolHeadSamples.Average(p => p.Y);
            PickToolModel tool = machine.AttachedTool ?? machine.SelectedPickTool;
            string axisNote = "Averaged head position at 0 and 180 deg.";
            if (!cal.CamToolAverageOppositeAngles && tool != null && tool.RunoutSaved)
            {
                var tipMm = UpCamGeometry.PixelOffsetToMachineMm(
                    tool.RunoutCenterX + (tool.RunoutRadiusPx * Math.Cos(tool.RunoutPhaseDeg * Math.PI / 180.0)),
                    tool.RunoutCenterY + (tool.RunoutRadiusPx * Math.Sin(tool.RunoutPhaseDeg * Math.PI / 180.0)),
                    cal);
                var centerMm = UpCamGeometry.PixelOffsetToMachineMm(tool.RunoutCenterX, tool.RunoutCenterY, cal);
                headX -= tipMm.xMm - centerMm.xMm;
                headY -= tipMm.yMm - centerMm.yMm;
                axisNote = "Runout correction applied so the offset is for the tool rotation axis.";
            }

            cal.CamToolHeadX = headX;
            cal.CamToolHeadY = headY;
            cal.PendingCamToolX = headX - cal.CamToolUpCamX;
            cal.PendingCamToolY = headY - cal.CamToolUpCamY;
            cal.PendingCamToolReady = true;

            double dx = cal.PendingCamToolX - Constants.CAMERA_TO_HEAD_OFFSET_X_MM;
            double dy = cal.PendingCamToolY - Constants.CAMERA_TO_HEAD_OFFSET_Y_MM;
            double sanity = Math.Sqrt((dx * dx) + (dy * dy));
            string warn = sanity > 1.0
                ? string.Format(" WARNING: offset differs from CAMERA_TO_HEAD_OFFSET by {0:F3} mm.", sanity)
                : "";
            if (!string.IsNullOrWhiteSpace(cal.CamToolWarning))
                warn += " " + cal.CamToolWarning;

            cal.PendingCamToolResult = string.Format(
                "T {0:F3},{1:F3}. U {2:F3},{3:F3}. H {4:F3},{5:F3}. Offset X {6:F3} mm, Y {7:F3} mm. Iterations {8}. Residual {9:F3} mm. First guess from {10}. {11} Proposed ToolUpCamOrigin {4:F3},{5:F3}.{12}",
                cal.CamToolTargetX, cal.CamToolTargetY,
                cal.CamToolUpCamX, cal.CamToolUpCamY,
                headX, headY,
                cal.PendingCamToolX, cal.PendingCamToolY,
                cal.CamToolIterations, cal.CamToolResidualMm,
                cal.CamToolOffsetSource, axisNote, warn);
        }

        private static void FinishVerify(MachineModel machine)
        {
            var samples = machine.Cal.RunoutSamples;
            if (samples.Count < 2)
            {
                machine.Cal.PendingVerifyResult = "Verify failed: sheet contacts were not found.";
                machine.Cal.PendingVerifyReady = false;
                return;
            }

            PickToolModel tool = machine.AttachedTool ?? machine.SelectedPickTool;
            double sumSq = 0;
            int count = 0;
            foreach (Position3D sample in samples)
            {
                if (tool == null || !tool.RunoutSaved)
                    break;
                double rad = (sample.Angle + tool.RunoutPhaseDeg) * Math.PI / 180.0;
                double predX = tool.RunoutCenterX + (tool.RunoutRadiusPx * Math.Cos(rad));
                double predY = tool.RunoutCenterY + (tool.RunoutRadiusPx * Math.Sin(rad));
                double dx = sample.X - predX;
                double dy = sample.Y - predY;
                sumSq += (dx * dx) + (dy * dy);
                count++;
            }
            double residualPx = count == 0 ? 0 : Math.Sqrt(sumSq / count);
            double scale = machine.Cal.MMPerPixUpCam.X > 0 ? machine.Cal.MMPerPixUpCam.X : Constants.DEFAULT_UPCAM_MM_PER_PIXEL;
            Position3D first = samples.First();
            machine.Cal.PendingVerifyReady = true;
            machine.Cal.PendingVerifyResult = string.Format(
                "Verify contact {0:F1},{1:F1} px. Runout residual {2:F3} mm across {3} checks.",
                first.X, first.Y, residualPx * scale, samples.Count);
        }
    }
}
