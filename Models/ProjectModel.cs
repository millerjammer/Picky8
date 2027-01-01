using Microsoft.Win32;
using Newtonsoft.Json;
using Picky8.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization;
using static Picky8.Models.PickToolModel;
using Picky8.Utilities;
using System.Security.Cryptography;
using OpenCvSharp.Dnn;
using System.Collections;


namespace Picky8.Models
{

   

    public class ProjectModel : INotifyPropertyChanged
    {

        /* Declare as Singleton, but eager so binding work properly*/
        private static ProjectModel instance;
        private static readonly object _lock = new object();
        public static ProjectModel Instance
        {
            get
            {
                lock (_lock)
                {
                    return instance ??= new ProjectModel();
                }
            }
        }

        private string name;
        public string Name
        {
            get { return name; }
            set { name = value; OnPropertyChanged(nameof(Name)); }
        }

        private string path;
        public string Path
        {
            get { return path; }
            set { path = value; OnPropertyChanged(nameof(Path)); }
        }

        private string? projectFileName;
        [JsonIgnore]
        public string? ProjectFileName
        {
            get { return projectFileName; }
            set { projectFileName = value; OnPropertyChanged(nameof(ProjectFileName)); }
        }

        private string pickListFileName;
        public string PickListFileName
        {
            get { return pickListFileName; }
            set { pickListFileName = value; OnPropertyChanged(nameof(PickListFileName)); }
        }

        private ObservableCollection<CassetteModel> cassettes;
        public ObservableCollection<CassetteModel> Cassettes
        {
            get { return cassettes; }
            set { cassettes = value; OnPropertyChanged(nameof(Cassettes)); }
        }

        private ObservableCollection<FeederModel> unassigned;
        public ObservableCollection<FeederModel> Unassigned
        {
            get { return unassigned; }
            set { unassigned = value; OnPropertyChanged(nameof(Unassigned)); }
        }

        private ObservableCollection<PartModel> pickList = new ObservableCollection<PartModel>();
        public ObservableCollection<PartModel> PickList
        {
            get { return pickList; }
            set { pickList = value; OnPropertyChanged(nameof(PickList)); }
        }

        private ObservableCollection<LogEntryModel> logList = new ObservableCollection<LogEntryModel>();
        public ObservableCollection<LogEntryModel> LogList
        {
            get { return logList; }
            set { logList = value; OnPropertyChanged(nameof(LogList)); }
        }

        private BoardModel board = new BoardModel();
        public BoardModel Board
        {
            get { return board; }
            set { board = value; OnPropertyChanged(nameof(Board)); }
        }

        private ObservableCollection<PickToolModel> tools = new ObservableCollection<PickToolModel>();
        public ObservableCollection<PickToolModel> Tools
        {
            get { return tools; }
            set { tools = value; OnPropertyChanged(nameof(Tools)); }
        }

        private ObservableCollection<ProjectStatusItem> projectStatus;
        public ObservableCollection<ProjectStatusItem> ProjectStatus
        {
            get { return projectStatus; }
            set { projectStatus = value; OnPropertyChanged(nameof(ProjectStatus)); }
        }
                   

        private ProjectModel()
        {
            Name = "Untitled";
            PickListFileName = "none";
            unassigned = new ObservableCollection<FeederModel>();
            cassettes = new ObservableCollection<CassetteModel>();
            projectStatus = new ObservableCollection<ProjectStatusItem>();
            
            // Create Project Specific Items
            projectStatus.Add(new ProjectStatusItem
            {
                Text = $"Board: {Board.Name}",
                State = StateFactory.CreateNotReady()
            });
            projectStatus.Add(new ProjectStatusItem
            {
                Text = $"Pick List: {PickListFileName}",
                State = StateFactory.CreateNotReady()
            });
            projectStatus.Add(new ProjectStatusItem
            {
                Text = $"Log List: {Board.Name}",
                State = StateFactory.CreateReady()
            });

            PickList.CollectionChanged += PickList_CollectionChanged;
            UpdateBoardStatus();
            UpdatePickListStatus();
            if (ProjectStatus.Count > 2)
                ProjectStatus.ElementAt(2).StatusTip = "Log list is available.";
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        /*--------------------------------------------------
         * Added features to a project?  Update older projects
         * here!
         * ------------------------------------------------*/
        {
            EnsureLoadedCollections();
            RepairProjectStatus();

            // Reload Images
            if (LogList != null)
            {
                foreach (var entry in LogList)
                {
                    entry.LoadImage();
                }
            }
        }

        public void EnsureLoadedCollections()
        {
            if (PickList == null)
                PickList = new ObservableCollection<PartModel>();
            if (LogList == null)
                LogList = new ObservableCollection<LogEntryModel>();
            if (Tools == null)
                Tools = new ObservableCollection<PickToolModel>();
            if (Cassettes == null)
                Cassettes = new ObservableCollection<CassetteModel>();
            if (Unassigned == null)
                Unassigned = new ObservableCollection<FeederModel>();
            if (Board == null)
                Board = new BoardModel();
            if (ProjectStatus == null)
                ProjectStatus = new ObservableCollection<ProjectStatusItem>();

            PickList.CollectionChanged -= PickList_CollectionChanged;
            PickList.CollectionChanged += PickList_CollectionChanged;
        }

        public void RepairProjectStatus()
        {
            EnsureLoadedCollections();
            if (ProjectStatus.Count == 0)
            {
                ProjectStatus.Add(new ProjectStatusItem
                {
                    Text = $"Board: {Board.Name}",
                    State = StateFactory.CreateNotReady()
                });
            }
            if (ProjectStatus.Count == 1)
            {
                ProjectStatus.Add(new ProjectStatusItem
                {
                    Text = $"Pick List: {PickListFileName}",
                    State = StateFactory.CreateNotReady()
                });
            }
            if (ProjectStatus.Count == 2)
            {
                Debug.WriteLine("Adding Log to Older Project!");
                ProjectStatus.Add(new ProjectStatusItem
                {
                    Text = $"Log List: {Board.Name}",
                    State = StateFactory.CreateReady()
                });
            }

            if (ProjectStatus.Count > 0)
                ProjectStatus.ElementAt(0).Text = $"Board: {Board.Name}";

            if (ProjectStatus.Count > 1 && !string.IsNullOrWhiteSpace(PickListFileName))
                ProjectStatus.ElementAt(1).Text = $"Pick List: {PickListFileName}";

            if (ProjectStatus.Count > 2)
                ProjectStatus.ElementAt(2).Text = $"Log List: {Board.Name}";

            if (ProjectStatus.Count > 2)
                ProjectStatus.ElementAt(2).State = StateFactory.CreateReady();

            UpdateBoardStatus();
            UpdatePickListStatus();
            if (ProjectStatus.Count > 2)
                ProjectStatus.ElementAt(2).StatusTip = "Log list is available.";
        }

        public void UpdateBoardStatus()
        {
            if (ProjectStatus == null || ProjectStatus.Count == 0 || Board == null)
                return;

            bool aligned = Board.IsAligned();
            ProjectStatus.ElementAt(0).State = aligned ? StateFactory.CreateReady() : StateFactory.CreateNotReady();
            ProjectStatus.ElementAt(0).StatusTip = Board.GetAlignmentStatusTip();
        }

        public void UpdatePickListStatus()
        {
            if (ProjectStatus == null || ProjectStatus.Count < 2 || Board == null)
                return;

            if (PickList == null || PickList.Count == 0)
            {
                ProjectStatus.ElementAt(1).State = StateFactory.CreateNotReady();
                ProjectStatus.ElementAt(1).StatusTip = "No pick list loaded.";
                return;
            }

            StateFactory state = Board.GetBoardPlacementStatus(PickList);
            ProjectStatus.ElementAt(1).State = state;
            ProjectStatus.ElementAt(1).StatusTip = Board.GetBoardPlacementStatusTip(PickList);
        }

        public void RebindPickTools()
        {
            if (Cassettes == null || Tools == null)
                return;

            foreach (var tool in Tools)
                tool?.EnsureCalibration();

            foreach (var cassette in Cassettes)
            {
                if (cassette?.Feeders == null)
                    continue;
                foreach (var feeder in cassette.Feeders)
                {
                    feeder.PickTool = Tools.FirstOrDefault(t => t.Description == feeder.PickTool?.Description);
                }
            }
        }

        public string GetStatusBarText()
        {
            string projectText = string.IsNullOrWhiteSpace(ProjectFileName)
                ? "No project file loaded"
                : "Project: " + ProjectFileName;

            if (!string.IsNullOrWhiteSpace(PickListFileName) && PickListFileName != "none")
                projectText += "  |  Pick & Place: " + PickListFileName;

            if (Board != null && !string.IsNullOrWhiteSpace(Board.AlignmentSummary) && Board.AlignmentSummary.Contains("pts"))
                projectText += "  |  " + Board.AlignmentSummary;
            else if (Board != null && Board.AlignmentSummary != null && Board.AlignmentSummary.Contains("1 point"))
                projectText += "  |  " + Board.AlignmentSummary;

            return projectText;
        }


        private void PickList_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // Unsubscribe from old
            if (e.OldItems != null)
            {
                foreach (PartModel oldPart in e.OldItems)
                    oldPart.PropertyChanged -= PickListPart_PropertyChanged;
            }

            // Subscribe to new
            if (e.NewItems != null)
            {
                foreach (PartModel newPart in e.NewItems)
                {
                    newPart.PropertyChanged += PickListPart_PropertyChanged;
                }
            }
            // Raise State changed in case collection update affects it
            OnPropertyChanged(nameof(Board));
        }

        private void PickListPart_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            // When part's queued state changed fire
            if (e.PropertyName == nameof(PartModel.IsQueued))
            {
                UpdatePickListStatus();
            }
        }

        public void RenameBoard()
        {
            RepairProjectStatus();
            string previous = Board.Name;
            Board.Rename();
            if (Board.Name == previous)
                return;

            RepairProjectStatus();
            OnPropertyChanged(nameof(Board));
        }

        public void CloseProject()
        {
            EnsureLoadedCollections();
            this.Name = "Untitled";
            this.Path = null;
            this.ProjectFileName = null;
            this.PickListFileName = "none";
            this.PickList.Clear();
            this.LogList.Clear();
            this.Tools.Clear();
            this.Cassettes.Clear();
            this.Unassigned.Clear();
            this.Board = new BoardModel();
            this.ProjectStatus.Clear();
            RepairProjectStatus();
        }

                
        public void ImportPickNPlace()
        {
            bool isBody = false;
            int[] startIndex = new int[8];

            OpenFileDialog openFileDialog = new OpenFileDialog();

            openFileDialog.InitialDirectory = "c:\\";
            openFileDialog.Filter = "Pick And Place Files (*.pnp, *.txt)|*.pnp;*.txt";
            openFileDialog.FilterIndex = 0;
            openFileDialog.RestoreDirectory = true;

            if (openFileDialog.ShowDialog() == true)
            {
                RepairProjectStatus();
                PickListFileName = openFileDialog.FileName;
                projectStatus[1].Text = $"Pick List: {PickListFileName}";  //TODO Fix this so it automatically notifies
                var lines = File.ReadAllLines(openFileDialog.FileName);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!isBody)
                    {
                        if (lines[i].IndexOf("Designator") == 0)
                        {
                            startIndex[0] = 0;
                            startIndex[1] = lines[i].IndexOf("Comment");
                            startIndex[2] = lines[i].IndexOf("Layer");
                            startIndex[3] = lines[i].IndexOf("Footprint");
                            startIndex[4] = lines[i].IndexOf("Center-X");
                            startIndex[5] = lines[i].IndexOf("Center-Y");
                            startIndex[6] = lines[i].IndexOf("Rotation");
                            startIndex[7] = lines[i].IndexOf("Description");
                            isBody = true;
                        }
                    }
                    else
                    {
                        PartModel part = new PartModel();
                        part.Designator = lines[i].Substring(startIndex[0], lines[i].IndexOf(' ', startIndex[0]) - startIndex[0]);
                        if (lines[i].IndexOf('\"', startIndex[1], 1) >= 0)
                            part.Comment = lines[i].Substring(startIndex[1] + 1, lines[i].IndexOf('\"', startIndex[1] + 1) - startIndex[1] - 1);
                        else
                            part.Comment = lines[i].Substring(startIndex[1], lines[i].IndexOf(' ', startIndex[1]) - startIndex[1]);
                        part.Layer = lines[i].Substring(startIndex[2], lines[i].IndexOf(' ', startIndex[2]) - startIndex[2]);
                        part.Footprint = lines[i].Substring(startIndex[3], lines[i].IndexOf(' ', startIndex[3]) - startIndex[3]);
                        GCodeFormat.TryParseDouble(lines[i].Substring(startIndex[4], lines[i].IndexOf(' ', startIndex[4]) - startIndex[4]), out double placeX);
                        GCodeFormat.TryParseDouble(lines[i].Substring(startIndex[5], lines[i].IndexOf(' ', startIndex[5]) - startIndex[5]), out double placeY);
                        GCodeFormat.TryParseDouble(lines[i].Substring(startIndex[6], lines[i].IndexOf(' ', startIndex[6]) - startIndex[6]), out double placeRot);
                        part.Placement.X = placeX;
                        part.Placement.Y = placeY;
                        part.Placement.Rotation = placeRot;
                        part.Description = lines[i].Substring(startIndex[7] + 1, lines[i].IndexOf('\"', startIndex[7] + 1) - startIndex[7] - 1);

                        Debug.WriteLine("Part: " + part.Description);
                        /* Add Part to Feeder, Creating Cassettes as needed */
                        PickList.Add(part);
                    }
                }
                OnPropertyChanged(nameof(PickListFileName));
                Board.PreselectAlignmentParts(PickList);
                return;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
