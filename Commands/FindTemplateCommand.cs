using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using static Picky8.MachineMessage;

namespace Picky8
{
    public class FindTemplateCommand : MessageRelayCommand
    /*---------------------------------------------------------------
     * This function returns the pixel location of a template in the
     * full camera frame referenced from the upper left corner. The
     * result is placed in result and is in pixels.  ROI is the search 
     * space. This will NOT set the camera settings before running.
     * -------------------------------------------------------------*/
    {
        public MachineModel machine;
        public CameraModel cameraToUse;
        public MachineMessage msg;
        public Position3D result;
        public Mat template;
        private ToolsTabViewModel? toolsTabVM;
        OpenCvSharp.Rect roi;
        private int misses;
        private DateTime startedUtc;
       

        public FindTemplateCommand(CameraModel cam, Mat _template, OpenCvSharp.Rect _roi, Position3D _result, ToolsTabViewModel? _toolsTabVM = null)
        {
            machine = MachineModel.Instance;
            cameraToUse = cam;
            template = _template;
            roi = _roi;
            result = _result;
            toolsTabVM = _toolsTabVM;
        }

        public MachineMessage GetMessage()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Find Template\n");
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
                Debug.WriteLine("FindTemplate: timed out waiting for the camera.");
                result.Quality = 0;
                return true;
            }
            if (cameraToUse.IsTemplateSearchActive() == false)
            {
                List<Position3D> matches = cameraToUse.GetTemplateMatches();
                if (matches == null || matches.Count == 0)
                {
                    misses++;
                    if (misses < 8)
                    {
                        cameraToUse.RequestTemplateSearch(template, roi);
                        return false;
                    }
                    Debug.WriteLine(string.Format(
                        "FindTemplate: no match after retries. Best score {0:F3} at {1:F1},{2:F1} via {3}.",
                        cameraToUse.LastTemplateScore, cameraToUse.LastTemplateX, cameraToUse.LastTemplateY, cameraToUse.LastTemplatePath));
                    result.Quality = 0;
                    return true;
                }

                // MatchTemplate reports the top-left of the template. Add half the template to get the center.
                result.X = matches.ElementAt(0).X + (template.Width / 2.0);
                result.Y = matches.ElementAt(0).Y + (template.Height / 2.0);
                result.Z = cameraToUse.LastTemplateScore;
                result.Width = template.Width;
                result.Height = template.Height;
                result.Quality = 1;
                if (cameraToUse.ColorImage != null && !cameraToUse.ColorImage.Empty())
                    Cv2.DrawMarker(cameraToUse.ColorImage, new OpenCvSharp.Point(result.X, result.Y), Scalar.Black, OpenCvSharp.MarkerTypes.Diamond, 50, 1);

                if (toolsTabVM?.IsPreviewToolTarget == true)
                {
                    cameraToUse.RequestTemplateSearch(template, roi);
                    return false;
                }
                return true;
            }
            return false;
        }
    }
}
