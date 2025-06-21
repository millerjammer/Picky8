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
using System.Collections;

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

        public ICommand AddToFeederCommand => new RelayCommand(AddToFeederToCassette);
        public void AddToFeederToCassette(object parameter)
        {
            if (project == null || parameter is not IList selectedItems)
                return;
            
            foreach (var item in selectedItems)
            {
                bool skip = false;
                if (item is PartModel partToAdd)
                {
                    foreach (var feeder in project.Unassigned)
                    {
                        if (partToAdd.Description == feeder.Part.Description && partToAdd.Footprint == feeder.Part.Footprint)
                            skip = true;  // Skip - already have an unassigned feeder
                    }
                    foreach (var cassette in project.Cassettes)
                    {
                        foreach (var feeder in cassette.Feeders)
                        {
                            if (partToAdd.Description == feeder.Part.Description && partToAdd.Footprint == feeder.Part.Footprint)
                                skip = true;  // Skip - already have a assigned feeder

                        }
                    }
                    if (!skip)
                    {
                        FeederModel newFeeder = new FeederModel(partToAdd);
                        project.Unassigned.Add(newFeeder);
                    }
                }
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

        public ICommand AlignPlacementCommand => new RelayCommand(AlignPlacement);
        public void AlignPlacement(object part)
        {
            if (project != null && part is PartModel partToPlace)
            {
                double x = project.Board.Origin.X + (partToPlace.Placement.X * Constants.MIL_TO_MM);
                double y = project.Board.Origin.Y + (partToPlace.Placement.Y * Constants.MIL_TO_MM);
                machine.Messages.Add(GCommand.G_SetPosition(x, y, 0, 0, 0));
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
