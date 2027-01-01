using Picky8.Models;
using System.Diagnostics;

namespace Picky8.Utilities
{
    public static class PlacementTour
    {
        private static readonly List<MachineMessage> queued = new List<MachineMessage>();

        public static void Start(IEnumerable<PartModel> parts, string label)
        {
            MachineModel machine = MachineModel.Instance;
            if (!machine.IsHomed)
            {
                Debug.WriteLine(label + " blocked: machine is not homed.");
                return;
            }

            List<PartModel> tourParts = parts?.Where(part => part != null).ToList() ?? new List<PartModel>();
            if (tourParts.Count == 0)
            {
                Debug.WriteLine(label + ": no placements selected.");
                return;
            }

            Stop();
            Debug.WriteLine(label + ": moving camera over " + tourParts.Count + " place locations.");
            Queue(GCommand.G_SetZPosition(0));
            Queue(GCommand.G_FinishMoves());
            foreach (PartModel part in tourParts)
            {
                Position3D camera = part.GetPlaceCameraPosition();
                Queue(GCommand.SelectPickListPart(part));
                Queue(GCommand.G_SetPosition(camera.X, camera.Y, 0, 0, 0));
                Queue(GCommand.G_FinishMoves());
                Queue(GCommand.Delay(800));
            }
        }

        public static void Stop()
        {
            MachineModel machine = MachineModel.Instance;
            foreach (MachineMessage message in queued.OrderByDescending(item => machine.Messages.IndexOf(item)).ToList())
            {
                int index = machine.Messages.IndexOf(message);
                if (index < 0)
                    continue;
                // Only drop commands that have not started. Removing a completed
                // command would leave RxMessageCount past the remaining queue.
                if (index < machine.RxMessageCount)
                    continue;
                machine.Messages.RemoveAt(index);
            }
            queued.Clear();
            Debug.WriteLine("Placement tour stopped.");
        }

        private static void Queue(MachineMessage message)
        {
            queued.Add(message);
            MachineModel.Instance.Messages.Add(message);
        }
    }
}
