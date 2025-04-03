using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Navigation;
using Picky8.Models;

namespace Picky8.ViewModels
{
    
    class FeederViewModel
    {
        public ProjectModel project { get; set; }
        public MachineModel machine { get; set; }
        public FeederModel Feeder { get; set; }


        public FeederViewModel(FeederModel feeder)
        {
            project = ProjectModel.Instance;
            machine = MachineModel.Instance;
            Feeder = feeder;
        }

        public ICommand LocateFeederCommand { get { return new RelayCommand(LocateFeeder); } }
        public void LocateFeeder()
        {
           
        }
    }
}
