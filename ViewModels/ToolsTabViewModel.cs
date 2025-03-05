
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using System.Diagnostics;
using Picky8.Models;



namespace Picky8
{
    public class ToolsTabViewModel : INotifyPropertyChanged 
    {
        public MachineModel Machine { get; set; }
        public ProjectModel Project { get; set; }

        private bool isPreviewUpperToolTargetActive = false;     //This is the GUI button
        public bool IsPreviewUpperToolTargetActive
        {
            get { return isPreviewUpperToolTargetActive; }
            set
            {
                isPreviewUpperToolTargetActive = value;
                if (value)
                    Machine.SelectedPickTool.PreviewToolTemplate(Machine.Cal.CalPad);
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
                    Machine.SelectedPickTool.PreviewToolTemplate(Machine.Cal.DeckPad);
                OnPropertyChanged(nameof(IsPreviewLowerToolTargetActive));
            }
        }

        public ToolsTabViewModel()
        {
            Machine = MachineModel.Instance;
            Project = ProjectModel.Instance;
         
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

      


        public ICommand SetUpperToolTemplateCommand { get { return new RelayCommand(SetUpperToolTemplate); } }
        public void SetUpperToolTemplate()
        {
            //selectedPickTool.SaveCalPosition(selectedPickTool.UpperCal);
            //selectedPickTool.UpperCal.LoadToolTemplateImage();
        }

        public ICommand SetLowerToolTemplateCommand { get { return new RelayCommand(SetLowerToolTemplate); } }
        public void SetLowerToolTemplate()
        {
            //selectedPickTool.SaveCalPosition(selectedPickTool.LowerCal);
            //selectedPickTool.LowerCal.LoadToolTemplateImage();
        }

        public ICommand RemoveToolCommand => new RelayCommand(RemoveTool);
        public void RemoveTool(object parameter)
        {
            if (parameter is PickToolModel toolToRemove)
            {
                if (Project.Tools.Contains(toolToRemove))
                {
                    Project.Tools.Remove(toolToRemove);
                }
            }
        }

        public ICommand NewToolCommand => new RelayCommand(NewTool); 
        private void NewTool(object parameter)
        {
            PickToolModel tool = new PickToolModel("New Tool");
            tool.ToolStorage.X = Constants.TOOL_ORIGIN_X;
            tool.ToolStorage.Y = Constants.TOOL_ORIGIN_Y + (Constants.TOOL_ORIGIN_Y_PITCH * Project.Tools.Count());
            tool.ToolStorage.Z = Constants.TOOL_ORIGIN_Z;
            Project.Tools.Add(tool);
        }

        public ICommand SaveToolsCommand { get { return new RelayCommand(SaveTools); } }
        private void SaveTools()
        {
            Machine.SaveTools();
        }
        
        public ICommand SetAsStorageLocationCommand { get { return new RelayCommand(SetAsStorageLocation); } }
        private void SetAsStorageLocation()
        {
            if (Machine.SelectedPickTool != null)
            {
                Machine.SelectedPickTool.ToolStorage.X = Machine.Current.X;
                Machine.SelectedPickTool.ToolStorage.Y = Machine.Current.Y;
                Machine.SelectedPickTool.ToolStorage.Z = Constants.TOOL_NOMINAL_Z_DRIVE_MM;
             //   OnPropertyChanged(nameof(PickToolList)); // Notify that the collection has changed
            }
        }

        public ICommand GoToStorageLocationCommand { get { return new RelayCommand(GoToStorageLocation); } }
        private void GoToStorageLocation()
        {
            Machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            Machine.Messages.Add(GCommand.G_SetPosition(Machine.SelectedPickTool.ToolStorage.X, Machine.SelectedPickTool.ToolStorage.Y, 0, 0, 0));
        }
        
        public ICommand GoToUpperCalPadCommand { get { return new RelayCommand(GoToUpperCalPad); } }
        private void GoToUpperCalPad()
        {
            Machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            Machine.Messages.Add(GCommand.G_SetPosition(Machine.Cal.CalPad.X, Machine.Cal.CalPad.Y, 0, 0, 0));
        }

        public ICommand GoToLowerCalPadCommand { get { return new RelayCommand(GoToLowerCalPad); } }
        private void GoToLowerCalPad()
        {
            Machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            Machine.Messages.Add(GCommand.G_SetPosition(Machine.Cal.DeckPad.X, Machine.Cal.DeckPad.Y, 0, 0, 0));
        }

        public ICommand ProbePadCommand { get { return new RelayCommand(ProbePad); } }
        private void ProbePad()
        {
            Machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
            Machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(false));
            Machine.Messages.Add(GCommand.G_SetZPosition(-2.0));
            Machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(true));

        }

        public ICommand AssignToSelectedFeederCommand { get { return new RelayCommand(assignToSelectedFeeder); } }
        private void assignToSelectedFeeder()
        {
            Machine.SelectedCassette.SelectedFeeder.PickTool = Machine.SelectedPickTool;
        }
        
        public ICommand MarkStateUnknownCommand { get { return new RelayCommand(markStateUnknown); } }
        private void markStateUnknown()
        {
            Machine.SelectedPickTool.State = PickToolModel.TipStates.Unknown;
        }

        public ICommand CalibrateToolCommand { get { return new RelayCommand(CalibrateToolTip); } }
        private void CalibrateToolTip()
        {
            Machine.SelectedPickTool.CalibrateTool();
        }

        public ICommand RetrieveToolCommand { get { return new RelayCommand(RetrieveTool); } }
        private void RetrieveTool()
        {
            
            Machine.SelectedPickTool.State = PickToolModel.TipStates.Loading;
            //Go to tool
            Machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            double x = Machine.SelectedPickTool.ToolStorage.X + Constants.CAMERA_TO_HEAD_OFFSET_X_MM;
            double y = Machine.SelectedPickTool.ToolStorage.Y + Constants.CAMERA_TO_HEAD_OFFSET_Y_MM;
            Machine.Messages.Add(GCommand.G_SetPosition(x, y, 0, 0, 0)); Machine.Messages.Add(GCommand.G_FinishMoves());
            Machine.Messages.Add(GCommand.G_ProbeZ(Machine.SelectedPickTool.ToolStorage.Z));
            Machine.Messages.Add(GCommand.G_FinishMoves());
            Machine.Messages.Add(GCommand.G_OpenToolStorage(true));
            Machine.Messages.Add(GCommand.G_SetZPosition(0));
            Machine.Messages.Add(GCommand.G_FinishMoves());
            Machine.Messages.Add(GCommand.G_OpenToolStorage(false));
  
            
        }

       
        public ICommand ReturnToolCommand { get { return new RelayCommand(ReturnTool); } }
        private void ReturnTool()
        {
            Machine.SelectedPickTool.State = PickToolModel.TipStates.Unloading;
            //Move to Camera Position
            double x = Machine.SelectedPickTool.ToolStorage.X + Constants.CAMERA_TO_HEAD_OFFSET_X_MM;
            double y = Machine.SelectedPickTool.ToolStorage.Y + Constants.CAMERA_TO_HEAD_OFFSET_Y_MM;
            Machine.Messages.Add(GCommand.G_SetPosition(x, y, 0, 0, 0));
            Machine.Messages.Add(GCommand.G_FinishMoves());
            Machine.Messages.Add(GCommand.G_OpenToolStorage(true));
            Machine.Messages.Add(GCommand.G_ProbeZ(Machine.SelectedPickTool.ToolStorage.Z));
            Machine.Messages.Add(GCommand.G_FinishMoves());
            Machine.Messages.Add(GCommand.G_OpenToolStorage(false));
            Machine.Messages.Add(GCommand.G_SetZPosition(0));
            Machine.Messages.Add(GCommand.G_FinishMoves());
        }   

        public event PropertyChangedEventHandler PropertyChanged;
        
    }
}
