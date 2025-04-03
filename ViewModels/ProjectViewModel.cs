using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using Picky8.Models;
using System.Diagnostics;
using Newtonsoft.Json;
using System.Windows.Controls;
using System.Collections.Specialized;
using Picky8.Views;
using Picky8.Dialogs;


namespace Picky8.ViewModels
{
    public class CassetteCategory
    {
        public string Name { get; set; }
        public ObservableCollection<CassetteModel> Items { get; set; }
    }

    public class ToolCategory
    {
        public string Name { get; set; }
        public ObservableCollection<PickToolModel> Items { get; set; }
    }

    public class BoardCategory
    {
        public string Name { get; set; }
    }

    public class UnassignedCategory
    {
        public string Name { get; set; }
        public ObservableCollection<FeederModel> Items { get; set; }
    }

    public class ProjectViewModel : INotifyPropertyChanged
    {
        private object selectedItem;
        public object SelectedItem
        {
            get { return selectedItem; }
            set { selectedItem = value; OnPropertyChanged(nameof(SelectedItem)); UpdateContentView(); }
        }

        private UserControl currentView;
        public UserControl CurrentView
        {
            get { return currentView; }
            set { currentView = value; OnPropertyChanged(nameof(CurrentView)); }
        }

        private PickListView pickListView;
        public PickListView PickListView
        {
            get { return pickListView; }
            set { pickListView = value; OnPropertyChanged(nameof(PickListView)); }
        }

        private BoardView boardView;
        public BoardView BoardView
        {
            get { return boardView; }
            set { boardView = value; OnPropertyChanged(nameof(BoardView)); }
        }

        private PickToolView toolsView;
        public PickToolView ToolsView
        {
            get { return toolsView; }
            set { toolsView = value; OnPropertyChanged(nameof(ToolsView)); }
        }

        private FeederView feederView;
        public FeederView FeederView
        {
            get { return feederView; }
            set { feederView = value; OnPropertyChanged(nameof(FeederView)); }
        }

        public ProjectModel project { get; set; }
        public MachineModel machine { get; set; }

        BoardCategory boardCategory { get; set; }
        CassetteCategory cassettesCategory { get; set; }
        ToolCategory toolsCategory { get; set; }
        UnassignedCategory unassignedCategory { get; set; }

        public ObservableCollection<object> Projects { get; set; }

        public ProjectViewModel()
        {
            project = ProjectModel.Instance;
            machine = MachineModel.Instance;
              
            // Create Views
            PickListView = new PickListView(this);
            BoardView = new BoardView(this);
          
            // Create Categories
            boardCategory = new BoardCategory { Name = project.Board.Name };
            cassettesCategory = new CassetteCategory { Name = "Cassettes", Items = project.Cassettes };
            toolsCategory = new ToolCategory { Name = "Tools", Items = project.Tools };
            unassignedCategory = new UnassignedCategory { Name = "Unassigned", Items = project.Unassigned };

            // Store everything inside the observable collection
            Projects = new ObservableCollection<object> { project, boardCategory, toolsCategory, cassettesCategory, unassignedCategory };
        }

        public ICommand RemoveFeederCommand => new RelayCommand(RemoveFeeder);
        public void RemoveFeeder(object parameter)
        {
            if (parameter is FeederModel feederToRemove)
            {
                var project = ProjectModel.Instance;
                // Search the unassigned and display a dialog if it's gonna be deleted
                if (project.Unassigned.Contains(feederToRemove))
                {
                    project.Unassigned.Remove(feederToRemove);
                    return;
                }
                // Search through all Cassettes and remove the Feeder
                foreach (var cassette in project.Cassettes)
                {
                    if (cassette.Feeders.Contains(feederToRemove))
                    {
                        cassette.Feeders.Remove(feederToRemove);
                        project.Unassigned.Add(feederToRemove);
                        //Search through all Parts on PickList,matching assigned feeder
                        foreach (var part in project.PickList)
                        {
                            if (part.AssignedFeeder == feederToRemove)
                            {
                                part.AssignedFeeder = null;
                            }
                        }
                        break; // Exit once the feeder is found and removed
                    }
                }
            }
        }

        public ICommand ReassignFeederCommand => new RelayCommand(ReassignFeeder);
        public void ReassignFeeder(object parameter)
        {
            if (parameter is FeederModel feederToReassign)
            {
                var project = ProjectModel.Instance;
                
                // Create Dialog to Select a Cassette 
                var dialog = new SelectDialog();
                dialog.DataContext = new DialogViewModel
                {
                    Title = "Reassign Feeder Cassette",
                    BodyMessage = "Select destination cassette:",
                    CassetteItems = project.Cassettes,
                    Button1Text = "OK",
                    Button2Text = "Cancel",
                    Button1Command = new RelayCommand(() => dialog.DialogResult = true),
                    Button2Command = new RelayCommand(() => dialog.DialogResult = false),

                };
                dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;

                if (dialog.ShowDialog() == true)
                {
                    if (dialog.DataContext is DialogViewModel vm)
                    {
                        // Search through the unassigned and remove if found 
                        if(project.Unassigned.Contains(feederToReassign))
                        {
                            project.Unassigned.Remove(feederToReassign);
                        }
                        // Search through all Cassettes and remove the Feeder
                        foreach (var cassette in project.Cassettes)
                        {
                            if (cassette.Feeders.Contains(feederToReassign))
                            {
                                cassette.Feeders.Remove(feederToReassign);
                            }
                            else
                            {
                                break;
                            }
                        }
                        // Add feeder to selected Cassette
                        vm.SelectedCassette.Feeders.Add(feederToReassign);
                    }
                }
            }
        }



        public ICommand ExportFeederCommand => new RelayCommand(ExportFeeder);
        public void ExportFeeder(object parameter)
        {

        }

        public ICommand RenameFeederCommand => new RelayCommand(RenameFeeder);
        public void RenameFeeder(object parameter)
        {
            if (parameter is FeederModel feederToRename)
            {
                feederToRename.Rename();
            }
        }

        public ICommand RemoveCassetteCommand => new RelayCommand(RemoveCassette);
        public void RemoveCassette(object parameter)
        {
            if (parameter is CassetteModel cassetteToRemove)
            {
                var project = ProjectModel.Instance;
                // Search through all Cassettes and remove the match
                if (project.Cassettes.Contains(cassetteToRemove))
                {
                    //CassettesCategory.Items.Remove(cassetteToRemove);
                    project.Cassettes.Remove(cassetteToRemove);
                }
            }
        }

        public ICommand RemoveToolCommand => new RelayCommand(RemoveTool);
        public void RemoveTool(object parameter)
        {
            if (parameter is PickToolModel toolToRemove)
            {
                if (project.Tools.Contains(toolToRemove))
                {
                    project.Tools.Remove(toolToRemove);
                }
            }
        }

        public ICommand ExportCassetteCommand => new RelayCommand(ExportCassette);
        public void ExportCassette(object parameter)
        {

        }

        public ICommand RenameCassetteCommand => new RelayCommand(RenameCassette);
        public void RenameCassette(object parameter)
        {
            if (parameter is CassetteModel cassetteToRename)
            {
                cassetteToRename.Rename();
            }
        }

        private void UpdateContentView()
            /*--------------------------------------
             * Called when an object is selected
             * -------------------------------------*/
        {
            machine.SelectedCassette = null;

            if (SelectedItem is ProjectModel)
            {
                CurrentView = PickListView;
            }
            else if (SelectedItem is BoardCategory)
            {
                Debug.WriteLine("board");
                CurrentView = BoardView;
            }
            else if (SelectedItem is PickToolModel pickToolModel)
            {
                Debug.WriteLine("tool");
                CurrentView = new PickToolView(pickToolModel);
                machine.SelectedPickTool = pickToolModel;
                machine.SelectedPickTool.LoadImagery();
            }
            else if (SelectedItem is CassetteModel cassetteModel)
            {
                Debug.WriteLine("cassette");
                CurrentView = new CassetteView(cassetteModel);
                machine.SelectedCassette = cassetteModel;
            }
            else if (SelectedItem is FeederModel feederModel)
            {
                Debug.WriteLine("feeder " + feederModel.Part.Description);
                CurrentView = new FeederView(feederModel);
                machine.SelectedCassette = project.Cassettes.FirstOrDefault(c => c.Feeders.Contains(feederModel));
                if (machine.SelectedCassette != null)
                {
                    machine.SelectedCassette.SelectedFeeder = feederModel;
                    Debug.WriteLine("feeder " + feederModel.Part.Description);
                }
            }
            else
            {
                Debug.WriteLine(SelectedItem.GetType().Name);
                CurrentView = null; // Or another default view
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

