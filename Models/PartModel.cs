using System;
using OpenCvSharp;
using System.ComponentModel;
using Newtonsoft.Json;
using System.IO;
using System.Diagnostics;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Xaml;
using System.Runtime.Serialization;
using Picky8.Utilities;

namespace Picky8.Models
{
    public class PartModel : INotifyPropertyChanged
    {

        ProjectModel project = ProjectModel.Instance;

        private string templateFileName;
        public string TemplateFileName
        {
            get { return templateFileName; }
            set { templateFileName = value; LoadTemplateImage(); OnPropertyChanged(nameof(TemplateFileName)); }
        }

        private string description;
        public string Description
        {
            get { return description; }
            set { description = value; OnPropertyChanged(nameof(Description)); }
        }

        private bool isInView = false;
        public bool IsInView
        {
            get { return isInView; }
            set { isInView = value; OnPropertyChanged(nameof(IsInView)); }
        }
                      
        private double thickness;
        public double Thickness
        {
            get { return thickness;}
            set { thickness = value; OnPropertyChanged(nameof(Thickness)); }
        }
        
        private Position3D placement;
        public Position3D Placement
        {
            get { return placement; }
            set { placement = value; OnPropertyChanged(nameof(Placement)); }
        }

        private bool isQueued = false;
        public bool IsQueued
        {
            get { return isQueued && IsAssigned; }
            set
            {
                if (isQueued == value)
                    return;
                isQueued = value;
                OnPropertyChanged(nameof(IsQueued));
            }
        }

        public FeederModel AssignedFeeder
        {
            get
            {
                if (project?.Cassettes == null)
                    return null;

                foreach (var cassette in project.Cassettes)
                {
                    foreach (var feeder in cassette.Feeders)
                    {
                        var part = feeder.Part;
                        if (part != null &&
                                string.Equals(part.Description, Description, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(part.Footprint, Footprint, StringComparison.OrdinalIgnoreCase))
                        {
                            return feeder;
                        }
                    }
                }
                return null;
            }
        }

        public bool IsAssigned
        {
            get
            {
                if (project?.Cassettes == null)
                    return false;

                foreach (var cassette in project.Cassettes)
                {
                    foreach (var feeder in cassette.Feeders)
                    {
                        var part = feeder.Part;
                        if (part != null &&
                            string.Equals(part.Description, Description, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(part.Footprint, Footprint, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
        }
                
        /* These are typically not editable, so they don't need UI notification */
        public string Designator { get; set; }
        public string Comment { get; set; }
        public string Layer { get; set; }
        public string Footprint { get; set; }

        [JsonIgnore]
        public string AlignmentLabel
        {
            get
            {
                string value = !string.IsNullOrWhiteSpace(Comment) ? Comment : Description;
                return string.IsNullOrWhiteSpace(value) ? Designator : Designator + "  " + value;
            }
        }

        [JsonIgnore]        
        public Mat tMat { get; set; }

        [JsonIgnore]
        private BitmapSource templateImage;
        [JsonIgnore]
        public BitmapSource TemplateImage
        {
            get { return templateImage; }
            set { templateImage = value; OnPropertyChanged(nameof(TemplateImage)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public PartModel()
        {
            if (templateFileName == null)
            {
                string programPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                TemplateFileName = Path.Combine(programPath, "Picky", "no_image.png");
            }
            Debug.WriteLine("File: " + TemplateFileName);
            Placement = new Position3D(0, 0, 0);
        }

        public Position3D GetPlaceCameraPosition()
        {
            /* Board origin is the camera pose over the PCB origin mark. */
            return project.Board.MapPartToMachine(Placement.X, Placement.Y);
        }
        
        public void PlacePart()
        {
            /*----------------------------------------------------------
             * This is where the action happens, this function places the 
             * part.  Requires a part on the tip. Vacuume on, valve vacuum
             * --------------------------------------------------------*/

            MachineModel machine = MachineModel.Instance;
            if (!machine.IsHomed)
            {
                Debug.WriteLine("PlacePart blocked: machine is not homed.");
                return;
            }
            if (AssignedFeeder?.PickTool != null && !AssignedFeeder.PickTool.CalibrationValid)
                Debug.WriteLine("Warning: placing with an uncalibrated tool. " + AssignedFeeder.PickTool.StatusTip);
            // Correct for board orgin & off to pick tip
            double partThickness = AssignedFeeder.Part.Thickness;
            double z = machine.Cal.Target.LowerPad.Z - AssignedFeeder.PickTool.Length - project.Board.Thickness - partThickness;

            // Get the tool offset for this part and apply
            machine.Messages.Add(GCommand.SetNextPlacePosition(this));
            machine.Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_ProbeZ(z, machine.Settings.ProbeRate));
            machine.Messages.Add(GCommand.G_FinishMoves());
            if (machine.IsPreviewNoVac == false)
            {
                machine.Messages.Add(GCommand.G_EnableVacuum(false));
                machine.Messages.Add(GCommand.Delay(100));
                machine.Messages.Add(GCommand.G_EnablePump(false));
            }
            machine.Messages.Add(GCommand.G_SetZPosition(0));
            // Photograph the placed pad with the camera, not the tip.
            machine.Messages.Add(GCommand.G_FinishMoves());
            Position3D camera = GetPlaceCameraPosition();
            machine.Messages.Add(GCommand.G_SetPosition(camera.X, camera.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.LogSnapshot(Description, machine.downCamera));
            
        }

        public void LoadTemplateImage()
        {
            try
            {
                tMat = ImageFile.TryRead(TemplateFileName);
                if (tMat == null)
                {
                    TemplateImage = null;
                    return;
                }
                TemplateImage = BitmapSource.Create(tMat.Width, tMat.Height, 96, 96, PixelFormats.Bgr24, null, tMat.Data, (int)(tMat.Step() * tMat.Height), (int)tMat.Step());
            }
            catch (Exception ex)
            {
                Debug.WriteLine("No Template to load. " + ex.ToString());
            }
        }
    }
}
