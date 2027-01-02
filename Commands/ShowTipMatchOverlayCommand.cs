using OpenCvSharp;
using Picky8.Models;
using Picky8.Utilities;
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;

namespace Picky8
{
    public class ShowTipMatchOverlayCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly Position3D hit;
        private readonly OpenCvSharp.Rect roi;
        private readonly string stepName;

        public ShowTipMatchOverlayCommand(Position3D hit, OpenCvSharp.Rect roi, string stepName)
        {
            this.hit = hit;
            this.roi = roi;
            this.stepName = stepName;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Show Tip Match Overlay\n");
        }

        public MachineMessage GetMessage() => msg;
        public bool PreMessageCommand(MachineMessage msg) => true;

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineModel machine = MachineModel.Instance;
            CameraModel camera = machine.upCamera;
            bool found = hit != null && hit.Quality > 0;
            var overlay = new CalibrationOverlay
            {
                Active = true,
                Found = found,
                DownCamera = false,
                StepName = stepName,
                ContactX = found ? hit.X : camera.LastTemplateX,
                ContactY = found ? hit.Y : camera.LastTemplateY,
                TemplateWidth = found ? hit.Width : 0,
                TemplateHeight = found ? hit.Height : 0,
                MatchScore = found ? hit.Z : camera.LastTemplateScore,
                BestScore = camera.LastTemplateScore,
                BestX = camera.LastTemplateX,
                BestY = camera.LastTemplateY,
                RoiX = roi.X,
                RoiY = roi.Y,
                RoiWidth = roi.Width,
                RoiHeight = roi.Height,
                NotFoundText = "Tip template not found"
            };
            camera.SetCalibrationOverlay(overlay);
            SaveFrame(camera, overlay);
            return true;
        }

        private void SaveFrame(CameraModel camera, CalibrationOverlay overlay)
        {
            try
            {
                Mat source = camera.CaptureImage != null && !camera.CaptureImage.Empty() ? camera.CaptureImage : camera.ColorImage;
                if (source == null || source.Empty())
                    return;
                using Mat annotated = source.Clone();
                CalibrationOverlayPainter.Draw(annotated, overlay.Clone());
                ProjectModel project = ProjectModel.Instance;
                string folder = string.IsNullOrWhiteSpace(project.Path)
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME, Constants.PROJECT_LOG_FOLDER_NAME)
                    : Path.Combine(project.Path, Constants.PROJECT_LOG_FOLDER_NAME);
                Directory.CreateDirectory(folder);
                string filename = Path.Combine(folder, string.Format("cal-{0}-up-{1}.png", stepName, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")));
                Cv2.ImWrite(filename, annotated);
                Debug.WriteLine("Calibration frame saved: " + filename);
                void AddLog()
                {
                    project.LogList?.Add(new LogEntryModel
                    {
                        Description = "Calibration " + stepName + " up camera",
                        ImageFileName = filename,
                        Placement = MachineModel.Instance.Current
                    });
                }
                if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
                    Application.Current.Dispatcher.Invoke(AddLog);
                else
                    AddLog();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Could not save tip match frame: " + ex.Message);
            }
        }
    }
}
