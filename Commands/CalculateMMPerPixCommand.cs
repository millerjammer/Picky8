using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Reflection.PortableExecutable;

namespace Picky8
{
    public class CalculateMMPerPixCommand : MessageRelayCommand
    /*---------------------------------------------------------------
     * This function calculates mm per pixel
     * -------------------------------------------------------------*/
    {
        public MachineMessage msg;
        public Position3D center_pix, x_pix, y_pix, dest;
        public double x_mm, y_mm;


        public CalculateMMPerPixCommand(Position3D _center_pix, double _x_mm, Position3D _x_pix, double _y_mm, Position3D _y_pix, Position3D _dest)
        {
            dest = _dest; center_pix = _center_pix;
            x_mm = _x_mm; y_mm = _y_mm;
            x_pix = _x_pix; y_pix = _y_pix;
        }

        public MachineMessage GetMessage()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Calculate MM Per Pixel Command\n");
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            // Use the full pixel travel. The up camera may rotate the machine axes onto either image axis.
            double dx = center_pix.X - x_pix.X;
            double dy = center_pix.Y - x_pix.Y;
            double xTravel = Math.Sqrt((dx * dx) + (dy * dy));
            dx = center_pix.X - y_pix.X;
            dy = center_pix.Y - y_pix.Y;
            double yTravel = Math.Sqrt((dx * dx) + (dy * dy));
            if (xTravel < 1 || yTravel < 1)
            {
                Debug.WriteLine("MM/pix calibration failed: pixel travel too small.");
                return true;
            }
            dest.X = Math.Abs(x_mm) / xTravel;
            dest.Y = Math.Abs(y_mm) / yTravel;
            Debug.WriteLine("x: " + dest.X + " mm/pix " + center_pix.ToString() + " " + x_pix.ToString());
            Debug.WriteLine("y: " + dest.Y + " mm/pix " + center_pix.ToString() + " " + y_pix.ToString());
            return true;
        }
    }
}
