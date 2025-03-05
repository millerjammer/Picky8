using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;


namespace Picky8
{
    internal class MessageViewModel : INotifyPropertyChanged
    {
        private MachineModel machine;

        public ObservableCollection<MachineMessage> Messages
        {
            get { return machine.Messages; }
            set { machine.Messages = value; OnPropertyChanged(nameof(machine.Messages)); }
        }
           

        public MessageViewModel()
        {
            machine = MachineModel.Instance;
            
        }

        public MachineMessage selectedMachineMessage
        {
            get { return machine.SelectedMachineMessage; }
            set { machine.SelectedMachineMessage = value; OnPropertyChanged(nameof(selectedMachineMessage)); }
        }
         
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
