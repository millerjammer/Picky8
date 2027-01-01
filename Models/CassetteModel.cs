using Newtonsoft.Json;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Picky8.ViewModels;
using Picky8.Dialogs;
using System.Windows;
using Picky8.Utilities;

namespace Picky8.Models
{
    public class CassetteModel : INotifyPropertyChanged
    {
        public static double CASSETTE_ORIGIN_X = 280.0;
        public static double CASSETTE_ORIGIN_Y = 280.0;

        public string FullFileName;

        private string name = "cassette";
        public string Name
        {
            get { return name; }
            set { name = value; OnPropertyChanged(nameof(Name)); }
        }

        private string qrCode;
        public string QRCode
        {
            get { return qrCode; }
            set { qrCode = value; OnPropertyChanged(nameof(QRCode)); }
        }
             

        private FeederModel selectedFeeder;
        public FeederModel SelectedFeeder
        {
            get { return selectedFeeder; }
            set { selectedFeeder = value; OnPropertyChanged(nameof(SelectedFeeder)); }
        }

        private ObservableCollection<FeederModel> feeders;
        public ObservableCollection<FeederModel> Feeders
        {
            get { return feeders; }
            set { feeders = value; OnPropertyChanged(nameof(Feeders)); }
        }

        public StateFactory state;
        public StateFactory State
        {
            get { return state; }
            set { state = value; OnPropertyChanged(nameof(State)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
            
        public CassetteModel()
        {
            feeders = new ObservableCollection<FeederModel>();
            feeders.CollectionChanged += Feeders_CollectionChanged;
        }

        private void Feeders_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // Unsubscribe from old
            if (e.OldItems != null)
            {
                foreach (FeederModel oldFeeder in e.OldItems)
                    oldFeeder.PropertyChanged -= Feeder_PropertyChanged;
            }

            // Subscribe to new
            if (e.NewItems != null)
            {
                foreach (FeederModel newFeeder in e.NewItems)
                    newFeeder.PropertyChanged += Feeder_PropertyChanged;
            }

            // Raise State changed in case collection update affects it
            OnPropertyChanged(nameof(State));
        }

        private void Feeder_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(FeederModel.State))
            {
                // Trigger GUI to update
                State = getCurrentCassetteState();
            }
        }

        private StateFactory getCurrentCassetteState()
        {
            if (Feeders.Count == 0)
                return StateFactory.CreateNotReady();
            foreach (var feeder in Feeders)
            {
                if (!feeder.State.IsEqual(feeder.State, StateFactory.CreateReady()))
                    return StateFactory.CreateNotReady();
            }
            return StateFactory.CreateReady();
        }

        public string StatusTip
        {
            get { return string.IsNullOrWhiteSpace(GetStatusTip()) ? "Status unavailable" : GetStatusTip(); }
        }

        private string GetStatusTip()
        {
            if (Feeders.Count == 0)
                return "Cassette not ready: no feeders loaded.";

            var missing = new List<string>();
            foreach (var feeder in Feeders)
            {
                if (!feeder.State.IsEqual(feeder.State, StateFactory.CreateReady()))
                    missing.Add((feeder.Part?.Description ?? feeder.Name ?? "Feeder") + ": " + feeder.GetStatusTip());
            }
            if (missing.Count == 0)
                return "Cassette ready: every feeder is ready.";
            return "Cassette not ready. " + string.Join(" ", missing);
        }

        public void Rename()
        {
            var dialog = new EditDialog();
            dialog.DataContext = new DialogViewModel
            {
                Title = "Rename Cassette",
                BodyMessage = "Enter a new name for the cassette:",
                InputText = Name,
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
                    Name = vm.InputText;
                }
            }
        }
    }
}
