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

        public static void Stop()
        {
            MachineModel machine = MachineModel.Instance;
            foreach (MachineMessage message in queued.OrderByDescending(item => machine.Messages.IndexOf(item)).ToList())
            {
                int index = machine.Messages.IndexOf(message);
                if (index < 0 || index < machine.RxMessageCount)
                    continue;
                machine.Messages.RemoveAt(index);
            }
            queued.Clear();
            Debug.WriteLine("Calibration tour stopped.");
        }
    }
}
