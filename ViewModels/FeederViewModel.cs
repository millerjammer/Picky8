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
        public ProjectModel Project { get; set; }
        public FeederModel SelectedFeeder { get; set; }

        public FeederViewModel()
        {
            Project = ProjectModel.Instance;
            SelectedFeeder = Project?.SelectedCassette?.SelectedFeeder;
        }
    }
}
