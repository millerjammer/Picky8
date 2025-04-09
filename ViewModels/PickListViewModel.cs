using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Picky8.Models;
using System.Windows.Input;
using Picky8.Dialogs;
using System.Windows;
using System.Xml.Linq;
using System.Reflection.PortableExecutable;

namespace Picky8.ViewModels
{
    public class PickListViewModel
    {
        public ProjectModel project { get; set; }
        public MachineModel machine { get; set; }

        public PickListViewModel() {

            project = ProjectModel.Instance;
            machine = MachineModel.Instance;
     
        }

        public ICommand AddAllToFeederCommand => new RelayCommand(AddAllToFeederToCassette);
        public void AddAllToFeederToCassette(object parameter)
        {
            if (project != null && parameter is PartModel partToAdd)
            {
                //Create a Feeder for this Part
                FeederModel newFeeder = new FeederModel(partToAdd);

                //Add Feeder to Cassette
                project.Unassigned.Add(newFeeder);
            }
            return;
        }
        
        public ICommand PickPlaceComponentCommand => new RelayCommand(PickPlaceComponent);
        public void PickPlaceComponent(object parameter)
        {
            if (project != null && parameter is PartModel partToPlace)
            {
                if (partToPlace.AssignedFeeder != null)
                {
                    partToPlace.AssignedFeeder.PickPart();
                    partToPlace.PlacePart();
                }
            }
        }

        public ICommand GoToPlacementCommand => new RelayCommand(GoToPlacement);
        public void GoToPlacement(object part)
        {
            if (project != null && part is PartModel partToPlace)
            {
                partToPlace.PlacePart();
            }
        }
    }
}
