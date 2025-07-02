using Picky8.Dialogs;
using Picky8.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Navigation;
using System.Xml.Linq;

namespace Picky8.ViewModels
{
    public class PartsTabViewModel : INotifyPropertyChanged

    {
        public MachineModel Machine { get; set; }
        public ProjectModel Project { get; set; }

        public PartsTabViewModel()
        {
            Machine = MachineModel.Instance;
            Project = ProjectModel.Instance;
            Machine.PropertyChanged += Machine_PropertyChanged;
        }

        public bool IsCassetteSelected
        {
            get { return Machine?.SelectedCassette != null; }
        }

        public double IsCassetteSelectedOpacity
        {
            get { return Machine?.SelectedCassette == null ? 0.5 : 1.0; }
        }

        private void Machine_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Machine.SelectedCassette))
            {
                OnPropertyChanged(nameof(IsCassetteSelected));
                OnPropertyChanged(nameof(IsCassetteSelectedOpacity));
            }
        }

        /* Gotta have this to we hear changes on Selected Cassette */
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public ICommand AutoPopulateCommand => new RelayCommand(AutoPopulate);
        private void AutoPopulate()
        {
            var dialog = new DecisionDialog();
            dialog.DataContext = new DialogViewModel
            {
                Title = "Auto Populate Cassette",
                BodyMessage = "Existing Feeders will be Unloaded/Unassigned\rPrior to Scanning. Validated Feeders will\rAutomatically be Reassigned.\r\rReady to Proceed?",
                Button1Text = "Yes",
                Button2Text = "No",
                Button3Text = "Cancel",
                Button1Command = new RelayCommand(() => dialog.DialogResult = true),
                Button2Command = new RelayCommand(() => dialog.DialogResult = false),
                Button3Command = new RelayCommand(() => dialog.DialogResult = false),

            };
            dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;

            if (dialog.ShowDialog() == true)
            {
                // Unassign feeders
                foreach (FeederModel feeder in Machine.SelectedCassette.Feeders.ToList())
                {
                    Project.Unassigned.Add(feeder);
                    Machine.SelectedCassette.Feeders.Remove(feeder);
                }
                GoToCassette();
                Machine.Messages.Add(GCommand.AssignFeeders(Machine.SelectedCassette));

            }
        }

        public ICommand VerifyCassetteCommand => new RelayCommand(VerifyCassette);
        private void VerifyCassette()
        {
           
        }

        public ICommand GoToCassetteCommand => new RelayCommand(GoToCassette);
        private void GoToCassette()
        {
            AreaDefinition qrArea = Machine.Settings.GetArea(Constants.AREA_FEEDER_QR_NAME);
            Machine.downCamera.Settings = qrArea.ImageSettings.Clone();
            Machine.Messages.Add(GCommand.G_SetPosition(Constants.TRAVEL_LIMIT_X_MM, qrArea.Center.Y, 0, 0, 0));
        }

        public ICommand AddCassetteCommand { get { return new RelayCommand(AddCassette); } }
        private void AddCassette()
        {
            ProjectModel project = ProjectModel.Instance;
            project.Cassettes.Add(new CassetteModel { Name = "Untitled Cassette" });
        }

        public ICommand ImportPickAndPlaceCommand { get { return new RelayCommand(ProjectImport); } }
        private void ProjectImport()
        {
            ProjectModel project = ProjectModel.Instance;
            project.ImportPickNPlace();
        }

        public ICommand PickAndPlaceCommand { get { return new RelayCommand(PickPlace); } }
        private void PickPlace()
        {
            Debug.WriteLine("pick and place");
            foreach (PartModel part in Project.PickList)
            {
                if (part.IsQueued)
                {
                    Machine.Messages.Add(GCommand.G_SetPosition(part.AssignedFeeder.Origin.X, part.AssignedFeeder.Origin.Y, 0, 0, 0));
                    part.AssignedFeeder.PickPart();
                    part.PlacePart();
                }
            }
        }
    }   
}

    
