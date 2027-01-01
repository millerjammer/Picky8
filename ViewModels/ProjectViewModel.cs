using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using Picky8.Models;
using System.Diagnostics;
using Newtonsoft.Json;
using System.Windows.Controls;
using Picky8.Views;
using Picky8.Dialogs;
using System.IO;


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
    
    public class UnassignedCategory
    {
        public string Name { get; set; }
        public ObservableCollection<FeederModel> Items { get; set; }
    }
       
    public class ProjectCategory
    {
        public string Name { get; set; }
        public ObservableCollection<ProjectStatusItem> Items { get; set; }
    }
          

    public class ProjectViewModel : INotifyPropertyChanged
    {
        public ProjectModel project { get; set; }
        public MachineModel machine { get; set; }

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

        private LogListView logListView;
        public LogListView LogListView
        {
            get { return logListView; }
            set { logListView = value; OnPropertyChanged(nameof(LogListView)); }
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

        ProjectCategory projectCategory { get; set; }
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
            LogListView = new LogListView(this);
            boardView = new BoardView();

            // Create Categories
            projectCategory = new ProjectCategory { Name = "Project", Items = project.ProjectStatus };
            cassettesCategory = new CassetteCategory { Name = "Cassettes", Items = project.Cassettes };
            toolsCategory = new ToolCategory { Name = "Tools", Items = project.Tools };
            unassignedCategory = new UnassignedCategory { Name = "Unassigned", Items = project.Unassigned };

            // Store everything inside the observable collection
            Projects = new ObservableCollection<object> { projectCategory, toolsCategory, cassettesCategory, unassignedCategory };
        }

        public ICommand RemoveFeederCommand => new RelayCommand(RemoveFeeder);
        public void RemoveFeeder(object parameter)
        {
            if (parameter is FeederModel feederToRemove)
            {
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

        public ICommand ExportToolCommand => new RelayCommand(ExportTool);
        public void ExportTool(object parameter)
        {
            if (parameter is not PickToolModel toolToExport)
                return;

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Title = "Export Tool",
                Filter = "Tool Files (*" + Constants.TOOL_FILE_EXT + ")|*" + Constants.TOOL_FILE_EXT + "|JSON Files (*.json)|*.json|All Files (*.*)|*.*",
                FileName = SanitizeFileName(toolToExport.Description) + Constants.TOOL_FILE_EXT,
                InitialDirectory = string.IsNullOrWhiteSpace(project.Path)
                    ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                    : project.Path
            };

            if (saveFileDialog.ShowDialog() != true)
                return;

            try
            {
                File.WriteAllText(saveFileDialog.FileName, JsonConvert.SerializeObject(toolToExport, new JsonSerializerSettings
                {
                    Formatting = Formatting.Indented,
                    ReferenceLoopHandling = ReferenceLoopHandling.Ignore
                }));
            }
            catch (Exception ex)
            {
                var dialog = new ConfirmationDialog();
                dialog.DataContext = new DialogViewModel
                {
                    Title = "Couldn't Export Tool",
                    BodyMessage = "Could not export:\r" + saveFileDialog.FileName + "\r" + ex.Message,
                    Button1Text = "OK",
                    Button1Command = new RelayCommand(() => dialog.Close())
                };
                dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dialog.Show();
            }
        }

        public ICommand RenameToolCommand => new RelayCommand(RenameTool);
        public void RenameTool(object parameter)
        {
            if (parameter is PickToolModel toolToRename)
            {
                toolToRename.Rename();
            }
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "tool";

            foreach (char invalid in System.IO.Path.GetInvalidFileNameChars())
                name = name.Replace(invalid, '_');
            return name.Trim();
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

        public ICommand RenameBoardCommand => new RelayCommand(RenameBoard);
        public void RenameBoard(object parameter)
        {
            project.RenameBoard();
        }

        public ICommand BrowsePickListCommand => new RelayCommand(BrowsePickList);
        public void BrowsePickList(object parameter)
        {
            project.ImportPickNPlace();
        }

        private void UpdateContentView()
            /*--------------------------------------
             * Called when an object is selected
             * -------------------------------------*/
        {
            machine.SelectedCassette = null;

            if (SelectedItem is ProjectStatusItem item)
            {
                
                if (project.ProjectStatus.IndexOf(item) == 0)
                    CurrentView = BoardView;// new BoardView();
                else if (project.ProjectStatus.IndexOf(item) == 1)
                    CurrentView = PickListView;// new PickListView(this);
                else if (project.ProjectStatus.IndexOf(item) == 2)
                    CurrentView = LogListView;
            }
           
            else if (SelectedItem is PickToolModel pickToolModel)
            {
                pickToolModel.EnsureCalibration();
                CurrentView = new PickToolView(pickToolModel);
                machine.SelectedPickTool = pickToolModel;
                machine.SelectedPickTool.ToolCal.LoadToolOffsetTemplateImage();
                machine.SelectedPickTool.ToolCal.LoadToolCalImage();
            }
            else if (SelectedItem is CassetteModel cassetteModel)
            {
                Debug.WriteLine("cassette");
                CurrentView = new CassetteView(cassetteModel);
                machine.SelectedCassette = cassetteModel;
            }
            else if (SelectedItem is FeederModel feederModel)
            {
                Debug.WriteLine("feeder" + feederModel.Part.Description);
                CurrentView = new FeederView(feederModel);
                machine.SelectedCassette = project.Cassettes.FirstOrDefault(c => c.Feeders.Contains(feederModel));
                if (machine.SelectedCassette != null)
                {
                    machine.SelectedCassette.SelectedFeeder = feederModel;
                    Debug.WriteLine("feeder" + feederModel.Part.Description);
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

