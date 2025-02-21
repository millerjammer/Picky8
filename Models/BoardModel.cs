using System.ComponentModel;
using System.Reflection.PortableExecutable;


namespace Picky8.Models
{
    public class BoardModel : INotifyPropertyChanged
    {

        public double PcbOriginX { get; set; }
        public double PcbOriginY {  get; set; }
        public double PcbThickness { get; set; }

        public string name = "Board";
        public string Name
        {
            get { return name; }
            set { name = value; OnPropertyChanged(nameof(Name)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e));
        }
    }
}
