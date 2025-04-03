using System.Windows;
using System.Windows.Shapes;
using System.Windows.Media;
using System.ComponentModel;
using Newtonsoft.Json;
using System.Runtime.Serialization;
using System.Diagnostics;


namespace Picky8.Models
{
    public class AreaDefinition : INotifyPropertyChanged
    {
        public string Name { get; set; } 
                
        public List<Point> Points { get; set; }
        public string Fill { get; set; }
        public string Stroke { get; set; }
        public double StrokeThickness { get; set; }
        public double Opacity { get; set; }
        public string Transform { get; set; } // Store as string for simplicity

        private Position3D center;
        public Position3D Center
        {
            get { return center; }
            set { center = value; OnPropertyChanged(nameof(Center)); }
        }

        private CameraSettings imageSettings;                                 
        public CameraSettings ImageSettings
        {
            get { return imageSettings; }
            set { imageSettings = value; OnPropertyChanged(nameof(ImageSettings)); }
        }

        // Generated from JSON compatible data
        [JsonIgnore]
        private Polygon poly;
        [JsonIgnore]
        public Polygon Poly
        {
            get { return poly; }
            set { poly = value; calcBounds(); OnPropertyChanged(nameof(Poly)); OnPropertyChanged(nameof(ScaledPoly)); }
        }

        // Generated for plotting in a Grid/Canvas
        [JsonIgnore]
        private Polygon scaledPoly;
        [JsonIgnore]
        public Polygon ScaledPoly
        {
            get { return scaledPoly; }
            set { scaledPoly = value; OnPropertyChanged(nameof(ScaledPoly)); }
        }

        // Generated for thread safety, returns bounding rectangle
        [JsonIgnore]
        private Rect bounds;
        [JsonIgnore]
        public Rect Bounds
        {
            get { return bounds; }
            set { bounds = value; OnPropertyChanged(nameof(ScaledPoly)); }
        }


        [OnSerializing]
        private void OnSerialize(StreamingContext context)
        {
            Points = Poly.Points.Select(p => new Point(p.X, p.Y)).ToList();
            Fill = Poly.Fill is SolidColorBrush fillBrush ? fillBrush.Color.ToString() : null;
            Stroke = Poly.Stroke is SolidColorBrush strokeBrush ? strokeBrush.Color.ToString() : null;
            StrokeThickness = Poly.StrokeThickness;
            Opacity = Poly.Opacity;
            Transform = Poly.RenderTransform?.ToString();
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            Debug.WriteLine("Deserialization: Creating Polygon: " + Name);
            Poly = new Polygon
            {
                Points = new PointCollection(Points),
                Fill = !string.IsNullOrEmpty(Fill) ? (SolidColorBrush)new BrushConverter().ConvertFromString(Fill) : null,
                Stroke = !string.IsNullOrEmpty(Stroke) ? (SolidColorBrush)new BrushConverter().ConvertFromString(Stroke) : null,
                StrokeThickness = StrokeThickness,
                Opacity = Opacity,
                RenderTransform = new TransformGroup() // Needs manual conversion if used
            };
            createScaledPoly(Poly); // Set after object is loaded
        }
               
        public AreaDefinition(string name, Polygon poly)
        {
            // Deserialization will call here with name but Poly will be null until 
            // OnDeserialized is called so capture Name but not poly.  Adding areas
            // will always create a Name, Poly and ScaledPoly.

            Debug.WriteLine("Area Definition Constructor: " + name);
            Name = name;
            if (poly == null) return;
            Poly = poly;
            createScaledPoly(Poly); // when original is created
            
            // Calculate Center Point of this Poly
            double x = 0;
            double y = 0;
            foreach (Point p in Poly.Points)
            {
                x += p.X;
                y += p.Y;
            }
            Center = new Position3D { X = x / Poly.Points.Count, Y = y / Poly.Points.Count };
        }

        private void calcBounds()
        {
            double minX = double.MaxValue;
            double minY = double.MaxValue;
            double maxX = double.MinValue;
            double maxY = double.MinValue;
            if (Poly.Points.Count == 0)
            {
                Bounds = new Rect(0, 0, 0, 0);
                return;
            }
                
            foreach (Point p in Poly.Points)
            {
                if (p.X < minX) minX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.X > maxX) maxX = p.X;
                if (p.Y > maxY) maxY = p.Y;
            }
            Bounds = new Rect(minX, minY, maxX - minX, maxY - minY);
        }

        public void SetAreaSelected(bool setSelected)
        {
            if(setSelected)
                ScaledPoly.Fill.Opacity = 255;
            else
                ScaledPoly.Fill.Opacity = 0;
        }
        
        private void createScaledPoly(Polygon original)
        {
            ScaledPoly = new Polygon
            {
                Fill = original.Fill,
                Stroke = original.Stroke,
                StrokeThickness = original.StrokeThickness,
                Opacity = original.Opacity,
                RenderTransform = original.RenderTransform,
                Points = new PointCollection(original.Points), // Copy points separately
            };
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e));
        }
    }
}
