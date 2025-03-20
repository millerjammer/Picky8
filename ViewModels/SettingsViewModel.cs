using Picky8.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Picky8.ViewModels
{
    public class SettingsViewModel(SettingsModel settings)
    {
        public MachineModel Machine = MachineModel.Instance;
        public SettingsModel Settings { get; } = settings;
               
    }
}
