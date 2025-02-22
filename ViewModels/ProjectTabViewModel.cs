using System.Windows.Input;
using System.Diagnostics;
using System.Reflection.PortableExecutable;
using Microsoft.Win32;
using System.IO;
using Picky8.ViewModels;
using Picky8.Views;
using Picky8.Models;
using Newtonsoft.Json;
using Picky8.Dialogs;
using System.Xml.Linq;
using System.Windows;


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
            // Create Open File Dialog
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Title = "Open Project",
                Filter = "Project Files (*" + Constants.PROJECT_EXT + ")|*" + Constants.PROJECT_EXT + "|All Files (*.*)|*.*",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            // Show Dialog & Load if Confirmed
            if (openFileDialog.ShowDialog() == true)
            {
                var dialog = new ConfirmationDialog();
                try
                {
                    // Read file content
                    string json = File.ReadAllText(openFileDialog.FileName);

                    // Deserialize JSON into ProjectModel instance
                    ProjectModel project = ProjectModel.Instance;
                    if (!project.SetProject(JsonConvert.DeserializeObject<ProjectModel>(json)))
                    {
                        throw (new Exception("Application not compatible with the loaded project."));
                    }
                    
                    dialog.DataContext = new DialogViewModel
                    {
                        Title = "Success",
                        BodyMessage = "Project Loaded",
                        Button1Text = "OK",
                        Button1Command = new RelayCommand(() => dialog.Close())
                    };
                }
                catch (Exception ex)
                {

                    dialog.DataContext = new DialogViewModel
                    {
                        Title = "Couldn't Read Project Error",
                        BodyMessage = ex.ToString(),
                        Button1Text = "OK",
                        Button1Command = new RelayCommand(() => dialog.Close())
                    };

                }
                dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dialog.Show();
            }
        }
        public ICommand ProjectSaveCommand { get { return new RelayCommand(ProjectSave); } }
        private void ProjectSave()
        {
            ProjectModel project = ProjectModel.Instance;

            // Create Save File Dialog
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Title = "Save Project",
                Filter = "Project Files (*" + Constants.PROJECT_EXT + ")|*" + Constants.PROJECT_EXT + "|All Files (*.*)|*.*",
                FileName = project.Name + Constants.PROJECT_EXT,
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            // Show Dialog & Save if Confirmed
            if (saveFileDialog.ShowDialog() == true)
            {
                var dialog = new ConfirmationDialog();
                try
                {
                    String path = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    string filename = path + "\\" + project.Name + Constants.PROJECT_EXT;
                    File.WriteAllText(filename, JsonConvert.SerializeObject(project, new JsonSerializerSettings
                    { Formatting = Formatting.Indented, ReferenceLoopHandling = ReferenceLoopHandling.Ignore } ));

                    dialog.DataContext = new DialogViewModel
                    {
                        Title = "Success",
                        BodyMessage = "Project Saved",
                        Button1Text = "OK",
                        Button1Command = new RelayCommand(() => dialog.Close())
                    };
                }
                catch (Exception ex)
                {
                    dialog.DataContext = new DialogViewModel
                    {
                        Title = "Error",
                        BodyMessage = ex.ToString(),
                        Button1Text = "OK",
                        Button1Command = new RelayCommand(() => dialog.Close())
                    };
                }
                dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dialog.Show();
            }
        }

        public ICommand AddCassetteCommand { get { return new RelayCommand(AddCassette); } }
        private void AddCassette()
        {
            ProjectModel project = ProjectModel.Instance;
            project.Cassettes.Add(new CassetteModel { Name = "Untitled Cassette" });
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
