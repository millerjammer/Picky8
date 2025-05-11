using DirectShowLib.BDA;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Picky8.Utilities
{

    public class StateFactory : INotifyPropertyChanged
    {
        public string name;
        public string Name
        {
            get { return name; }
            set { name = value; OnPropertyChanged(nameof(Name)); }
        }

        public string color;
        public string Color
        {
            get { return color; }
            set { color = value; OnPropertyChanged(nameof(Color)); }
        }

        public StateFactory()
        {

        }
               
        private StateFactory(string name, string color)
        {
            Name = name;
            Color = color;
        }

        // Factory methods
        public static StateFactory CreateUnknown() => new StateFactory("Unknown", "LightGray");
        public static StateFactory CreateNotReady() => new StateFactory("Not Ready", "Orange");
        public static StateFactory CreatePending() => new StateFactory("Pending", "LightYellow");
        public static StateFactory CreateReady() => new StateFactory("Ready", "LightGreen");
        public static StateFactory CreateError() => new StateFactory("Error", "IndianRed");

        public bool IsEqual(StateFactory state, StateFactory other)
        {
             return state.Name.Equals(other.Name);
        }

        public override string ToString() => Name;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
