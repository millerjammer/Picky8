using System.Text;

namespace Picky8
{
    public class RecordCamToolSampleCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly string which;
        private readonly Position3D contact;

        public RecordCamToolSampleCommand(string which, Position3D contact)
        {
            this.which = which;
            this.contact = contact;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Record Cam Tool Sample\n");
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
            if (which == "tool")
            {
                machine.Cal.CamToolTouchX = machine.Current.X;
                machine.Cal.CamToolTouchY = machine.Current.Y;
                machine.Cal.CamToolContactX = contact.X;
                machine.Cal.CamToolContactY = contact.Y;
                machine.Cal.CamToolContactFound = contact.Quality > 0;
            }
            else
            {
                machine.Cal.CamToolCameraX = machine.Current.X;
                machine.Cal.CamToolCameraY = machine.Current.Y;
                machine.Cal.CamToolMarkX = contact.X;
                machine.Cal.CamToolMarkY = contact.Y;
                machine.Cal.CamToolMarkFound = contact.Quality > 0;
            }
            return true;
        }
    }
}
