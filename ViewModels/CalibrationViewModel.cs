using System.ComponentModel;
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
                
               
        public ICommand CalZProbeCommand { get { return new RelayCommand(CalZProbe); } }
        private void CalZProbe()
        {
            machine.Messages.Add(GCommand.G_SetPosition(machine.Cal.CalPad.X + Constants.CAMERA_TO_HEAD_OFFSET_X_MM, machine.Cal.CalPad.Y + Constants.CAMERA_TO_HEAD_OFFSET_Y_MM, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            machine.Messages.Add(GCommand.GetZProbe(machine.Cal.CalPad));
            machine.Messages.Add(GCommand.G_SetZPosition(0));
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
                
        private void resetPreviewToggles()
        {
            machine.Cal.IsPreviewLowerTargetActive = false;
            machine.Cal.IsPreviewUpperTargetActive = false;
            machine.Cal.IsPreviewGridActive = false;
        }
    }
}
