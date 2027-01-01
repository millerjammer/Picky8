using Newtonsoft.Json;
using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using System.Diagnostics;
using Picky8.Models;
using Picky8.Utilities;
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
            project.Board.ClearAlignment();
            project.Board.Origin = new Position3D(machine.Current.X, machine.Current.Y);
        }

        public ICommand VerifyPlacementsCommand { get { return new RelayCommand(VerifyPlacements); } }
        private void VerifyPlacements()
        {
            if (!machine.IsHomed)
            {
                Debug.WriteLine("Verify placements blocked: machine is not homed.");
                return;
            }
            if (project.PickList == null || project.PickList.Count == 0)
            {
                Debug.WriteLine("Verify placements: pick list is empty.");
                return;
            }

            PlacementTour.Start(project.PickList, "Verify placements");
        }

        public ICommand StopPlacementTourCommand { get { return new RelayCommand(StopPlacementTour); } }
        private void StopPlacementTour()
        {
            PlacementTour.Stop();
        }

        public ICommand ClearBoardAlignmentCommand { get { return new RelayCommand(ClearBoardAlignment); } }
        private void ClearBoardAlignment()
        {
            project.Board.ClearAlignment();
        }

        public ICommand GoToAlign1Command { get { return new RelayCommand(() => GoToAlign(project.Board.Align1Designator)); } }
        public ICommand GoToAlign2Command { get { return new RelayCommand(() => GoToAlign(project.Board.Align2Designator)); } }
        public ICommand GoToAlign3Command { get { return new RelayCommand(() => GoToAlign(project.Board.Align3Designator)); } }
        public ICommand MarkAlign1Command { get { return new RelayCommand(() => MarkAlign(project.Board.Align1Designator)); } }
        public ICommand MarkAlign2Command { get { return new RelayCommand(() => MarkAlign(project.Board.Align2Designator)); } }
        public ICommand MarkAlign3Command { get { return new RelayCommand(() => MarkAlign(project.Board.Align3Designator)); } }

        private void GoToAlign(string designator)
        {
            PartModel? part = project.Board.FindAlignPart(project.PickList, designator);
            if (part == null)
            {
                Debug.WriteLine("Align go to blocked: no component selected.");
                return;
            }
            if (!machine.IsHomed)
            {
                Debug.WriteLine("Align go to blocked: machine is not homed.");
                return;
            }

            Position3D camera = part.GetPlaceCameraPosition();
            machine.Messages.Add(GCommand.G_SetPosition(camera.X, camera.Y, 0, 0, 0));
        }

        private void MarkAlign(string designator)
        {
            PartModel? part = project.Board.FindAlignPart(project.PickList, designator);
            if (part == null)
            {
                Debug.WriteLine("Align mark blocked: no component selected.");
                return;
            }

            project.Board.MarkAlignment(part.Designator, part.Placement.X, part.Placement.Y, machine.Current.X, machine.Current.Y);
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
