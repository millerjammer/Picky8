using Picky8.Utilities;
using System.Text;

namespace Picky8
{
    public class AbortCalibrationIfMissingCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly Position3D result;
        private readonly string message;

        public AbortCalibrationIfMissingCommand(Position3D result, string message)
        {
            this.result = result;
            this.message = message;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Abort Calibration If Missing\n");
        }

        public MachineMessage GetMessage() => msg;
        public bool PreMessageCommand(MachineMessage msg) => true;

        public bool PostMessageCommand(MachineMessage msg)
        {
            if (result != null && result.Quality > 0)
                return true;
            CalibrationTour.Abort(message);
            return true;
        }
    }
}
