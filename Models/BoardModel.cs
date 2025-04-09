using System.ComponentModel;


namespace Picky8.Models
{
    public class BoardModel : INotifyPropertyChanged
    {
        private Position3D origin = new Position3D();
        public Position3D Origin
        {
            get { return origin; }
            set { origin = value; OnPropertyChanged(nameof(Origin)); } 
        }

        private string name = "Board";
        public string Name
        {
            get { return name; }
            set { name = value; OnPropertyChanged(nameof(Name)); }
        }

        private double thickness = Constants.DEFAULT_BOARD_THICKNESS_MM;
        public double Thickness
        {
            get { return thickness; }
            set { thickness = value; OnPropertyChanged(nameof(Thickness)); }
        }


        public void PlacePart()
        {

        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
