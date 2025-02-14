using System.Windows.Input;
using System.Diagnostics;


namespace Picky8
{
    public class FileTabViewModel
    {
        public ICommand FileCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand OpenCommand { get; }
        public ICommand NewCommand { get; }
        public ICommand ClearCommand { get; }

        public FileTabViewModel()
        {
            FileCommand = new RelayCommand(OnFileCommand);
            SaveCommand = new RelayCommand(OnOpenCommand);
            OpenCommand = new RelayCommand(OnSaveCommand);
            NewCommand = new RelayCommand(OnSaveAsCommand);
            ClearCommand = new RelayCommand(OnImportCommand);
        }

        private void OnFileCommand() => Debug.WriteLine("File Clicked");
        private void OnOpenCommand() => Debug.WriteLine("Open Clicked");
        private void OnSaveCommand() => Debug.WriteLine("Save Clicked");
        private void OnSaveAsCommand() => Debug.WriteLine("SaveAs Clicked");
        private void OnImportCommand() => Debug.WriteLine("Import Clicked");

    }
}
