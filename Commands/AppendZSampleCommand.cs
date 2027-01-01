using System.Diagnostics;
using System.Text;

namespace Picky8
{
    public class AppendZSampleCommand : MessageRelayCommand
    {
        public MachineMessage msg;

        public AppendZSampleCommand()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Append Z Sample\n");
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
            machine.Cal.ZProbeSamples.Add(machine.Current.Z);
            Debug.WriteLine("Z sample " + machine.Current.Z);
            return true;
        }
    }
}
