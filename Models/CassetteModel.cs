using Newtonsoft.Json;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using System.Diagnostics;
using Picky8.ViewModels;
using Picky8.Dialogs;
using System.Windows;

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

        public State State
        {
            get { return getCurrentCassetteState(); }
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
                OnPropertyChanged(nameof(State));
            }
        }

        public State getCurrentCassetteState()
        {
            foreach (var feeder in Feeders)
            {
                if(feeder.State != State.Ready)
                    return State.NotReady;
            }
            return State.Ready;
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
