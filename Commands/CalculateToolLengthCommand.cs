using OpenCvSharp;
using System.Text;
using System.Diagnostics;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using Picky8.Models;
using System.IO;

namespace Picky8.Commands
{
    public class CalculateToolLengthCommand : MessageRelayCommand
    /*---------------------------------------------------------------
     * This function updates the tool's length
     * -------------------------------------------------------------*/
    {
        public MachineMessage msg;
        PickToolModel pickTool;
        Position3D refLoc;


        public CalculateToolLengthCommand(PickToolModel _pickTool, Position3D _refLoc)
        {
            pickTool = _pickTool;
            refLoc = _refLoc;
        }

        public MachineMessage GetMessage()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Calculate Tool Length\n");
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineModel machine = MachineModel.Instance;
            pickTool.Length = refLoc.Z - machine.Current.Z;
            return true;
        }
    }
}

