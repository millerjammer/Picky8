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
    public class DetectSheetContactCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly CameraModel camera;
        private readonly Position3D contact;
        private readonly Position3D shadow;
        private readonly string stepName;
        private readonly bool downCamera;
        private int waits;

        public DetectSheetContactCommand(CameraModel camera, Position3D contact, Position3D shadow, string stepName = "cal", bool downCamera = false)
        {
            this.camera = camera;
            this.contact = contact;
            this.shadow = shadow;
            this.stepName = stepName;
            this.downCamera = downCamera;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Detect Sheet Contact\n");
        }

        public MachineMessage GetMessage()
        {
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            Mat source = camera?.CaptureImage;
            if (source == null || source.Empty())
                source = camera?.ColorImage;
            if (source == null || source.Empty())
            {
                waits++;
                return waits >= 20;
            }

            using Mat frame = source.Clone();
            SheetContactResult found = SheetContactDetector.Detect(frame);
            CalibrationModel cal = MachineModel.Instance.Cal;
            var overlay = new CalibrationOverlay
            {
                Active = true,
                Found = found.Found,
                DownCamera = downCamera,
                StepName = stepName,
                ContactX = found.ContactX,
                ContactY = found.ContactY,
                ShadowX = found.ShadowX,
                ShadowY = found.ShadowY,
                ContactArea = found.ContactArea,
                Contour = found.ContactContour,
                CommandedX = cal.CamToolCommandedX,
                CommandedY = cal.CamToolCommandedY,
                OffsetSource = cal.CamToolOffsetSource
            };

            if (!found.Found)
            {
                waits++;
                camera.SetCalibrationOverlay(overlay);
                if (waits < 12)
                    return false;
                contact.Quality = 0;
                SaveAnnotatedFrame(frame, overlay);
                Debug.WriteLine("Sheet contact not found.");
                return true;
            }

            contact.X = found.ContactX;
            contact.Y = found.ContactY;
            contact.Quality = 1;
            shadow.X = found.ShadowX;
            shadow.Y = found.ShadowY;
            shadow.Quality = 1;
            camera.SetCalibrationOverlay(overlay);
            SaveAnnotatedFrame(frame, overlay);
            Debug.WriteLine(string.Format("Sheet contact {0:F1},{1:F1} shadow {2:F1},{3:F1}", contact.X, contact.Y, shadow.X, shadow.Y));
            return true;
        }

        private void SaveAnnotatedFrame(Mat frame, CalibrationOverlay overlay)
        {
            try
            {
                using Mat annotated = frame.Clone();
                CalibrationOverlayPainter.Draw(annotated, overlay.Clone());
                ProjectModel project = ProjectModel.Instance;
                string folder = string.IsNullOrWhiteSpace(project.Path)
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME, Constants.PROJECT_LOG_FOLDER_NAME)
                    : Path.Combine(project.Path, Constants.PROJECT_LOG_FOLDER_NAME);
                Directory.CreateDirectory(folder);
                string cameraName = downCamera ? "down" : "up";
                string filename = Path.Combine(folder, string.Format("cal-{0}-{1}-{2}.png", stepName, cameraName, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")));
                Cv2.ImWrite(filename, annotated);
                Debug.WriteLine("Calibration frame saved: " + filename);

                void AddLog()
                {
                    if (project.LogList == null)
                        return;
                    project.LogList.Add(new LogEntryModel
                    {
                        Description = "Calibration " + stepName + " " + cameraName + " camera",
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
                Debug.WriteLine("Could not save calibration frame: " + ex.Message);
            }
        }
    }
}
