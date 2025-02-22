using System;
using OpenCvSharp;
using System.ComponentModel;
using Newtonsoft.Json;
using System.IO;
using System.Diagnostics;

namespace Picky8.Models
{
    public class PartModel : INotifyPropertyChanged
    {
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
            get { return thickness; }
            set { thickness = value; OnPropertyChanged(nameof(Thickness)); }
        }

        private FeederModel assignedFeeder;
        public FeederModel AssignedFeeder
        {
            get { return assignedFeeder; }
            set { assignedFeeder = value; OnPropertyChanged(nameof(AssignedFeeder)); OnPropertyChanged(nameof(IsAssigned)); }
        }

        public bool IsAssigned => !(assignedFeeder == null);

        public Position3D Placement { get; set; }
        

        /* These are typically not editable, so they don't need UI notification */
        public string Designator { get; set; }
        public string Comment { get; set; }
        public string Layer { get; set; }
        public string Footprint { get; set; }

        /* Delete the items below */
        public CassetteModel Cassette { get; set; }
        public double CenterX { get; set; }
        public double CenterY { get; set; }
        public double Rotation { get; set; }


        [JsonIgnore]
        public Mat TemplateMat { get; set; }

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

        public void LoadTemplateImage()
        {
            try
            {
                TemplateMat = Cv2.ImRead(TemplateFileName, ImreadModes.Color);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("No Template to load. " + ex.ToString());
            }
        }
    }
}
