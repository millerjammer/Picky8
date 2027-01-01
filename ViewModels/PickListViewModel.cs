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
using Picky8.Utilities;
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
        public List<PartModel> SelectedParts { get; } = new List<PartModel>();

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
            List<PartModel> parts = GetParts(part);
            if (parts.Count == 0)
                parts = SelectedParts.ToList();
            if (parts.Count == 0)
                return;

            if (parts.Count == 1)
            {
                if (!machine.IsHomed)
                {
                    Debug.WriteLine("Align placement blocked: machine is not homed.");
                    return;
                }
                Position3D camera = parts[0].GetPlaceCameraPosition();
                machine.SelectedPickListPart = parts[0];
                machine.Messages.Add(GCommand.G_SetPosition(camera.X, camera.Y, 0, 0, 0));
                return;
            }

            PlacementTour.Start(parts, "Align placement");
        }

        public ICommand CaptureAlignmentPointCommand => new RelayCommand(CaptureAlignmentPoint);
        public void CaptureAlignmentPoint(object part)
        {
            PartModel? selected = GetParts(part).FirstOrDefault() ?? SelectedParts.FirstOrDefault() ?? machine.SelectedPickListPart;
            if (selected == null)
                return;

            project.Board.CaptureAlignmentPoint(selected, machine.Current.X, machine.Current.Y);
        }

        public ICommand StopPlacementTourCommand => new RelayCommand(StopPlacementTour);
        public void StopPlacementTour(object parameter)
        {
            PlacementTour.Stop();
        }

        private static List<PartModel> GetParts(object parameter)
        {
            var parts = new List<PartModel>();
            if (parameter is PartModel part)
                parts.Add(part);
            else if (parameter is System.Collections.IList items)
            {
                foreach (object item in items)
                {
                    if (item is PartModel selected)
                        parts.Add(selected);
                }
            }
            return parts;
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
