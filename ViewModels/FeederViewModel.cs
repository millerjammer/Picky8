using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Picky8.Models;

namespace Picky8.ViewModels
{
    
    class FeederViewModel
    {
        public ProjectModel project { get; set; }
        public MachineModel machine { get; set; }
        public FeederModel SelectedFeeder { get; set; }

        public FeederViewModel()
        {
            project = ProjectModel.Instance;
            machine = MachineModel.Instance;
            SelectedFeeder = machine?.SelectedCassette?.SelectedFeeder;
        }
    }
}
