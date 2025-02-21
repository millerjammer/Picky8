using Newtonsoft.Json;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using System.Diagnostics;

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

        private Position3D origin = new Position3D(CASSETTE_ORIGIN_X, CASSETTE_ORIGIN_Y, 0);
        public Position3D Origin
        {
            get { return origin; }
            set { origin = value; OnPropertyChanged(nameof(Origin)); }
        }

        private FeederModel selectedFeeder;
        public FeederModel SelectedFeeder
        {
            get { return selectedFeeder; }
            set { selectedFeeder = value; Debug.WriteLine("Selected FeederModel Set"); OnPropertyChanged(nameof(SelectedFeeder)); }
        }

        private ObservableCollection<FeederModel> feeders;
        public ObservableCollection<FeederModel> Feeders
        {
            get { return feeders; }
            set { feeders = value; OnPropertyChanged(nameof(Feeders)); }
        }
               

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            Debug.WriteLine("Cassette prop changed - " + propertyName);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
       
        }
              

        public CassetteModel()
        {
            feeders = new ObservableCollection<FeederModel>();
        }
            

        public ICommand AddFeederCommand { get { return new RelayCommand(ManualAddFeeder); } }
        public void ManualAddFeeder()
        {
            /*InputDialog inputDialog = new InputDialog("Scan/Enter FEEDER QR Code:");
            if (inputDialog.ShowDialog() == true)
            {
                string userInput = inputDialog.InputText;
                FeederModel feeder = new FeederModel();
                feeder.QRCode = userInput;
                feeders.Add(feeder);
            }*/
        }
               

        public ICommand SaveAsCassetteCommand { get { return new RelayCommand(SaveAsCassette); } }
        private void SaveAsCassette()
        {
            /*SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.DefaultExt = ".cst";
            saveFileDialog.RestoreDirectory = true;
            if (saveFileDialog.ShowDialog() == true)
            {
                FullFileName = saveFileDialog.FileName;
                name = saveFileDialog.SafeFileName;
                SaveCassette();
            }*/
        }

        public ICommand SaveCassetteCommand { get { return new RelayCommand(SaveCassette); } }
        private void SaveCassette()
        {
            /* Ignore a Parts reference to it's Cassette */
            File.WriteAllText(FullFileName, JsonConvert.SerializeObject(this, Formatting.Indented,
               new JsonSerializerSettings()
                    {
                        ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore
                    }
            ));
        }

        public ICommand CloseCassetteCommand { get { return new RelayCommand(CloseCassette); } }
        private void CloseCassette()
        {
            MachineModel machine = MachineModel.Instance;
            machine.Cassettes.Remove(this);
        }
    }
}
