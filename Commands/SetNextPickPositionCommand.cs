using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Reflection.PortableExecutable;
using Picky8.Models;

namespace Picky8.Commands
{
    public class SetNextPickPositionCommand : MessageRelayCommand
    /*---------------------------------------------------------------
     * waits till the camera updates the pick position and we reach a 
     * certian quality metric.  Must follow with a blank position 
     * command
     * -------------------------------------------------------------*/
    {
        public MachineMessage msg;
        public FeederModel feeder;

        public SetNextPickPositionCommand(FeederModel _feeder)
        {
            feeder = _feeder;
        }

        public MachineMessage GetMessage()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Set Next Pick Position\n");
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            // Get position of next part 
            feeder.NextPartPickLocation.Quality = 0;
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            if (feeder.NextPartPickLocation.Quality == 0)
                return false;
           
            MachineModel machine = MachineModel.Instance;
            MachineMessage nxt = machine.Messages.ElementAt(machine.Messages.IndexOf(msg) + 1);
            nxt.cmd = Encoding.UTF8.GetBytes(string.Format("G0 X{0} Y{1}\n", feeder.NextPartPickLocation.X, feeder.NextPartPickLocation.Y));
            return true;
        }
    }
}
