using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Picky8.Models;

namespace Picky8.ViewModels
{
    class PickToolViewModel : INotifyPropertyChanged
    {

        private PickToolModel pickToolModel;
        public PickToolModel PickToolModel
        {
            get { return pickToolModel; }
            set { pickToolModel = value; OnPropertyChanged(nameof(PickToolModel)); }
        }

        public PickToolViewModel(PickToolModel pickTool)
        {
            this.PickToolModel = pickTool;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
