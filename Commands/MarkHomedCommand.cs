using System.Text;

namespace Picky8.Commands
{
    public class MarkHomedCommand : MessageRelayCommand
    {
        public MachineMessage GetMessage()
        {
            MachineMessage msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Mark Homed\n");
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            MachineModel.Instance.IsHomed = true;
            return true;
        }
    }
}
