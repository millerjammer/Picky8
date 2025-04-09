using Newtonsoft.Json;
using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using System.Diagnostics;
using Picky8.Models;
using System.Xaml.Schema;

namespace Picky8
{
    public class BoardViewModel : INotifyPropertyChanged
    {
        MachineModel machine = MachineModel.Instance;
        public ProjectModel project { get; set; }
        
        private int placementQueue = 0; 

        private string _boardPlayPauseIcon;
        public string boardPlayPauseIcon
        {
            get { return _boardPlayPauseIcon; }
            set { _boardPlayPauseIcon = value; OnPropertyChanged(nameof(boardPlayPauseIcon)); }
        }

        private string _boardPlayPauseText;
        public string boardPlayPauseText
        {
            get { return _boardPlayPauseText; }
            set { _boardPlayPauseText = value; OnPropertyChanged(nameof(boardPlayPauseText)); }
        }
                
        public BoardViewModel()
        {
            project = ProjectModel.Instance;
            boardPlayPauseText = "Place";
            boardPlayPauseIcon = Constants.PLAY_ICON;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public ICommand GoToBoardOriginCommand { get { return new RelayCommand(GoToPCBOrigin); } }
        private void GoToPCBOrigin()
        {
            Debug.WriteLine("Go To PCB Origin");
            machine.Messages.Add(GCommand.G_SetPosition(project.Board.Origin.X, project.Board.Origin.Y, 0, 0, 0));
        }

        public ICommand SetAsBoardOriginCommand { get { return new RelayCommand(SetAsPCBOrigin); } }
        private void SetAsPCBOrigin()
        {
            Debug.WriteLine("Set As PCB Origin");
            project.Board.Origin = new Position3D(machine.Current.X, machine.Current.Y);
        }

        public ICommand OnBoardPlayPauseCommand { get { return new RelayCommand(OnBoardPlayPause); } }
        private void OnBoardPlayPause()
        {
            if (boardPlayPauseText == "Place")
            {
                boardPlayPauseText = "Pause";
                boardPlayPauseIcon = Constants.PAUSE_ICON;
                machine.isMachinePaused = false;
                         
            }
            else
            {
                boardPlayPauseText = "Place";
                boardPlayPauseIcon = Constants.PLAY_ICON;
                machine.isMachinePaused = true;
            }
        }
    }
}
