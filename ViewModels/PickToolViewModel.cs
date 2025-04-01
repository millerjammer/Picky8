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

        private bool isPreviewUpperToolTargetActive = false;     //This is the GUI button
        public bool IsPreviewUpperToolTargetActive
        {
            get { return isPreviewUpperToolTargetActive; }
            set
            {
                isPreviewUpperToolTargetActive = value;
                if (value)
                    machine.SelectedPickTool.PreviewToolTemplate(machine.Cal.CalPad);
                OnPropertyChanged(nameof(IsPreviewUpperToolTargetActive));
            }
        }

        private bool isPreviewLowerToolTargetActive = false;     //This is the GUI button
        public bool IsPreviewLowerToolTargetActive
        {
            get { return isPreviewLowerToolTargetActive; }
            set
            {
                isPreviewLowerToolTargetActive = value;
                if (value)
                    machine.SelectedPickTool.PreviewToolTemplate(machine.Settings.GetArea(Constants.AREA_DECK_PAD_NAME).GetCenter());
                OnPropertyChanged(nameof(IsPreviewLowerToolTargetActive));
            }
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

        public ICommand SetUpperToolTemplateCommand { get { return new RelayCommand(SetUpperToolTemplate); } }
        public void SetUpperToolTemplate()
        {
            machine.SelectedPickTool.SaveCalPosition(machine.SelectedPickTool.UpperCal);
            machine.SelectedPickTool.UpperCal.LoadToolTemplateImage();
        }

        public ICommand SetLowerToolTemplateCommand { get { return new RelayCommand(SetLowerToolTemplate); } }
        public void SetLowerToolTemplate()
        {
            machine.SelectedPickTool.SaveCalPosition(machine.SelectedPickTool.LowerCal);
            machine.SelectedPickTool.LowerCal.LoadToolTemplateImage();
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
