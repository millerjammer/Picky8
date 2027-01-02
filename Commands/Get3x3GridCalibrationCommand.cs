using OpenCvSharp;
using System;
using System.Linq;
using System.Text;
using System.Diagnostics;


namespace Picky8
{
    internal class Get3x3GridCalibrationCommand : MessageRelayCommand
    {

        public MachineModel machine;
        public MachineMessage msg;
        private Position3D result;
        private OpenCvSharp.Rect roi;
        private Mat template;
        public CameraModel cameraToUse;
        public int error_count = 0;
        private DateTime startedUtc;
                                           
        public Get3x3GridCalibrationCommand(Mat _template, OpenCvSharp.Rect _roi, Position3D _result)
        {
            machine = MachineModel.Instance;
            roi = _roi;
            template = _template;
            result = _result;
            
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Get GridOrigin Calibration\n");
            cameraToUse = machine.downCamera;
        }

        public MachineMessage GetMessage()
        {
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            if (startedUtc == DateTime.MinValue)
                startedUtc = DateTime.UtcNow;
            cameraToUse.RequestTemplateSearch(template, roi);
            return true;
        }


        public bool PostMessageCommand(MachineMessage msg)
        {
            if (startedUtc == DateTime.MinValue)
                startedUtc = DateTime.UtcNow;
            if ((DateTime.UtcNow - startedUtc).TotalSeconds > 5)
            {
                Debug.WriteLine("Get3x3GridCalibration: timed out.");
                return true;
            }
            if (cameraToUse.IsTemplateSearchActive() == false)
            {
                if (cameraToUse.GetTemplateMatches().Count == 9)
                {
                    /* Use only Vertical and Horizontal Centers to avoid pin-cushion error */
                    Position3D p1 = cameraToUse.GetTemplateMatches().OrderBy(p => p.X).Take(3).OrderBy(p => p.Y).ElementAt(1);
                    double x_min = p1.X;
                    Position3D p2 = cameraToUse.GetTemplateMatches().OrderByDescending(p => p.X).Take(3).OrderBy(p => p.Y).ElementAt(1);
                    double x_max = p2.X;
                    Position3D p3 = cameraToUse.GetTemplateMatches().OrderBy(p => p.Y).Take(3).OrderBy(p => p.X).ElementAt(1);
                    double y_min = p3.Y;
                    Position3D p4 = cameraToUse.GetTemplateMatches().OrderByDescending(p => p.Y).Take(3).OrderBy(p => p.X).ElementAt(1);
                    double y_max = p4.Y;

                    Debug.WriteLine("p1: " + p1.ToString());
                    Debug.WriteLine("p2: " + p2.ToString());
                    Debug.WriteLine("p3: " + p3.ToString());
                    Debug.WriteLine("p4: " + p4.ToString());

                    if (result == null)
                        return true;
                    result.X = (2 * CalTargetModel.OPTICAL_GRID_X_MM) / (x_max - x_min);
                    result.Y = (2 * CalTargetModel.OPTICAL_GRID_Y_MM) / (y_max - y_min);

                    Debug.WriteLine("MMPerPixel Calibration Complete. X: " + result.X + " mm/pix, Y: " + result.Y + " mm/pix");
                    return true;
                }
                else
                {
                    cameraToUse.RequestTemplateSearch(template, roi);
                    if (cameraToUse.GetTemplateMatches().Count == 9)
                    {
                        Debug.WriteLine("Found required matches (9).");
                        return true;
                    }
                    if(++error_count < 10 && (DateTime.UtcNow - startedUtc).TotalSeconds <= 5)
                        return false;
                    Debug.WriteLine("Failed to find required matches (9).  Found: " + cameraToUse.GetTemplateMatches().Count);
                    return true;
                }
            }
            return false;
        }
    }
}

