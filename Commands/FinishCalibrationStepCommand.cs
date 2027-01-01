using Picky8.Utilities;
using System.Text;

namespace Picky8
{
    public class FinishCalibrationStepCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly string step;

        public FinishCalibrationStepCommand(string step)
        {
            this.step = step;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Finish Calibration Step\n");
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
            CalibrationSteps.Finish(step);
            return true;
        }
    }
}
