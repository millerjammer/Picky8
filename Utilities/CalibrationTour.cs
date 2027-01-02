using System.Diagnostics;

namespace Picky8.Utilities
{
    public static class CalibrationTour
    {
        private static readonly List<MachineMessage> queued = new List<MachineMessage>();

        public static int XyFeed
        {
            get
            {
                int rate = MachineModel.Instance.Settings.RateXY;
                if (rate <= 0)
                    rate = 3000;
                // Marlin feed is mm/min. 200 mm/s is 12000 mm/min.
                return Math.Min(rate, 12000);
            }
        }

        public static void Begin()
        {
            Stop();
            queued.Clear();
        }

        public static void Queue(MachineMessage message)
        {
            MachineModel.Instance.Messages.Add(message);
            queued.Add(message);
        }

        public static void MoveXY(double x, double y)
        {
            MachineMessage msg = new MachineMessage();
            msg.target.x = x;
            msg.target.y = y;
            msg.timeout = Constants.MOTION_COMMAND_TIMEOUT_MS;
            msg.cmd = GCodeFormat.Bytes("G0 X{0} Y{1} F{2}\n", x, y, XyFeed);
            Queue(msg);
        }

        public static void Abort(string resultMessage)
        {
            Stop();
            MachineModel machine = MachineModel.Instance;
            for (int index = machine.Messages.Count - 1; index > machine.RxMessageCount; index--)
                machine.Messages.RemoveAt(index);
            machine.Messages.Add(GCommand.G_SetZPosition(0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Cal.PendingCamToolReady = false;
            machine.Cal.PendingScaleReady = false;
            machine.Cal.PendingRunoutReady = false;
            machine.Cal.PendingVerifyReady = false;
            if (!string.IsNullOrWhiteSpace(resultMessage))
            {
                machine.Cal.PendingCamToolResult = resultMessage;
                machine.Cal.PendingScaleResult = resultMessage;
                machine.Cal.PendingRunoutResult = resultMessage;
                machine.Cal.PendingVerifyResult = resultMessage;
            }
            machine.Cal.RefreshStepStatus();
            Debug.WriteLine(resultMessage);
        }

        public static void Stop()
        {
            MachineModel machine = MachineModel.Instance;
            foreach (MachineMessage message in queued.OrderByDescending(item => machine.Messages.IndexOf(item)).ToList())
            {
                int index = machine.Messages.IndexOf(message);
                // Leave the command that is currently executing. Removing it shifts the
                // next command into RxMessageCount and the queue can skip or stall.
                if (index < 0 || index <= machine.RxMessageCount)
                    continue;
                machine.Messages.RemoveAt(index);
            }
            queued.Clear();
            Debug.WriteLine("Calibration tour stopped.");
        }
    }
}
