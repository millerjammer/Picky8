using System.Text;

namespace Picky8
{
    public class CalculatePixelsPerMMCommand : MessageRelayCommand
    /*------------------------------------------------------------------------------
    * UPDATES Pixels Per MM 
    *-------------------------------------------------------------------------------*/
    {
        public MachineMessage msg;
        public Position3D location, result;

        public CalculatePixelsPerMMCommand(Position3D _location, Position3D _result)
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            location = _location;
            result = _result;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Calculate pixels per MM\n");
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
            machine.Cal.Target.CalculatePixelsPerMM(location, result);
            return true;
        }
    }
}
