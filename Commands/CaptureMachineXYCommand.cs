using System.Diagnostics;
using System.Text;

namespace Picky8
{
    public class CaptureMachineXYCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly Position3D destination;

        public CaptureMachineXYCommand(Position3D destination)
        {
            this.destination = destination;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Capture Machine XY\n");
        }

        public MachineMessage GetMessage()
        {
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineModel machine = MachineModel.Instance;
            destination.X = machine.Current.X;
            destination.Y = machine.Current.Y;
            destination.Z = machine.Current.Z;
            Debug.WriteLine("Captured machine XY: " + destination.X + ", " + destination.Y);
            return true;
        }
    }
}
