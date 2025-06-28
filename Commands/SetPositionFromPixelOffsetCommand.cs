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
     * Given a PIXEL position in a FULL FRAME this will estimate the
     * x,y in MM and update the following command with the current 
     * position plus the pixel offset.  The pixel position is relative
     * to the upper left corner of the camera frame. Must follow with 
     * a Position Command like:
     * machine.Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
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
            msg.cmd = Encoding.ASCII.GetBytes("J102 Set Position from Pixel Offset\n");
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineMessage nxt = machine.Messages.ElementAt(machine.Messages.IndexOf(msg) + 1);
            // Convert pixels to mm looking up.
            double offset_x_mm = ((Position.X - (Constants.CAMERA_FRAME_WIDTH / 2)) * Scale * Constants.DEFAULT_UPCAM_MM_PER_PIXEL);
            double offset_y_mm = ((Position.Y - (Constants.CAMERA_FRAME_HEIGHT / 2)) * Scale * Constants.DEFAULT_UPCAM_MM_PER_PIXEL);
            Debug.WriteLine("Pix-to-mm Offset: " + offset_x_mm + "," + offset_y_mm);
            // Apply offset in mm to downward persepective, x, y swapped!
            nxt.target.x = machine.Current.X + offset_y_mm;
            nxt.target.y = machine.Current.Y - offset_x_mm;
            nxt.cmd = Encoding.UTF8.GetBytes(string.Format("G0 X{0} Y{1}\n", nxt.target.x, nxt.target.y));
            return true;
        }
    }
}

