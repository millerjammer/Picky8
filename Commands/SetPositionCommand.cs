using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Reflection.PortableExecutable;

namespace Picky8.Commands
{
    public class SetPositionCommand : MessageRelayCommand
    /*---------------------------------------------------------------
     * This function sets position with an optional delay. Use this
     * when commands in the queue will update the position you intend
     * to set.  Must follow with a Position Command like:
     * machine.Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
     * -------------------------------------------------------------*/
    {
        public MachineMessage msg;
        public Position3D Position;
                
        public SetPositionCommand(Position3D position)
        {
            Position = position;
        }

        public MachineMessage GetMessage()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Set Next Position Command\n");
            Debug.WriteLine("Initial: " + Position.ToString());
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineModel machine = MachineModel.Instance;
            MachineMessage nxt = machine.Messages.ElementAt(machine.Messages.IndexOf(msg) + 1);
            nxt.cmd = Encoding.UTF8.GetBytes(string.Format("G0 X{0} Y{1}\n", Position.X, Position.Y)); 
            Debug.WriteLine("As sent: " + Position.ToString());
            return true;
        }
    }
}


