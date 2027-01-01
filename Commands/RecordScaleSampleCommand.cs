using System.Text;

namespace Picky8
{
    public class RecordScaleSampleCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly Position3D contact;

        public RecordScaleSampleCommand(Position3D contact)
        {
            this.contact = contact;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Record Scale Sample\n");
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
                machine.Cal.UpCamScaleSamples.Add((machine.Current.X, machine.Current.Y, contact.X, contact.Y));
            }
            return true;
        }
    }
}
