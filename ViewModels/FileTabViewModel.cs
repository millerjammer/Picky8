using System.Windows.Input;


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

        private void OnFileCommand() => Console.WriteLine("File Clicked");
        private void OnOpenCommand() => Console.WriteLine("Open Clicked");
        private void OnSaveCommand() => Console.WriteLine("Save Clicked");
        private void OnSaveAsCommand() => Console.WriteLine("SaveAs Clicked");
        private void OnImportCommand() => Console.WriteLine("Import Clicked");

    }
}
