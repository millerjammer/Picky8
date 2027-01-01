using Picky8.Models;
using System.Text;
using System.Windows;

namespace Picky8.Commands
{
    public class SelectPickListPartCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly PartModel part;

        public SelectPickListPartCommand(PartModel part)
        {
            this.part = part;
        }

        public MachineMessage GetMessage()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Select Pick List Part\n");
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            MachineModel machine = MachineModel.Instance;
            if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
                Application.Current.Dispatcher.Invoke(() => machine.SelectedPickListPart = part);
            else
                machine.SelectedPickListPart = part;
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            return true;
        }
    }
}
