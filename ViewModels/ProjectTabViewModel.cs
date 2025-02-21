using System.Windows.Input;
using System.Diagnostics;
using System.Reflection.PortableExecutable;
using Microsoft.Win32;
using System.IO;
using Picky8.ViewModels;
using Picky8.Views;
using Picky8.Models;


namespace Picky8
{
    public class ProjectTabViewModel
    {

        public ProjectTabViewModel projectVM { get; set; }

        private MachineModel machine;
        public ProjectTabViewModel()
        {
            machine = MachineModel.Instance;
       }

        public ICommand ProjectNewCommand { get { return new RelayCommand(ProjectNew); } }
        private void ProjectNew()
        {

        }
        public ICommand ProjectOpenCommand { get { return new RelayCommand(ProjectOpen); } }
        private void ProjectOpen()
        {

        }
        public ICommand ProjectSaveCommand { get { return new RelayCommand(ProjectSave); } }
        private void ProjectSave()
        {

        }
        public ICommand AddCassetteCommand { get { return new RelayCommand(AddCassette); } }
        private void AddCassette()
        {
            ProjectModel project = ProjectModel.Instance;
            project.AddCassette();
        }
        public ICommand ProjectImportCommand { get { return new RelayCommand(ProjectImport); } }
        private void ProjectImport()
        {
            ProjectModel project = ProjectModel.Instance;
            project.ImportPickNPlace();
        }
        /* Context Menu */
        public ICommand AddToCassetteCommand { get { return new RelayCommand(AddToCassette); } }
        private void AddToCassette()
        {
            Debug.WriteLine("Add to Cassette");
        }
    }
}
