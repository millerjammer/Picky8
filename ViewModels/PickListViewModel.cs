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

namespace Picky8.ViewModels
{
    public class PickListViewModel
    {
        public ProjectModel Project { get; set; }

        public PickListViewModel() {

            Project = ProjectModel.Instance;
     
        }

        public ICommand AddAllToFeederCommand => new RelayCommand(AddAllToFeederToCassette);
        public void AddAllToFeederToCassette(object parameter)
        {
            var project = ProjectModel.Instance;

            if (project != null && parameter is PartModel partToAdd)
            {
                //Create a Feeder for this Part
                FeederModel newFeeder = new FeederModel(partToAdd);

                //Add Feeder to Cassette
                project.Unassigned.Add(newFeeder);

                //Search through all Parts on PickList,matching description/footpring mark w/Feeder
                foreach (var part in project.PickList)
                {
                    if (part.Description == partToAdd.Description)
                    {
                        if (part.Footprint == partToAdd.Footprint)
                        {
                            part.AssignedFeeder = newFeeder;
                        }
                    }
                }
            }
            return;

            /*



                var project = ProjectModel.Instance;
                CassetteModel selectedCassette;

                // Create Dialog to Select a Cassette 
                var dialog = new SelectDialog();
                dialog.DataContext = new DialogViewModel
                {
                    Title = "Select Cassette",
                    BodyMessage = "Create feeder and add to cassette:",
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
                        selectedCassette = vm.SelectedCassette;

                        //Create a Feeder for this Part
                        FeederModel newFeeder = new FeederModel(partToAdd);

                        //Add Feeder to Cassette
                        selectedCassette.Feeders.Add(newFeeder);

                        //Search through all Parts on PickList,matching description/footpring mark w/Feeder
                        foreach (var part in project.PickList)
                        {
                            if (part.Description == partToAdd.Description)
                            {
                                if (part.Footprint == partToAdd.Footprint)
                                {
                                    part.AssignedFeeder = newFeeder;
                                }
                            }
                        }
                    }
                }
            }*/
        }
    }
}
