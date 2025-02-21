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

    public class ProjectViewModel : INotifyPropertyChanged
    {
        private object selectedItem;
        public object SelectedItem
        {
            get { return selectedItem; }
            set {   selectedItem = value; OnPropertyChanged(nameof(SelectedItem));  UpdateContentView();  }
        }

        private UserControl currentView;
        public UserControl CurrentView
        {
            get { return currentView; }
            set { currentView = value; OnPropertyChanged(nameof(CurrentView));  }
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

        public ProjectModel Project { get; set; }

        public ObservableCollection<object> Projects { get; set; }
                
        public ProjectViewModel()
        {

            Project = ProjectModel.Instance;

            Project.Tools.Add(new PickToolModel("tool 1"));
            Project.Tools.Add(new PickToolModel("tool 2"));
            
            // Create sample Cassettes and Feeders
            var cassette1 = new CassetteModel { Name = "Cassette 1" };
            cassette1.Feeders.Add(new FeederModel { Name = "Feeder 1A" });
            cassette1.Feeders.Add(new FeederModel { Name = "Feeder 1B" });

            var cassette2 = new CassetteModel { Name = "Cassette 2" };
            cassette2.Feeders.Add(new FeederModel { Name = "Feeder 2A" });

            Project.Cassettes.Add(cassette1);
            Project.Cassettes.Add(cassette2);

            PickListView = new PickListView(this);
            BoardView = new BoardView(this);
            

            // Create Board category
            BoardCategory boardCategory = new BoardCategory { Name = Project.Board.Name };

            // Create Cassettes category
            CassetteCategory cassettesCategory = new CassetteCategory { Name = "Cassettes", Items = Project.Cassettes };

            // Create Tools category
            ToolCategory toolsCategory = new ToolCategory { Name = "Tools", Items = Project.Tools };

            // Store everything inside the observable collection
            Projects = new ObservableCollection<object> { Project, boardCategory, toolsCategory, cassettesCategory };

        }

        public ICommand RemoveFeederCommand => new RelayCommand(RemoveFeeder);
        public void RemoveFeeder(object parameter)
        {
            Debug.WriteLine("Remove Feeder");
            if (parameter is FeederModel feederToRemove)
            {
                Debug.WriteLine("Is Feeder");
                var project = ProjectModel.Instance;

                // Search through all Cassettes and remove the Feeder
                foreach (var cassette in project.Cassettes)
                {
                    if (cassette.Feeders.Contains(feederToRemove))
                    {
                        cassette.Feeders.Remove(feederToRemove);
                        Debug.WriteLine("Removed Feeder");
                        break; // Exit once the feeder is found and removed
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

        }

        public ICommand RemoveCassetteCommand => new RelayCommand(RemoveCassette);
        public void RemoveCassette(object parameter)
        {
            Debug.WriteLine("Remove Cassette");
            if (parameter is CassetteModel cassetteToRemove)
            {
                var project = ProjectModel.Instance;
                // Search through all Cassettes and remove the match
                if (project.Cassettes.Contains(cassetteToRemove))
                {
                    //CassettesCategory.Items.Remove(cassetteToRemove);
                    project.Cassettes.Remove(cassetteToRemove);
                    Debug.WriteLine("Removed Cassette");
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

        }

        private void UpdateContentView()
        {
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

