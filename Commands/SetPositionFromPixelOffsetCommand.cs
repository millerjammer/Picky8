using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;

namespace Picky8.Commands
{
    public class SetPositionFromPixelOffsetCommand : MessageRelayCommand
    /*---------------------------------------------------------------
     * This function returns the pixel location of a template in the
     * full camera frame referenced from the upper left corner. The
     * result is placed in result and is in pixels.  ROI is the search 
     * space. This will NOT set the camera settings before running.
     * -------------------------------------------------------------*/
    {
        public MachineModel machine = MachineModel.Instance;
        public CameraModel cameraToUse;
        public MachineMessage msg;
        public Position3D Position;
        public double Scale; 

        public SetPositionFromPixelOffsetCommand(Position3D position, double scale = 1.0)
        {
            Position = position;
            Scale = scale;
        }
        
        public MachineMessage GetMessage()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Position Command Pending\n");
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            var scale = MachineModel.Instance.Cal.GetScaleMMPerPixAtZ(Position.Z);
            msg.target.x = (Position.X + (Constants.CAMERA_FRAME_WIDTH / 2)) * scale.xScale;
            msg.target.y = (Position.Y + (Constants.CAMERA_FRAME_HEIGHT / 2)) * scale.yScale;
            msg.cmd = Encoding.UTF8.GetBytes(string.Format("G0 X{0} Y{1}\n", msg.target.x, msg.target.y));
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            return true;
        }
    }
}

