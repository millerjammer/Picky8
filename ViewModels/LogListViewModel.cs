using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Picky8.Models;
using System.Windows.Input;
using Picky8.Dialogs;
using System.Windows;
using System.Xml.Linq;
using System.Reflection.PortableExecutable;
using System.Collections;

namespace Picky8.ViewModels
{
    public class LogListViewModel
    {
        public ProjectModel project { get; set; }
        public MachineModel machine { get; set; }

        public LogListViewModel()
        {
            project = ProjectModel.Instance;
            machine = MachineModel.Instance;
        }
    }
}
