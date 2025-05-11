using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Picky8.Utilities;


namespace Picky8.Models
{
    public class ProjectStatusItem : INotifyPropertyChanged
    {
        private string text;
        public string Text
        {
            get { return text; }
            set { text = value; OnPropertyChanged(nameof(Text)); }
        }

        private StateFactory state;
        public StateFactory State
        {
            get { return state; }
            set { state = value; OnPropertyChanged(nameof(State)); }
        }

        public ProjectStatusItem()
        {
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
