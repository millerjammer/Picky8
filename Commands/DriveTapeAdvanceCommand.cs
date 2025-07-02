using Microsoft.VisualBasic;
using Picky8.Models;
using System.Text;
using System.Windows.Interop;
using System.Windows;


namespace Picky8
{
    public class DriveTapeAdvanceCommand : MessageRelayCommand
    /*------------------------------------------------------------------------------
    * Drives the tape the interval defined by the feeder, waits for the advance to 
    * complete, clears the feeders next optical pick location
    * Message format details:
    * We send a single character with range -128 - +127.  
    * Call with duration -128 to +127.  This routine will ADD 128 so
    * the range is 0-255 which the Marlin firmware will accept this 
    * 128 will be subtracted on the other side
    * --------------------------------------------------------------*/
    {
        public MachineMessage msg;
        public FeederModel feeder;
        public int dist;
        public long delay, start_ms;

        public DriveTapeAdvanceCommand(FeederModel _feeder)
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            feeder = _feeder;
            // Format message
            dist = ((int)feeder.TapeInterval * 10);
            // Set how long the drive must be engaged
            delay = (dist * 40) + 50;    //delay (ms) in units of service tapeInterval
            // Generate g-code
            msg.cmd = Encoding.UTF8.GetBytes(string.Format("J102*M260 A8 B33\nM260 B1\nM260 B{0} S1*\n", (dist + 128) ));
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
            if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() > (start_ms + delay))
                return true;
            feeder.NextPartPickLocation.X = 0; feeder.NextPartPickLocation.Y = 0; feeder.NextPartPickLocation.Quality = 0;
            return false;
        }
    }
}