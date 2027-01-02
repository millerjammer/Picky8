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
        public bool DownCamera;

        public SetPositionFromPixelOffsetCommand(Position3D position, double scale = 1.0, bool downCamera = false)
        {
            Position = position;
            Scale = scale;
            DownCamera = downCamera;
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
            if (Position == null || Position.Quality <= 0)
            {
                nxt.target.x = machine.Current.X;
                nxt.target.y = machine.Current.Y;
                nxt.cmd = GCodeFormat.Bytes("G0 X{0} Y{1}\n", nxt.target.x, nxt.target.y);
                Debug.WriteLine("SetPositionFromPixelOffset skipped: template result is empty.");
                return true;
            }
            double pixelX = Position.X - (Constants.CAMERA_FRAME_WIDTH / 2.0);
            double pixelY = Position.Y - (Constants.CAMERA_FRAME_HEIGHT / 2.0);
            if (DownCamera)
            {
                var scale = machine.Cal.GetScaleMMPerPixAtZ(machine.Current.Z);
                double scaleX = scale.xScale > 0 ? scale.xScale : Constants.DEFAULT_MM_PER_PIXEL;
                double scaleY = scale.yScale > 0 ? scale.yScale : Constants.DEFAULT_MM_PER_PIXEL;
                // Down camera: image +X is machine -X, image +Y is machine +Y.
                nxt.target.x = machine.Current.X - (pixelX * Scale * scaleX);
                nxt.target.y = machine.Current.Y + (pixelY * Scale * scaleY);
            }
            else
            {
                double offset_x_mm = pixelX * Scale * Constants.DEFAULT_UPCAM_MM_PER_PIXEL;
                double offset_y_mm = pixelY * Scale * Constants.DEFAULT_UPCAM_MM_PER_PIXEL;
                Debug.WriteLine("Pix-to-mm Offset: " + offset_x_mm + "," + offset_y_mm);
                // Up camera looks at the underside of the sheet, so X and Y are swapped.
                nxt.target.x = machine.Current.X + offset_y_mm;
                nxt.target.y = machine.Current.Y - offset_x_mm;
            }
            nxt.cmd = GCodeFormat.Bytes("G0 X{0} Y{1}\n", nxt.target.x, nxt.target.y);
            return true;
        }
    }
}

