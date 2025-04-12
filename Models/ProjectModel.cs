using Microsoft.Win32;
using Picky8.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization;
using static Picky8.Models.PickToolModel;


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

        private string pickListFileName;
        public string PickListFileName
        {
            get { return pickListFileName; }
            set { pickListFileName = value; OnPropertyChanged(nameof(PickListFileName)); OnPropertyChanged(nameof(Items)); }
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

        public IEnumerable<string> Items
        {
            get
            {
                return new[]
                {
                    string.Format("Board: {0}", Board.Name),
                    string.Format("Pick List: {0}", PickListFileName)
                };
            }
        }

        private ProjectModel()
        {
            Name = "Untitled";
            PickListFileName = "none";
            unassigned = new ObservableCollection<FeederModel>();
            cassettes = new ObservableCollection<CassetteModel>();
        }

        public void CloseProject()
        {
            this.Name = null;
            this.Path = null;
            this.PickListFileName = null;
            this.PickList.Clear();
            this.Tools.Clear();
            this.Cassettes.Clear();
        }

        public bool SetProject(ProjectModel loadedProject)
        {
            try
            {
                // Copy properties instead of replacing the instance
                this.Name = loadedProject.Name;
                this.Path = loadedProject.Path;
                this.PickListFileName = loadedProject.PickListFileName;
                this.PickList = loadedProject.PickList;
                this.Board = loadedProject.Board;
                this.Tools.Clear();
                foreach (var tool in loadedProject.Tools)
                {
                    tool.State = TipStates.UNKNOWN;
                    this.Tools.Add(tool);
                }
                this.Cassettes.Clear();
                foreach (var cassette in loadedProject.Cassettes)
                {
                    this.Cassettes.Add(cassette);
                    foreach (var feeder in cassette.Feeders) {
                        // Manually set a combo box because the object reference is different on load
                        feeder.PickTool = this.Tools.FirstOrDefault(t => t.Description == feeder.PickTool?.Description);
                        // Set State as unknown
                    }
                }
                            
                
                // Notify UI if ProjectModel implements INotifyPropertyChanged
                this.OnPropertyChanged(nameof(this.Name));
                this.OnPropertyChanged(nameof(this.PickListFileName));
                this.OnPropertyChanged(nameof(this.Tools));
                this.OnPropertyChanged(nameof(this.Cassettes));
                this.OnPropertyChanged(nameof(this.PickList));
                this.OnPropertyChanged(nameof(this.Board));
                OnPropertyChanged(nameof(Items));

                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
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
                PickListFileName = openFileDialog.FileName;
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
                        part.Placement.X = double.Parse(lines[i].Substring(startIndex[4], lines[i].IndexOf(' ', startIndex[4]) - startIndex[4]));
                        part.Placement.Y = double.Parse(lines[i].Substring(startIndex[5], lines[i].IndexOf(' ', startIndex[5]) - startIndex[5]));
                        part.Placement.Rotation = double.Parse(lines[i].Substring(startIndex[6], lines[i].IndexOf(' ', startIndex[6]) - startIndex[6]));
                        part.Description = lines[i].Substring(startIndex[7] + 1, lines[i].IndexOf('\"', startIndex[7] + 1) - startIndex[7] - 1);

                        Debug.WriteLine("Part: " + part.Description);
                        /* Add Part to Feeder, Creating Cassettes as needed */
                        PickList.Add(part);
                    }
                }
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
