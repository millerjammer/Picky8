using System.Text;

namespace Picky8
{
    public class RecordRunoutSampleCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly double angle;
        private readonly Position3D contact;
        private readonly Position3D shadow;

        public RecordRunoutSampleCommand(double angle, Position3D contact, Position3D shadow)
        {
            this.angle = angle;
            this.contact = contact;
            this.shadow = shadow;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Record Runout Sample\n");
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
            if (contact.Quality > 0)
            {
                machine.Cal.RunoutSamples.Add(new Position3D
                {
                    X = contact.X,
                    Y = contact.Y,
                    Angle = angle,
                    Z = shadow != null && shadow.Quality > 0 ? shadow.X : contact.X,
                    Width = shadow != null && shadow.Quality > 0 ? shadow.Y : contact.Y
                });
            }
            return true;
        }
    }
}
