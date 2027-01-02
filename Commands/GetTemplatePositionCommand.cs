using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using Picky8.Utilities;

namespace Picky8
{
    public class GetTemplatePositionCommand : MessageRelayCommand
    /*---------------------------------------------------------------
     * Given a template and a z this will populate the position in 
     * mm.  The roi MUST include z. (x, y, width, height in pixels, z in mm)
     * A position X,Y command must follow
     * -------------------------------------------------------------*/
    {
        public MachineModel machine;
        public CameraModel cameraToUse;
        public MachineMessage msg;
        public Position3D roi;
        public int Xoff;
        public int Yoff;
        public Mat template;
        private int misses;
        private DateTime startedUtc;
                
        public GetTemplatePositionCommand(Mat _template, Position3D _roi, int xoff = 0, int yoff = 0)
        {
            machine = MachineModel.Instance;
            cameraToUse = machine.downCamera;
            template = _template;
            Yoff = yoff; Xoff = xoff;
            roi = _roi;
        }

        public MachineMessage GetMessage()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Get Template Position\n");
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            if (startedUtc == DateTime.MinValue)
                startedUtc = DateTime.UtcNow;
            cameraToUse.RequestTemplateSearch(template, roi.GetRect());
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            if (startedUtc == DateTime.MinValue)
                startedUtc = DateTime.UtcNow;
            if ((DateTime.UtcNow - startedUtc).TotalSeconds > 5)
            {
                HoldNextMove();
                Debug.WriteLine("GetTemplatePosition: timed out.");
                return true;
            }
            if (cameraToUse.IsTemplateSearchActive() == false)
            {
                Position3D target; 
                List<Position3D> matches = cameraToUse.GetTemplateMatches();
                target = PositionHelper.GetCardinalPosition(matches, Xoff, Yoff);
                if (target == null)
                {
                    misses++;
                    if (misses < 8 && (DateTime.UtcNow - startedUtc).TotalSeconds <= 5)
                    {
                        cameraToUse.RequestTemplateSearch(template, roi.GetRect());
                        return false;
                    }
                    HoldNextMove();
                    Debug.WriteLine("GetTemplatePosition: template not found.");
                    return true;
                }
                Debug.WriteLine("target: " + target.ToString());
                Position3D target_mm = TranslationUtils.ConvertFrameRectPosPixToGlobalMM(target, roi.Z);
                Debug.WriteLine("target_mm: " + target_mm.ToString());
                Debug.WriteLine("delta from current: " + (machine.Current.X - target_mm.X) + "mm, " + (machine.Current.Y - target_mm.Y) + "mm");
                MachineMessage nxt = machine.Messages.ElementAt(machine.Messages.IndexOf(msg) + 1);
                nxt.target.x = target_mm.X;
                nxt.target.y = target_mm.Y;
                nxt.cmd = GCodeFormat.Bytes("G0 X{0} Y{1}\n", nxt.target.x, nxt.target.y);
                return true;
            }
            return false;
        }

        private void HoldNextMove()
        {
            int index = machine.Messages.IndexOf(msg);
            if (index < 0 || index + 1 >= machine.Messages.Count)
                return;
            MachineMessage nxt = machine.Messages.ElementAt(index + 1);
            nxt.target.x = machine.Current.X;
            nxt.target.y = machine.Current.Y;
            nxt.cmd = GCodeFormat.Bytes("G0 X{0} Y{1}\n", nxt.target.x, nxt.target.y);
        }
    }
}

