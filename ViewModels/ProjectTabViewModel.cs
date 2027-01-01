using System.Windows.Input;
using System.Diagnostics;
using Microsoft.Win32;
using System.IO;
using Picky8.ViewModels;
using Picky8.Views;
using Picky8.Models;
using Picky8.Dialogs;
using Picky8.Utilities;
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
                    project.Name = string.IsNullOrWhiteSpace(vm.InputTextField1) ? "New Project" : vm.InputTextField1.Trim();
                    string parentFolder = string.IsNullOrWhiteSpace(vm.InputTextField2)
                        ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                        : vm.InputTextField2.Trim();
                    project.Path = Path.Combine(parentFolder, project.Name);
                    if (!Directory.Exists(project.Path))
                    {
                        Directory.CreateDirectory(project.Path);
                    }
                    project.ProjectFileName = Path.Combine(project.Path, project.Name + Constants.PROJECT_EXT);
                    Debug.WriteLine("New Project: " + project.ProjectFileName);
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
                    ProjectFileStore.Load(openFileDialog.FileName);
                    RefreshStatusBar();
                    
                    dialog.DataContext = new DialogViewModel
                    {
                        Title = "Success",
                        BodyMessage = "Project Loaded\r" + openFileDialog.FileName,
                        Button1Text = "OK",
                        Button1Command = new RelayCommand(() => dialog.Close())
                    };
                }
                catch (Exception ex)
                {

                    dialog.DataContext = new DialogViewModel
                    {
                        Title = "Couldn't Read Project Error",
                        BodyMessage = "Could not open:\r" + openFileDialog.FileName + "\r" + ex.Message,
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

        public ICommand ProjectOpenLogCommand { get { return new RelayCommand(ProjectOpenLog); } }
        private void ProjectOpenLog()
        {
            ProjectModel project = ProjectModel.Instance;
            var dialog = new ConfirmationDialog();
            try
            {
                string? target = FindProjectLogTarget(project);
                if (target == null)
                    throw new InvalidOperationException("There is no project log yet. Place parts with logging enabled, or export the log first.");

                Process.Start(new ProcessStartInfo
                {
                    FileName = target,
                    UseShellExecute = true
                });
                return;
            }
            catch (Exception ex)
            {
                dialog.DataContext = new DialogViewModel
                {
                    Title = "Couldn't Open Log",
                    BodyMessage = ex.Message,
                    Button1Text = "OK",
                    Button1Command = new RelayCommand(() => dialog.Close())
                };
            }
            dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            dialog.Show();
        }

        private static string? FindProjectLogTarget(ProjectModel project)
        {
            if (string.IsNullOrWhiteSpace(project.Path) || !Directory.Exists(project.Path))
                return null;

            string logFolder = Path.Combine(project.Path, Constants.PROJECT_LOG_FOLDER_NAME);
            string csv = Path.Combine(logFolder, "log.csv");
            if (File.Exists(csv))
                return csv;

            if (Directory.Exists(logFolder))
            {
                string? exportedCsv = Directory.GetDirectories(logFolder, "Export-*")
                    .Select(folder => Path.Combine(folder, "log.csv"))
                    .Where(File.Exists)
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(exportedCsv))
                    return exportedCsv;

                if (Directory.EnumerateFileSystemEntries(logFolder).Any() || (project.LogList != null && project.LogList.Count > 0))
                    return logFolder;
            }

            return null;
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
            string filename = ProjectFileStore.ResolveProjectFilePath(project);
            if (string.IsNullOrWhiteSpace(filename))
            {
                ProjectSaveAs();
                return;
            }

            SaveProjectTo(filename);
        }

        public ICommand ProjectSaveAsCommand { get { return new RelayCommand(ProjectSaveAs); } }
        private void ProjectSaveAs()
        {
            ProjectModel project = ProjectModel.Instance;
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Title = "Save Project As",
                Filter = "Project Files (*" + Constants.PROJECT_EXT + ")|*" + Constants.PROJECT_EXT + "|All Files (*.*)|*.*",
                FileName = string.IsNullOrWhiteSpace(project.Name) ? "Untitled" + Constants.PROJECT_EXT : project.Name + Constants.PROJECT_EXT,
                InitialDirectory = string.IsNullOrWhiteSpace(project.Path)
                    ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                    : project.Path
            };

            if (saveFileDialog.ShowDialog() == true)
                SaveProjectTo(saveFileDialog.FileName);
        }

        public static bool TryOpenLastProject(out string message)
        {
            message = "";
            string? lastProject = null;
            try
            {
                lastProject = ProjectFileStore.ReadLastProjectPath();
            }
            catch (Exception ex)
            {
                message = "Could not read the last project path: " + ex.Message;
                Debug.WriteLine(message);
                return false;
            }

            Debug.WriteLine("Startup last project path: " + (lastProject ?? "(none)"));
            if (string.IsNullOrWhiteSpace(lastProject))
            {
                message = "No project file loaded";
                Debug.WriteLine("Startup restore: no last project path was stored.");
                return false;
            }

            bool exists = File.Exists(lastProject);
            Debug.WriteLine("Startup last project exists: " + exists + " path=" + lastProject);
            if (!exists)
            {
                message = "Could not open last project: " + lastProject + " (file not found)";
                Debug.WriteLine(message);
                return false;
            }

            try
            {
                ProjectFileStore.Load(lastProject);
                ProjectModel project = ProjectModel.Instance;
                message = project.GetStatusBarText();
                Debug.WriteLine("Startup restore load result: success. Parts=" + project.PickList.Count + " PickListFileName=" + project.PickListFileName);
                return true;
            }
            catch (Exception ex)
            {
                message = "Could not open last project: " + lastProject + " (" + ex.Message + ")";
                Debug.WriteLine("Startup restore load result: " + ex);
                return false;
            }
        }

        private void SaveProjectTo(string filename)
        {
            var dialog = new ConfirmationDialog();
            try
            {
                string savedPath = ProjectFileStore.Save(ProjectModel.Instance, filename);
                RefreshStatusBar();

                dialog.DataContext = new DialogViewModel
                {
                    Title = "Success",
                    BodyMessage = string.Format("Project Saved\r{0}", savedPath),
                    Button1Text = "OK",
                    Button1Command = new RelayCommand(() => dialog.Close())
                };
            }
            catch (Exception ex)
            {
                dialog.DataContext = new DialogViewModel
                {
                    Title = "Couldn't Save Project",
                    BodyMessage = "Could not save:\r" + filename + "\r" + ex.Message,
                    Button1Text = "OK",
                    Button1Command = new RelayCommand(() => dialog.Close())
                };
            }
            dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            dialog.Show();
        }

        private static void RefreshStatusBar()
        {
            if (Application.Current?.MainWindow is MainWindow mainWindow)
                mainWindow.RefreshProjectStatus();
        }


        /* Context Menu */
        public ICommand AddToCassetteCommand { get { return new RelayCommand(AddToCassette); } }
        private void AddToCassette()
        {
            Debug.WriteLine("Add to Cassette");
        }
    }
}
