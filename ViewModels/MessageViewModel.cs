using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;


namespace Picky8
{
    internal class MessageViewModel : INotifyPropertyChanged
    {
        public MachineModel machine { get; set; }

        public ObservableCollection<MachineMessage> Messages
        {
            get { return machine.Messages; }
            set { machine.Messages = value; OnPropertyChanged(nameof(machine.Messages)); }
        }
              
        public string GCodeCommand
        {
            get { return machine.Settings.GCodeCommand; }
            set { machine.Settings.GCodeCommand = value; }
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

        public ICommand SendCustomCommand { get { return new RelayCommand(SendCustom); } }
        private void SendCustom()
        {
            Console.WriteLine("Send Custom");
            machine.Settings.Response = null;
            machine.Messages.Add(GCommand.SendCustomGCode(GCodeCommand, 2000));
        }
    }
}
