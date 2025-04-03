using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using Picky8.Models;

namespace Picky8.ViewModels
{
    class PickToolViewModel : INotifyPropertyChanged
    {

        public MachineModel machine { get; set; }

        private PickToolModel pickTool;
        public PickToolModel PickTool
        {
            get { return pickTool; }
            set { pickTool = value; OnPropertyChanged(nameof(PickTool)); }
        }
        
        public PickToolViewModel(PickToolModel pickTool)
        {
            this.PickTool = pickTool;
            machine = MachineModel.Instance;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
               

        public ICommand SetAsStorageLocationCommand { get { return new RelayCommand(SetAsStorageLocation); } }
        private void SetAsStorageLocation()
        {
            if (machine.SelectedPickTool != null)
            {
                machine.SelectedPickTool.ToolStorage.X = machine.Current.X;
                machine.SelectedPickTool.ToolStorage.Y = machine.Current.Y;
                machine.SelectedPickTool.ToolStorage.Z = Constants.TOOL_NOMINAL_Z_DRIVE_MM;
            }
        }

        public ICommand GoToStorageLocationCommand { get { return new RelayCommand(GoToStorageLocation); } }
        private void GoToStorageLocation()
        {
            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_SetPosition(machine.SelectedPickTool.ToolStorage.X, machine.SelectedPickTool.ToolStorage.Y, 0, 0, 0));
        }

    }
}
