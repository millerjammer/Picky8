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
            // Create New Project Dialog
            NewProjectDialog dialog = new NewProjectDialog();
            dialog.DataContext = new DialogViewModel
            {
                InputTextField1 = "New Project",
                InputTextField2 = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Button1Command = new RelayCommand(() => dialog.DialogResult = true),
                Button2Command = new RelayCommand(() => dialog.DialogResult = false)
            };

            dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            if(dialog.ShowDialog() == true)
            {
                if (dialog.DataContext is DialogViewModel vm)
                {
                    ProjectModel project = ProjectModel.Instance;
                    project.CloseProject();
                    project.Name = vm.InputTextField1;
                    project.Path = vm.InputTextField2 + System.IO.Path.DirectorySeparatorChar.ToString() + project.Name;
                    if (!Directory.Exists(project.Path))
                    {
                        Directory.CreateDirectory(project.Path);
                    }
                    Debug.WriteLine("New Project: " + project.Path);
                    ProjectSave();
                }
            }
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
                    ProjectModel project = ProjectModel.Instance;
                    project.CloseProject();
                    // Read file content
                    string json = File.ReadAllText(openFileDialog.FileName);
                    // Deserialize JSON into ProjectModel instance
                    JsonConvert.PopulateObject(json, project);
                    // Manually set Comboboxes
                    foreach (var cassette in project.Cassettes)
                    {
                        foreach (var feeder in cassette.Feeders)
                        {
                            // Manually set a combo box because the object reference is different on load
                            feeder.PickTool = project.Tools.FirstOrDefault(t => t.Description == feeder.PickTool?.Description);
                        }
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
        public ICommand ProjectExportLogCommand { get { return new RelayCommand(ProjectExportLog); } }
        private void ProjectExportLog()
        {
            ProjectModel project = ProjectModel.Instance;
            var dialog = new ConfirmationDialog();
            try
            {
                if (project.LogList == null || project.LogList.Count == 0)
                    throw new InvalidOperationException("The project log is empty.");

                string exportRoot = string.IsNullOrWhiteSpace(project.Path)
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), Constants.APPLICATION_FOLDER_NAME, Constants.PROJECT_LOG_FOLDER_NAME)
                    : Path.Combine(project.Path, Constants.PROJECT_LOG_FOLDER_NAME);
                string exportFolder = Path.Combine(exportRoot, "Export-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                Directory.CreateDirectory(exportFolder);

                var lines = new List<string> { "Description,ImageFile" };
                int index = 0;
                foreach (LogEntryModel entry in project.LogList)
                {
                    index++;
                    string exportedImage = "";
                    if (!string.IsNullOrEmpty(entry.ImageFileName) && File.Exists(entry.ImageFileName))
                    {
                        exportedImage = string.Format("{0:000}-{1}", index, Path.GetFileName(entry.ImageFileName));
                        File.Copy(entry.ImageFileName, Path.Combine(exportFolder, exportedImage), true);
                    }
                    string description = (entry.Description ?? "").Replace("\"", "\"\"");
                    lines.Add(string.Format("\"{0}\",\"{1}\"", description, exportedImage));
                }
                File.WriteAllLines(Path.Combine(exportFolder, "log.csv"), lines);

                dialog.DataContext = new DialogViewModel
                {
                    Title = "Success",
                    BodyMessage = string.Format("Project Log Exported\r{0}", exportFolder),
                    Button1Text = "OK",
                    Button1Command = new RelayCommand(() => dialog.Close())
                };
            }
            catch (Exception ex)
            {
                dialog.DataContext = new DialogViewModel
                {
                    Title = "Couldn't Export Log",
                    BodyMessage = ex.Message,
                    Button1Text = "OK",
                    Button1Command = new RelayCommand(() => dialog.Close())
                };
            }
            dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            dialog.Show();
        }

        public ICommand ProjectDeleteLogCommand { get { return new RelayCommand(ProjectDeleteLog); } }
        private void ProjectDeleteLog()
        {
            ProjectModel project = ProjectModel.Instance;
            foreach (LogEntryModel entry in project.LogList)
            {
                try
                {
                    if (!string.IsNullOrEmpty(entry.ImageFileName ) && File.Exists(entry.ImageFileName))
                    {
                        File.Delete(entry.ImageFileName);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to delete {entry.ImageFileName}: {ex.Message}");
                }
            }
            project.LogList.Clear();
        }
        public ICommand ProjectSaveCommand { get { return new RelayCommand(ProjectSave); } }
        private void ProjectSave()
        {
            ProjectModel project = ProjectModel.Instance;

            var dialog = new ConfirmationDialog();
            try
            {
                string filename = project.Path + "\\" + project.Name + Constants.PROJECT_EXT;
                File.WriteAllText(filename, JsonConvert.SerializeObject(project, new JsonSerializerSettings
                { Formatting = Formatting.Indented, ReferenceLoopHandling = ReferenceLoopHandling.Ignore }));

                dialog.DataContext = new DialogViewModel
                {
                    Title = "Success",
                    BodyMessage = string.Format("Project Saved\r{0}", filename),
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


        /* Context Menu */
        public ICommand AddToCassetteCommand { get { return new RelayCommand(AddToCassette); } }
        private void AddToCassette()
        {
            Debug.WriteLine("Add to Cassette");
        }
    }
}
