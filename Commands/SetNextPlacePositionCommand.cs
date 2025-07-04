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
    public class SetNextPlacePositionCommand : MessageRelayCommand
    /*---------------------------------------------------------------
     * Sets next Placement. Must follow with a blank position 
     * command
     * -------------------------------------------------------------*/
    {
        public MachineMessage msg;
        public PartModel part;
        MachineModel machine = MachineModel.Instance;
        ProjectModel project = ProjectModel.Instance;

        public SetNextPlacePositionCommand(PartModel _part)
        {
            part = _part;
        }

        public MachineMessage GetMessage()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Set Next Place Position\n");
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            // Make sure part is selected
            machine.SelectedPickListPart = part;
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            double x = project.Board.Origin.X + (part.Placement.X * Constants.MIL_TO_MM);
            double y = project.Board.Origin.Y + (part.Placement.Y * Constants.MIL_TO_MM);
            var offset = part.AssignedFeeder.PickTool.GetToolTipOffsetAtR(part.Placement.Rotation);
            x += offset.X;
            y += offset.Y;
            MachineMessage nxt = machine.Messages.ElementAt(machine.Messages.IndexOf(msg) + 1);
            nxt.cmd = Encoding.UTF8.GetBytes(string.Format("G0 X{0} Y{1} A{2}\n", x, y, part.Placement.Rotation));
            return true;
        }
    }
}

