using Picky8.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows;
using System.Diagnostics;

using System.Collections.Specialized;
using System.Xml.Linq;


namespace Picky8
{
    public class SettingsModel : INotifyPropertyChanged
    {
        /* Machine Areas */
        public ObservableCollection<AreaDefinition> Areas { get; set; }

        private int rateXY;
        public int RateXY
        {
            get { return rateXY; }
            set { rateXY = value; OnPropertyChanged(nameof(RateXY)); }
        }

        private int probeRate;
        public int ProbeRate
        {
            get { return probeRate; }
            set { probeRate = value; OnPropertyChanged(nameof(ProbeRate)); }
        }

        private int feederRate;
        public int FeederRate
        {
            get { return feederRate; }
            set { feederRate = value; OnPropertyChanged(nameof(FeederRate)); }
        }

        private int rotationRate;
        public int RotationRate
        {
            get { return rotationRate; }
            set { rotationRate = value; OnPropertyChanged(nameof(RotationRate)); }
        }

        private string response;
        public string Response
        {
            get { return response; }
            set { response = value; OnPropertyChanged(nameof(Response)); }
        }

        private string gCodeCommand;
        public string GCodeCommand
        {
            get { return gCodeCommand; }
            set { gCodeCommand = value; OnPropertyChanged(nameof(GCodeCommand)); }
        }

        public SettingsModel()
        {
            Debug.WriteLine("Settings Constructor: " );
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            if (Areas == null)
                SetDefaultAreas();
        }

        public void SetDefaultAreas()
        {
            Debug.WriteLine("Creating Default Areas...");
            Areas = new ObservableCollection<AreaDefinition>();
            Areas.Add(new AreaDefinition("Machine", new Polygon
            {
                Points = new PointCollection
                {

                    new Point(0, 0),
                    new Point(Constants.TRAVEL_LIMIT_X_MM, 0),
                    new Point(Constants.TRAVEL_LIMIT_X_MM, Constants.TRAVEL_LIMIT_Y_MM),
                    new Point(0, Constants.TRAVEL_LIMIT_Y_MM),
                },
                Stroke = Brushes.White,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.White, 0.1)
            }));

            Areas.Add(new AreaDefinition("Tools", new Polygon
            {
                Points = new PointCollection
                {
                    new Point(1, 25),
                    new Point(25, 25),
                    new Point(25, 150),
                    new Point(1, 150),
                },
                Stroke = Brushes.Green,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.Green, 0.1)
            }));

            Areas.Add(new AreaDefinition("Part IDs", new Polygon
            {
                Points = new PointCollection
                {
                    new Point(1, 200),
                    new Point(250, 200),
                    new Point(250, 210),
                    new Point(1, 210),
                },
                Stroke = Brushes.Orange,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.Orange, 0.1)
            }));

            Areas.Add(new AreaDefinition("Feeders", new Polygon
            {
                Points = new PointCollection
                {
                    new Point(1, 220),
                    new Point(250, 220),
                    new Point(250, 230),
                    new Point(1, 230),
                },
                Stroke = Brushes.Purple,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.Purple, 0.1)
            }));

            Areas.Add(new AreaDefinition("Upper Cal", new Polygon
            {
                Points = new PointCollection
                {
                    new Point(1, 160),
                    new Point(25, 160),
                    new Point(25, 170),
                    new Point(1, 170),
                },
                Stroke = Brushes.Red,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.Red, 0.1)
            }));

            Areas.Add(new AreaDefinition("Lower Cal", new Polygon
            {
                Points = new PointCollection
                {
                    new Point(1, 180),
                    new Point(25, 180),
                    new Point(25, 190),
                    new Point(1, 190),
                },
                Stroke = Brushes.Yellow,
                StrokeThickness = 1,
                Fill = GetBrush(Brushes.Yellow, 0.1)
            }));

           
        }

        private SolidColorBrush GetBrush(Brush baseBrush, double opacity)
        {
            // Extract the color from the given brush
            Color color = ((SolidColorBrush)baseBrush).Color;

            // Apply the opacity (0-1 scale, so multiply by 255 for ARGB)
            color = Color.FromArgb((byte)(opacity * 255), color.R, color.G, color.B);

            return new SolidColorBrush(color);
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e));
        }
    }
}