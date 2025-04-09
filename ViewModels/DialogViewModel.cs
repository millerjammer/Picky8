using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using Picky8.Dialogs;
using Picky8.Models;

namespace Picky8.ViewModels
{
    public class DialogViewModel : INotifyPropertyChanged
    {
        public string Title { get; set; }
        public string BodyMessage { get; set; }

        // For TwoButtonTextBoxDialog
        public string InputText { get; set; }

        public string InputTextField1 { get; set; }
        public string InputTextField2 { get; set; }

        private ObservableCollection<CassetteModel> _cassetteItems;
        public ObservableCollection<CassetteModel> CassetteItems
        {
            get => _cassetteItems;
            set
            {
                _cassetteItems = value;
                SelectedCassette = _cassetteItems?.Any() == true ? _cassetteItems.First() : null;
            }
        }
        public CassetteModel SelectedCassette { get; set; }

        public string Button1Text { get; set; }
        public string Button2Text { get; set; }
        public string Button3Text { get; set; }
        public string ButtonText { get; set; }

        public ICommand Button1Command { get; set; }
        public ICommand Button2Command { get; set; }
        public ICommand Button3Command { get; set; }
        public ICommand ButtonCommand { get; set; }

       
        public event PropertyChangedEventHandler PropertyChanged;
    }

   
}
