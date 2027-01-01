using Newtonsoft.Json;
using Picky8.Models;
using System.Diagnostics;
using System.IO;

namespace Picky8.Utilities
{
    public static class SettingsFile
    {
        public static string GetPath()
        {
            string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
            return Path.Combine(appDataPath, Constants.SETTINGS_FILE_NAME);
        }

        public static void Save(SettingsModel? settings)
        {
            if (settings == null)
                return;

            // A settings rewrite must not drop the last project path.
            string? recorded = null;
            string recordPath = ProjectFileStore.LastProjectRecordPath();
            if (File.Exists(recordPath))
                recorded = File.ReadAllText(recordPath).Trim();
            if (string.IsNullOrWhiteSpace(settings.LastProjectFile) && !string.IsNullOrWhiteSpace(recorded))
                settings.LastProjectFile = recorded;

            string settingsPath = GetPath();
            Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
            File.WriteAllText(settingsPath, JsonConvert.SerializeObject(settings, new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore
            }));
            Debug.WriteLine("Settings written: " + settingsPath + " LastProjectFile=" + (settings.LastProjectFile ?? "(null)"));
        }
    }
}
