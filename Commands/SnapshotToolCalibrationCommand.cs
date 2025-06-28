using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Reflection.PortableExecutable;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using Picky8.Models;
using System.IO;
using static Picky8.MachineMessage;

namespace Picky8.Commands
{
    public class SnapshotToolCalibrationCommand : MessageRelayCommand
    /*---------------------------------------------------------------
     * This function takes a snapshot.
     * -------------------------------------------------------------*/
    {
        public MachineMessage msg;
        PickToolModel pickTool;


        public SnapshotToolCalibrationCommand(PickToolModel tool)
        {
            pickTool = tool;
        }

        public MachineMessage GetMessage()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Snapshot Command\n");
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
            DateTime now = DateTime.Now;
            string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
            Directory.CreateDirectory(appDataPath); // Ensures the folder exists
            pickTool.ToolCal.ToolCalFileName = appDataPath + "\\lastToolCal-" + now.ToString("MMddHHmmss") + ".png";

            // Setup Image and Save
            Mat mat = machine.upCamera.ColorImage.Clone();
            // Draw alibration
            foreach(Position3D pos in pickTool.ToolCal.TipPoints)
            {
                OpenCvSharp.Cv2.DrawMarker(mat, new OpenCvSharp.Point(pos.X, pos.Y), new OpenCvSharp.Scalar(0, 0, 0), OpenCvSharp.MarkerTypes.Cross, 100, 1);
                if(pos == pickTool.ToolCal.TipPoints.First())
                    OpenCvSharp.Cv2.DrawMarker(mat, new OpenCvSharp.Point(pos.X, pos.Y), new OpenCvSharp.Scalar(0, 0, 0), OpenCvSharp.MarkerTypes.Diamond, 100, 1);
                Debug.WriteLine("Tip Point [pix]: " + pos.X + "," + pos.Y);
            }
            pickTool.GetToolTipOffsetAtR(1);
            Position3D cpos = pickTool.ToolCal.CalCircle;
            OpenCvSharp.Cv2.Circle(mat, (int)cpos.X, (int)cpos.Y, (int)cpos.Radius, new OpenCvSharp.Scalar(255, 0, 0), 1);

            App.Current.Dispatcher.Invoke(() =>
            {
                Mat smat = new Mat(mat, roi);
                Cv2.ImWrite(pickTool.ToolCal.ToolCalFileName, smat);
                pickTool.ToolCal.ToolCalImage = BitmapSource.Create(smat.Width, smat.Height, 96, 96, PixelFormats.Bgr24, null, smat.Data, (int)(smat.Step() * smat.Height), (int)smat.Step());
                Debug.WriteLine("Tool Cal Template Saved Successfully. " + pickTool.ToolCal.ToolCalFileName);
            });
            return true;
        }
    }
}
