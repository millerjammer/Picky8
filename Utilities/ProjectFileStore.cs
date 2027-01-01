using Newtonsoft.Json;
using Picky8.Models;
using System.Diagnostics;
using System.IO;

namespace Picky8.Utilities
{
    public static class ProjectFileStore
    {
        private static readonly JsonSerializerSettings SerializerSettings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore
        };

        public static string? ResolveProjectFilePath(ProjectModel project)
        {
            if (!string.IsNullOrWhiteSpace(project.ProjectFileName))
                return Path.GetFullPath(project.ProjectFileName.Trim());

            if (string.IsNullOrWhiteSpace(project.Path))
                return null;

            string path = project.Path.Trim();
            if (path.EndsWith(Constants.PROJECT_EXT, StringComparison.OrdinalIgnoreCase) || File.Exists(path))
                return Path.GetFullPath(path);

            if (Directory.Exists(path) || !Path.HasExtension(path))
            {
                string name = string.IsNullOrWhiteSpace(project.Name) ? "Untitled" : project.Name.Trim();
                return Path.GetFullPath(Path.Combine(path, name + Constants.PROJECT_EXT));
            }

            return Path.GetFullPath(path);
        }

        public static void Load(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new InvalidOperationException("No project file was selected.");

            string fullPath = Path.GetFullPath(filePath);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("Project file was not found.", fullPath);
            if (Directory.Exists(fullPath))
                throw new InvalidOperationException("The project path is a folder, not a project file: " + fullPath);

            ProjectModel project = ProjectModel.Instance;
            project.CloseProject();
            // CloseProject rebuilds the empty status rows. Clear them so
            // PopulateObject does not append the saved rows a second time.
            project.ProjectStatus.Clear();

            string json = File.ReadAllText(fullPath);
            JsonConvert.PopulateObject(json, project);
            project.EnsureLoadedCollections();
            project.RepairProjectStatus();
            project.RebindPickTools();

            string? folder = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrWhiteSpace(folder))
                throw new InvalidOperationException("Could not determine the project folder for " + fullPath);

            project.Path = folder;
            project.ProjectFileName = fullPath;
            if (string.IsNullOrWhiteSpace(project.Name))
                project.Name = Path.GetFileNameWithoutExtension(fullPath);

            RememberLastProject(fullPath);
            Debug.WriteLine("Loaded project: " + fullPath);
        }

        public static string Save(ProjectModel project, string? filePath = null)
        {
            string? target = string.IsNullOrWhiteSpace(filePath) ? ResolveProjectFilePath(project) : Path.GetFullPath(filePath);
            if (string.IsNullOrWhiteSpace(target))
                throw new InvalidOperationException("This project has no file path. Use Save As and choose where to write the .prj file.");

            if (Directory.Exists(target))
                throw new InvalidOperationException("Cannot save the project because this path is a folder, not a file: " + target);

            string? folder = Path.GetDirectoryName(target);
            if (string.IsNullOrWhiteSpace(folder))
                throw new InvalidOperationException("Cannot save the project because the folder is missing from: " + target);

            Directory.CreateDirectory(folder);

            string json = JsonConvert.SerializeObject(project, SerializerSettings);
            WriteAtomically(target, json);

            project.Path = folder;
            project.ProjectFileName = target;
            if (string.IsNullOrWhiteSpace(project.Name))
                project.Name = Path.GetFileNameWithoutExtension(target);

            RememberLastProject(target);
            Debug.WriteLine("Saved project: " + target);
            return target;
        }

        public static string? ReadLastProjectPath()
        {
            MachineModel machine = MachineModel.Instance;
            string? saved = machine.Settings?.LastProjectFile;
            if (string.IsNullOrWhiteSpace(saved))
                return null;
            return saved.Trim();
        }

        public static void RememberLastProject(string filePath)
        {
            MachineModel machine = MachineModel.Instance;
            if (machine.Settings == null)
                return;

            machine.Settings.LastProjectFile = filePath;
            try
            {
                string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
                Directory.CreateDirectory(appDataPath);
                string settingsPath = Path.Combine(appDataPath, Constants.SETTINGS_FILE_NAME);
                File.WriteAllText(settingsPath, JsonConvert.SerializeObject(machine.Settings, SerializerSettings));
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Could not remember the last project: " + ex.Message);
            }
        }

        private static void WriteAtomically(string target, string contents)
        {
            string tempPath = target + ".tmp";
            try
            {
                File.WriteAllText(tempPath, contents);
                if (File.Exists(target))
                {
                    ClearBlockingAttributes(target);
                    File.Replace(tempPath, target, null);
                }
                else
                {
                    File.Move(tempPath, target);
                }
            }
            catch
            {
                TryDelete(tempPath);
                throw;
            }
        }

        private static void ClearBlockingAttributes(string target)
        {
            FileAttributes attributes = File.GetAttributes(target);
            FileAttributes blocked = FileAttributes.ReadOnly | FileAttributes.Hidden;
            if ((attributes & blocked) == 0)
                return;

            Debug.WriteLine("Clearing read-only or hidden attributes before saving " + target);
            File.SetAttributes(target, attributes & ~blocked);
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Could not delete temporary project file " + path + ": " + ex.Message);
            }
        }
    }
}
