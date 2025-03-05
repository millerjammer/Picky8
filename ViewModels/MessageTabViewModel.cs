using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Picky8.ViewModels
{
    public class MessageTabViewModel : INotifyPropertyChanged
    {
        public MachineModel machine;

        private string _playPauseIcon;
        public string playPauseIcon
        {
            get { return _playPauseIcon; }
            set { _playPauseIcon = value; OnPropertyChanged(nameof(playPauseIcon)); }
        }

        private string _playPauseText;
        public string playPauseText
        {
            get { return _playPauseText; }
            set { _playPauseText = value; OnPropertyChanged(nameof(playPauseText)); }
        }


        public MessageTabViewModel()
        {
            machine = MachineModel.Instance;
            playPauseText = "Pause";
            playPauseIcon = Constants.PAUSE_ICON;
        }

        public ICommand MessagesStepCommand { get { return new RelayCommand(OnNext); } }
        private void OnNext()
        {
            if (machine.Messages.Count > 0)
            {
                machine.advanceNextMessage = true;
            }
        }

        public ICommand MessagesClearAllCommand { get { return new RelayCommand(OnClearAll); } }
        private void OnClearAll()
        {
            machine.Messages.Clear();
            machine.upCamera.CancelAllRequests();
            machine.downCamera.CancelAllRequests();
            machine.RxMessageCount = 0;
        }

        public ICommand MessagesPlayPauseCommand { get { return new RelayCommand(OnPlayPause); } }
        private void OnPlayPause()
        {
            machine.isMachinePaused = !machine.isMachinePaused;

            if (playPauseText == "Play")
            {
                playPauseText = "Pause";
                playPauseIcon = Constants.PAUSE_ICON;
                machine.isMachinePaused = false;
            }
            else
            {
                playPauseText = "Play";
                playPauseIcon = Constants.PLAY_ICON;
                
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
