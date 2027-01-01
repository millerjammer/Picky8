using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using Picky8.Utilities;
using System.IO;
using System.Text.Json.Serialization;
using System.Diagnostics;


namespace Picky8.Models
{
    public class LogEntryModel : INotifyPropertyChanged
    {

        private string description;
        public string Description
        {
            get { return description; }
            set { description = value; OnPropertyChanged(nameof(Description)); }
        }

        private Position3D designator;
        public Position3D Designator
        {
            get { return designator; }
            set { designator = value; OnPropertyChanged(nameof(Designator)); }
        }

        private Position3D placement;
        public Position3D Placement
        {
            get { return placement; }
            set { placement = value; OnPropertyChanged(nameof(Placement)); }
        }

        private string _imageFileName;
        public string ImageFileName
        {
            get { return _imageFileName; }
            set {
                if (_imageFileName != value)
                {
                    _imageFileName = value;
                    OnPropertyChanged(nameof(ImageFileName));
                    OnPropertyChanged(nameof(Image));
                }
            }
        }
        [JsonIgnore]
        private ImageSource image;
        [JsonIgnore]
        public ImageSource Image
        {
            get { LoadImage(); return image; }
            set { image = value; }
        }

        public LogEntryModel()
        {
        }

        public void LoadImage()
        {
            if (image != null)
                return;
            if (string.IsNullOrEmpty(_imageFileName) || !File.Exists(_imageFileName))
                return;

            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad; // So file doesn't stay locked
                bitmap.UriSource = new Uri(_imageFileName, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze(); // To make it cross-thread safe
                Image = bitmap;
            }
            catch
            {
                return;
            }
        }

        public StateFactory GetLogStatus(ObservableCollection<PartModel> pickList)
        {
            return StateFactory.CreateReady();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
