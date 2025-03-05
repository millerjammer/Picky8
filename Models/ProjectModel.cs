using Microsoft.Win32;
using Picky8.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;


namespace Picky8.Models
{
    
    public class ProjectModel : INotifyPropertyChanged
    {

        /* Declare as Singleton, but eager so binding work properly*/
        private static readonly ProjectModel instance = new ProjectModel();

        private string name;
        public string Name
        {
            get { return name; }
            set { name = value; OnPropertyChanged(nameof(Name)); }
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

        private CassetteModel selectedCassette;
        public CassetteModel SelectedCassette
        {
            get { return selectedCassette; }
            set { selectedCassette = value; OnPropertyChanged(nameof(SelectedCassette)); }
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

        private PickToolModel selectedTool;
        public PickToolModel SelectedTool
        {
            get { return selectedTool; }
            set { selectedTool = value; OnPropertyChanged(nameof(SelectedTool)); }
        }


        private ProjectModel()
        {
            Name = "Untitled";
            PickListFileName = "none";
            cassettes = new ObservableCollection<CassetteModel>();
        }

        public static ProjectModel Instance
        {
            get { return instance; }
        }

        public bool SetProject(ProjectModel loadedProject)
        {
            try
            {
                // Copy properties instead of replacing the instance
                this.Name = loadedProject.Name;
                this.PickListFileName = loadedProject.PickListFileName;
                this.PickList = loadedProject.PickList;
                this.Tools.Clear();
                foreach (var tool in loadedProject.Tools)
                    this.Tools.Add(tool);
                this.Cassettes.Clear();
                foreach (var cassette in loadedProject.Cassettes)
                    this.Cassettes.Add(cassette);
                
                // Notify UI if ProjectModel implements INotifyPropertyChanged
                this.OnPropertyChanged(nameof(this.Name));
                this.OnPropertyChanged(nameof(this.PickListFileName));
                this.OnPropertyChanged(nameof(this.Tools));
                this.OnPropertyChanged(nameof(this.Cassettes));
                this.OnPropertyChanged(nameof(this.PickList));
                this.OnPropertyChanged(nameof(this.Board));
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
