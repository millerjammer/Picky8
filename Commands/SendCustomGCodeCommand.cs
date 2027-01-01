using System.Text;


namespace Picky8
{
    public class SendCustomGCodeCommand : MessageRelayCommand
    /*------------------------------------------------------------------------------
    * UPDATES position of the next command to add an offset to align pick head  
    * Requires valid position in last command.
    *-------------------------------------------------------------------------------*/
    {
        public MachineMessage msg;
        public CameraModel camera;
        public int delay;
        public long start_ms;

        public SendCustomGCodeCommand(string gcode, int msDelay)
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.UTF8.GetBytes(string.Format("J102*{0}*\n", gcode));
            delay = msDelay;
        }

        public MachineMessage GetMessage()
        {
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            start_ms = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() >= (start_ms + delay);
        }
    }
}