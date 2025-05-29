using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Input;


namespace Picky8
{
    public class CalibrationViewModel : INotifyPropertyChanged
    {
        public MachineModel machine { get; set; }
                                
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public CalibrationViewModel()
        {
            machine = MachineModel.Instance;
        }

        /*-----------------*/

        public ICommand SetToolTargetCommand { get { return new RelayCommand(SetToolTarget); } }
        private void SetToolTarget()
        {
            machine.Cal.ToolTarget.X = machine.Current.X; machine.Cal.ToolTarget.Y = machine.Current.Y;
        }

        public ICommand GoToToolTargetCommand { get { return new RelayCommand(GoToToolTarget); } }
        private void GoToToolTarget()
        {
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.ToolTarget.X, machine.Cal.ToolTarget.Y, 0, 0, 0));
        }

        public ICommand SetStepOriginCommand { get { return new RelayCommand(SetStepOrigin); } }
        private void SetStepOrigin()
        {
            machine.Cal.Target.StepPad.X = machine.Current.X; machine.Cal.Target.StepPad.Y = machine.Current.Y;
        }

        public ICommand GoToStepOriginCommand { get { return new RelayCommand(GoToStepOrigin); } }
        private void GoToStepOrigin()
        {
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.Target.StepPad.X, machine.Cal.Target.StepPad.Y, 0, 0, 0));
        }
                             

        public ICommand CalibrateUpperMMPerPixCommand { get { return new RelayCommand(CalibrateUpperMMPerPix); } }
        private void CalibrateUpperMMPerPix()
        {
            resetPreviewToggles();
            machine.Cal.Target.CalibrateMMPerPixelAtZ(true);
        }

        public ICommand CalibrateLowerMMPerPixCommand { get { return new RelayCommand(CalibrateLowerMMPerPix); } }
        private void CalibrateLowerMMPerPix()
        {
            resetPreviewToggles();
            machine.Cal.Target.CalibrateMMPerPixelAtZ(false);
        }

        public ICommand TestUpperMMPerPixCommand { get { return new RelayCommand(TestUpperMMPerPix); } }
        private void TestUpperMMPerPix()
        {
            machine.Cal.Target.TestMMPerPixelAtZ(true);
        }

        public ICommand TestLowerMMPerPixCommand { get { return new RelayCommand(TestLowerMMPerPix); } }
        private void TestLowerMMPerPix()
        {
            machine.Cal.Target.TestMMPerPixelAtZ(false);
        }

        public ICommand CalibrateMMPerStepCommand { get { return new RelayCommand(CalibrateMMPerStep); } }
        private void CalibrateMMPerStep()
        {
            machine.Cal.Target.CalibrateMMPerStep();
        }

        public ICommand TestMMPerStepCommand { get { return new RelayCommand(TestMMPerStep); } }
        private void TestMMPerStep()
        {
            Position3D grid = machine.Cal.Target.GridOrigin;
            machine.Messages.Add(GCommand.SetCamera(machine.Cal.Target.gridSettings, machine.downCamera));
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(true));
            // For the x = 0, y = 0 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X, grid.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            // For the x = 0, y = 1 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X, grid.Y + grid.Height, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            //For the x = 1, y = 1 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X + grid.Width, grid.Y + grid.Height, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            //For the x = 1, y = 0 position
            machine.Messages.Add(GCommand.G_SetPosition(grid.X + grid.Width, grid.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(500));
            // Back to Start
            machine.Messages.Add(GCommand.G_SetPosition(grid.X, grid.Y, 0, 0, 0));
        }

        private void resetPreviewToggles()
        {
            machine.Cal.IsPreviewLowerTargetActive = false;
            machine.Cal.IsPreviewUpperTargetActive = false;
            machine.Cal.IsPreviewGridActive = false;
        }
    }
}
