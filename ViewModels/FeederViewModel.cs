using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Navigation;
using OpenCvSharp;
using Picky8.Models;

namespace Picky8.ViewModels
{
    
    class FeederViewModel
    {
        public ProjectModel project { get; set; }
        public MachineModel machine { get; set; }
        public FeederModel Feeder { get; set; }


        public FeederViewModel(FeederModel feeder)
        {
            project = ProjectModel.Instance;
            machine = MachineModel.Instance;
            Feeder = feeder;
        }

        public ICommand LocateFeederCommand { get { return new RelayCommand(LocateFeeder); } }
        public void LocateFeeder()
        {
           
        }

        public ICommand GoToFeederCommand { get { return new RelayCommand(GoToFeeder); } }
        public void GoToFeeder()
        {
            machine.Messages.Add(GCommand.G_SetPosition(Feeder.Origin.X, Feeder.Origin.Y, 0, 0, 0));

        }

        public ICommand TapeAdvanceCommand { get { return new RelayCommand(TapeAdvance); } }
        public void TapeAdvance()
        {
            AreaDefinition area = machine.Settings.GetArea(Constants.AREA_FEEDER_DRIVE_NAME);
            if (Math.Abs(machine.Current.X - Feeder.Origin.X) > 0.1 || Math.Abs(machine.Current.Y - (area.Bounds.Y + area.Bounds.Height)) > 0.1) {
                // If not at tape advance go to front of zone first for straight approach
                machine.Messages.Add(GCommand.G_SetPosition(Feeder.Origin.X, area.Bounds.Y, 0, 0, 0));
                machine.Messages.Add(GCommand.G_FinishMoves());
                machine.Messages.Add(GCommand.G_SetPosition(Feeder.Origin.X, area.Bounds.Y + area.Bounds.Height, 0, 0, 0));
                machine.Messages.Add(GCommand.G_FinishMoves());
            }
            machine.Messages.Add(GCommand.G_DriveTapeAdvance((int)Feeder.TapeInterval * 10));
        }

        public ICommand GoToNextComponentCommand { get { return new RelayCommand(GoToNextComponent); } }
        private void GoToNextComponent()
        {
            MachineModel machine = MachineModel.Instance;

            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_SetPosition(Feeder.NextPartOpticalLocation.X, Feeder.NextPartOpticalLocation.Y, 0, 0, 0));
        }

        public ICommand GoToNextPickComponentCommand { get { return new RelayCommand(GoToNextPickComponent); } }
        private void GoToNextPickComponent()
        {
            MachineModel machine = MachineModel.Instance;

            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_EnableValve(false));
            machine.Messages.Add(GCommand.G_SetPosition(Feeder.NextPartPickLocation.X, Feeder.NextPartPickLocation.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_ProbeZ(Feeder.NextPartPickLocation.Z, machine.Settings.ProbeRate));
        }

        public ICommand PickNextComponentCommand { get { return new RelayCommand(PickNextComponent); } }
        public void PickNextComponent()
        {
            MachineModel machine = MachineModel.Instance;
            Feeder.PickPart();
        }

        public ICommand CapturePartTemplateCommand { get { return new RelayCommand(CapturePartTemplate); } }
        public void CapturePartTemplate()
        {
            MachineModel machine = MachineModel.Instance;

            Debug.WriteLine("Set Part Template");
            Mat mat = new Mat();
            Mat part_mat = new Mat();
            Cv2.CopyTo(machine.downCamera.CaptureImage, mat);
            using (OpenCvSharp.Window window = new OpenCvSharp.Window("Select ROI"))
            {
                window.Image = mat;

                // Use SelectROI to interactively select a region
                try
                {
                    OpenCvSharp.Rect roi = Cv2.SelectROI("Select ROI", mat);
                    // Capture the selected ROI
                    part_mat = new Mat(machine.downCamera.ColorImage, roi);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Ouch - Memory Exception: " + ex.ToString());
                }

                // Write Part template to file
                DateTime now = DateTime.Now;
                ProjectModel project = ProjectModel.Instance;
                String path = project.Path;
                String filename = FileUtils.ConvertToHashedFilename(Feeder.QRCode, Constants.FEEDER_TEMPLATE_FILE_EXTENTION);
                Cv2.ImWrite(filename, part_mat);
                while (File.Open(filename, FileMode.Open, FileAccess.Read, FileShare.Read) == null) { }
                Feeder.Part.TemplateFileName = filename;

                string msg = string.Format("Part Template Saved Successfully.\n{0}", filename);
             }
        }
    }
}
