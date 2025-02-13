using System.Text;

namespace Picky8
{
    public class CalculateMachineStepsPerMMCommand : MessageRelayCommand
    /*------------------------------------------------------------------------------
    * UPDATES Steps Per MM 
    *-------------------------------------------------------------------------------*/
    {
        public MachineMessage msg;

        public CalculateMachineStepsPerMMCommand()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Calculate machine Steps Per MM\n");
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
            machine.Cal.Target.CalculateMachineStepsPerMM();
            return true;
        }
    }
}
