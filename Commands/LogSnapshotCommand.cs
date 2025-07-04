using OpenCvSharp;
using System.Text;
using System.Diagnostics;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using Picky8.Models;
using System.IO;

namespace Picky8.Commands
{
    public class LogSnapshotCommand : MessageRelayCommand
    /*---------------------------------------------------------------
     * This function takes a snapshot, logs it
     * -------------------------------------------------------------*/
    {
        public MachineMessage msg;
        public CameraModel cameraToUse;
        public string description;
       
        public LogSnapshotCommand(string _description, CameraModel _cameraToUse)
        {
            cameraToUse = _cameraToUse;
            description = _description;
        }

        public MachineMessage GetMessage()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Log Snapshot Command\n");
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineModel machine = MachineModel.Instance;
            double height = Constants.CAMERA_FRAME_HEIGHT / 4;
            double width = Constants.CAMERA_FRAME_WIDTH / 4;
            double x = (Constants.CAMERA_FRAME_WIDTH - width) / 2;
            double y = (Constants.CAMERA_FRAME_HEIGHT - height) / 2;
            OpenCvSharp.Rect roi = new OpenCvSharp.Rect((int)x, (int)y, (int)width, (int)height);

            // Setup File Name
            ProjectModel project = ProjectModel.Instance;
            DateTime now = DateTime.Now;
            string projectLogPath = Path.Combine(project.Path, Constants.PROJECT_LOG_FOLDER_NAME);
            Directory.CreateDirectory(projectLogPath); // Ensures the folder exists
            string filename = projectLogPath + "\\img-" + now.ToString("MMddHHmmss") + ".png";

            // Setup Image and Save
            Mat mat = cameraToUse.ColorImage.Clone();
            App.Current.Dispatcher.Invoke(() =>
            {
                Mat smat = new Mat(mat, roi);
                Cv2.ImWrite(filename, smat);
                LogEntryModel logEntry = new LogEntryModel();
                logEntry.ImageFileName = filename;
                logEntry.Description = description;
                logEntry.Placement = machine.Current;
                project.LogList.Add(logEntry);
                Debug.WriteLine("Log Snapshot Saved Successfully. " + filename);
            });
            return true;
        }
    }
}

