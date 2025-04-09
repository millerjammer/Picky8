using Microsoft.Win32;
using Newtonsoft.Json;
using Picky8.Dialogs;
using Picky8.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows;
using System.IO;
using System.Reflection.PortableExecutable;

namespace Picky8.ViewModels
{
    public class CalibrationTabViewModel
    {
        public CalibrationTabViewModel()
        {

        }

        public ICommand WriteStepPerUnitCommand { get { return new RelayCommand(WriteStepPerUnit); } }
        private void WriteStepPerUnit()
        {
            MachineModel machine = MachineModel.Instance;
            machine.Messages.Add(GCommand.G_SetStepsPerUnit(machine.Cal.CalculatedStepsPerUnitX, machine.Cal.CalculatedStepsPerUnitY, machine.Cal.CalculatedStepsPerUnitZ));
            machine.Messages.Add(GCommand.G_GetStepsPerUnit());
        }
        public ICommand ReadStepPerUnitCommand { get { return new RelayCommand(ReadStepPerUnit); } }
        private void ReadStepPerUnit()
        {
            MachineModel machine = MachineModel.Instance;
            machine.Messages.Add(GCommand.G_GetStepsPerUnit());
        }

        public ICommand CalibrationSaveCommand { get { return new RelayCommand(CalSave); } }
        private void CalSave()
        {
            MachineModel machine = MachineModel.Instance;
            ConfirmationDialog dialog = new ConfirmationDialog();

            string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
            Directory.CreateDirectory(appDataPath);

            string filename = appDataPath + "\\" + Constants.CALIBRATION_FILE_NAME;

            try
            {
                File.WriteAllText(filename, JsonConvert.SerializeObject(machine.Cal, new JsonSerializerSettings
                { Formatting = Formatting.Indented, ReferenceLoopHandling = ReferenceLoopHandling.Ignore }));

                dialog.DataContext = new DialogViewModel
                {
                    Title = "Success",
                    BodyMessage = "Calibration Settings Saved",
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
}

