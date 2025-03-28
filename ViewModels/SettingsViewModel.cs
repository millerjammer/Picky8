using Microsoft.Win32;
using Newtonsoft.Json;
using Picky8.Dialogs;
using Picky8.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Picky8.ViewModels
{
    public class SettingsViewModel(SettingsModel settings) : INotifyPropertyChanged
    {
        public MachineModel Machine = MachineModel.Instance;
        public SettingsModel Settings { get; } = settings;

        private double lastWidth = 0;
        private double lastHeight = 0;

        private AreaDefinition selectedArea = settings.Areas[0];
        public AreaDefinition SelectedArea
        {
            get { return selectedArea; }
            set { selectedArea = value;
                
                Debug.WriteLine("selected area changed");
                OnPropertyChanged(nameof(SelectedArea));
                OnPropertyChanged(nameof(SelectedOriginX));
                OnPropertyChanged(nameof(SelectedOriginY));
                OnPropertyChanged(nameof(SelectedExtentX));
                OnPropertyChanged(nameof(SelectedExtentY));
            }
        }


        public double SelectedOriginX 
        {
            get
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                    return SelectedArea.Poly.Points[0].X;
                return 0; // Default value
            }
            set
            {

                if (SelectedArea?.Poly?.Points?.Count == 4)
                {
                    // Get the Area in Areas
                    var points = SelectedArea.Poly.Points;

                    points[0] = new Point(value, points[0].Y);
                    points[3] = new Point(value, points[3].Y);
                    SelectedArea.Poly.Points = new PointCollection(points);
                    ScalePolygons(lastWidth, lastHeight);
                    
                    OnPropertyChanged(nameof(SelectedOriginX));
                }
            }
        }

        public double SelectedOriginY
        {
            get
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                    return SelectedArea.Poly.Points[0].Y;
                return 0; 
            }
            set
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                {
                    // Create new Points to trigger UI updates properly
                    var points = SelectedArea.Poly.Points;
                                        
                    points[0] = new Point(points[0].X, value);
                    points[1] = new Point(points[1].X, value);
                    SelectedArea.Poly.Points = new PointCollection(points);
                    ScalePolygons(lastWidth, lastHeight);
                    OnPropertyChanged(nameof(SelectedOriginX));
                }
            }
        }

        public double SelectedExtentX
        {
            get
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                    return SelectedArea.Poly.Points[2].X;
                return 0; 
            }
            set
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                {
                    // Create new Points to trigger UI updates properly
                    var points = SelectedArea.Poly.Points;

                    points[2] = new Point(value, points[2].Y);
                    points[1] = new Point(value, points[1].Y);
                    SelectedArea.Poly.Points = new PointCollection(points);
                    ScalePolygons(lastWidth, lastHeight);
                    OnPropertyChanged(nameof(SelectedOriginX));
                }
            }
        }

        public double SelectedExtentY
        {
            get
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                    return SelectedArea.Poly.Points[2].Y;
                return 0; 
            }
            set
            {
                if (SelectedArea?.Poly?.Points?.Count == 4)
                {
                    // Create new Points to trigger UI updates properly
                    var points = SelectedArea.Poly.Points;

                    points[2] = new Point(points[2].X, value);
                    points[3] = new Point(points[3].X, value);
                    SelectedArea.Poly.Points = new PointCollection(points);
                    ScalePolygons(lastWidth, lastHeight);
                    OnPropertyChanged(nameof(SelectedOriginX));
                }
            }
        }

        public void ScalePolygons(double newWidth, double newHeight)
        {
            if (newHeight == 0 || newWidth == 0) return;
            if (Settings.Areas.Count == 0) return;

            lastWidth = newWidth; lastHeight = newHeight;

            // Use the first area's bounding box as the reference
            var referencePolygon = Settings.Areas[0].Poly;
            double refMinX = double.MaxValue, refMinY = double.MaxValue;
            double refMaxX = double.MinValue, refMaxY = double.MinValue;

            foreach (var point in referencePolygon.Points)
            {
                if (point.X < refMinX) refMinX = point.X;
                if (point.Y < refMinY) refMinY = point.Y;
                if (point.X > refMaxX) refMaxX = point.X;
                if (point.Y > refMaxY) refMaxY = point.Y;
            }

            double referenceWidth = refMaxX - refMinX;
            double referenceHeight = refMaxY - refMinY;

            if (referenceWidth == 0 || referenceHeight == 0) return; // Prevent division by zero

            // Calculate scaling factors based on the first polygon
            double scaleX = newWidth / referenceWidth;
            double scaleY = newHeight / referenceHeight;

            foreach (var area in Settings.Areas)
            {
                var polygon = area.Poly;
                var scaledPoints = new PointCollection();

                foreach (var point in polygon.Points)
                {
                    double scaledX = (point.X - refMinX) * scaleX;
                    double scaledY = (point.Y - refMinY) * scaleY;
                    scaledPoints.Add(new Point(scaledX, scaledY));
                }

                area.ScaledPoly.Points = new PointCollection(scaledPoints);
            }
        }

        public ICommand SaveSettingsCommand { get { return new RelayCommand(SaveSettings); } }
        private void SaveSettings()
        {
            MachineModel machine = MachineModel.Instance;

                var dialog = new ConfirmationDialog();
                try
                {
                    String path = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    string filename = path + "\\" + Constants.SETTINGS_FILE_NAME;
                    File.WriteAllText(filename, JsonConvert.SerializeObject(Settings, new JsonSerializerSettings
                    { Formatting = Formatting.Indented, ReferenceLoopHandling = ReferenceLoopHandling.Ignore }));

                    dialog.DataContext = new DialogViewModel
                    {
                        Title = "Success",
                        BodyMessage = string.Format("Settings Saved {0}", filename),
                        Button1Text = "OK",
                        Button1Command = new RelayCommand(() => dialog.Close())
                    };
                }
                catch (Exception ex)
                {
                    dialog.DataContext = new DialogViewModel
                    {
                        Title = "Error",
                        BodyMessage = ex.ToString(),
                        Button1Text = "OK",
                        Button1Command = new RelayCommand(() => dialog.Close())
                    };
                }
                dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dialog.Show();
            }
        

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
