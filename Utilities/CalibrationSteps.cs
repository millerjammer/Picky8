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
                CalibrationTour.Queue(GCommand.DetectSheetContact(machine.upCamera, contact, shadow, "scale"));
                CalibrationTour.Queue(GCommand.RecordScaleSample(contact));
                CalibrationTour.Queue(GCommand.G_SetZPosition(0));
            }
            CalibrationTour.Queue(GCommand.FinishCalibrationStep("scale"));
        }

        public static void QueueRunout()
        {
            MachineModel machine = MachineModel.Instance;
            CalibrationTour.Begin();
            machine.Cal.RunoutSamples.Clear();
            double ox = machine.Cal.ToolUpCamOrigin.X;
            double oy = machine.Cal.ToolUpCamOrigin.Y;
            CalibrationTour.Queue(GCommand.G_EnableCalIlluminator(true));
            CalibrationTour.Queue(GCommand.SetCamera(machine.Cal.upCamSettings ?? machine.upCamera.Settings, machine.upCamera));
            CalibrationTour.MoveXY(ox, oy);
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
                    CalibrationTour.Queue(GCommand.DetectSheetContact(machine.upCamera, contact, shadow, "runout"));
                    CalibrationTour.Queue(GCommand.RecordRunoutSample(angle, contact, shadow));
                    CalibrationTour.Queue(GCommand.G_SetZPosition(0));
                    CalibrationTour.Queue(GCommand.G_FinishMoves());
                }
            }
            CalibrationTour.Queue(GCommand.G_SetRotation(0));
            CalibrationTour.Queue(GCommand.FinishCalibrationStep("runout"));
        }

        public static void QueueCamToTool(bool restart = true)
        {
            MachineModel machine = MachineModel.Instance;
            if (restart)
                CalibrationTour.Begin();
            double ox = machine.Cal.ToolUpCamOrigin.X;
            double oy = machine.Cal.ToolUpCamOrigin.Y;
            Position3D contact = new Position3D();
            Position3D shadow = new Position3D();
            Position3D mark = new Position3D();
            Position3D markShadow = new Position3D();
            var offset = machine.Cal.GetCameraToHeadOffset();
            machine.Cal.CamToolCommandedX = ox - offset.X;
            machine.Cal.CamToolCommandedY = oy - offset.Y;
            machine.Cal.CamToolOffsetX = offset.X;
            machine.Cal.CamToolOffsetY = offset.Y;
            machine.Cal.CamToolOffsetSource = machine.Cal.UsesFallbackCameraToHeadOffset()
                ? "fallback constants CAMERA_TO_HEAD_OFFSET_X/Y_MM"
                : "calibrated CamToTarget/ToolToTarget offset";
            CalibrationTour.Queue(GCommand.G_EnableCalIlluminator(true));
            CalibrationTour.Queue(GCommand.SetCamera(machine.Cal.upCamSettings ?? machine.upCamera.Settings, machine.upCamera));
            CalibrationTour.Queue(GCommand.G_SetZPosition(0));
            CalibrationTour.MoveXY(ox, oy);
            CalibrationTour.Queue(GCommand.G_FinishMoves());
            CalibrationTour.Queue(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            CalibrationTour.Queue(GCommand.G_FinishMoves());
            CalibrationTour.Queue(GCommand.Delay(250));
            CalibrationTour.Queue(GCommand.DetectSheetContact(machine.upCamera, contact, shadow, "camtool"));
            CalibrationTour.Queue(GCommand.RecordCamToolSample("tool", contact));
            CalibrationTour.Queue(GCommand.G_SetZPosition(0));
            CalibrationTour.Queue(GCommand.G_FinishMoves());
            CalibrationTour.Queue(GCommand.G_EnableIlluminator(true));
            CalibrationTour.Queue(GCommand.SetCamera(machine.downCamera.Settings, machine.downCamera));
            CalibrationTour.MoveXY(ox - offset.X, oy - offset.Y);
            CalibrationTour.Queue(GCommand.G_FinishMoves());
            CalibrationTour.Queue(GCommand.Delay(400));
            CalibrationTour.Queue(GCommand.DetectSheetContact(machine.downCamera, mark, markShadow, "camtool", downCamera: true));
            CalibrationTour.Queue(GCommand.RecordCamToolSample("camera", mark));
            CalibrationTour.Queue(GCommand.FinishCalibrationStep("camtool"));
        }

        public static void QueueVerify()
        {
            MachineModel machine = MachineModel.Instance;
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
                CalibrationTour.Queue(GCommand.DetectSheetContact(machine.upCamera, contact, shadow, "verify"));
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
            if (!cal.CamToolContactFound || !cal.CamToolMarkFound)
            {
                cal.PendingCamToolResult = "Camera-to-tool failed: contact or reference mark was not found.";
                cal.PendingCamToolReady = false;
                return;
            }

            var scale = cal.GetScaleMMPerPixAtZ(machine.Current.Z);
            double scaleX = scale.xScale > 0 ? scale.xScale : Constants.DEFAULT_MM_PER_PIXEL;
            double scaleY = scale.yScale > 0 ? scale.yScale : Constants.DEFAULT_MM_PER_PIXEL;
            // Down camera: image +X is machine -X, image +Y is machine +Y.
            double markOffsetX = -((cal.CamToolMarkX - (Constants.CAMERA_FRAME_WIDTH / 2.0)) * scaleX);
            double markOffsetY = (cal.CamToolMarkY - (Constants.CAMERA_FRAME_HEIGHT / 2.0)) * scaleY;
            double cameraX = cal.CamToolCameraX + markOffsetX;
            double cameraY = cal.CamToolCameraY + markOffsetY;
            cal.PendingCamToolX = cal.CamToolTouchX - cameraX;
            cal.PendingCamToolY = cal.CamToolTouchY - cameraY;
            cal.PendingCamToolReady = true;
            double markDx = cal.CamToolMarkX - (Constants.CAMERA_FRAME_WIDTH / 2.0);
            double markDy = cal.CamToolMarkY - (Constants.CAMERA_FRAME_HEIGHT / 2.0);
            cal.PendingCamToolResult = string.Format(
                "Camera-to-tool X {0:F3} mm, Y {1:F3} mm. Touch point {2:F3},{3:F3} (ToolUpCamOrigin). Recorded touch {4:F3},{5:F3}. Down camera commanded {6:F3},{7:F3} using {8} ({9:F3},{10:F3} mm). Mark pixel offset from center {11:F1},{12:F1} px. Mark centered at {13:F3},{14:F3}.",
                cal.PendingCamToolX, cal.PendingCamToolY,
                machine.Cal.ToolUpCamOrigin.X, machine.Cal.ToolUpCamOrigin.Y,
                cal.CamToolTouchX, cal.CamToolTouchY,
                cal.CamToolCommandedX, cal.CamToolCommandedY,
                cal.CamToolOffsetSource, cal.CamToolOffsetX, cal.CamToolOffsetY,
                markDx, markDy, cameraX, cameraY);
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
