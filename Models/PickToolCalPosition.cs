using Newtonsoft.Json;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Runtime.Serialization;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Reflection.PortableExecutable;
using System.Windows.Media.Media3D;
using Picky8.Utilities;
using System.Windows.Controls;


namespace Picky8
{
    public class PickToolCalPosition : INotifyPropertyChanged
    {

        MachineModel machine = MachineModel.Instance;

        private List<Position3D> tipPoints;  //In pixels 
        public List<Position3D> TipPoints
        {
            get { return tipPoints; }
            set { tipPoints = value; OnPropertyChanged(nameof(TipPoints)); }
        }
               
        private CameraSettings imageSettings;
        public CameraSettings ImageSettings
        {
            get { return imageSettings; }
            set { imageSettings = value; OnPropertyChanged(nameof(ImageSettings)); }
        }

        [JsonIgnore]
        private BitmapSource toolTemplateImage;
        [JsonIgnore]
        public BitmapSource ToolTemplateImage
        {
           get { return toolTemplateImage; }
           set { toolTemplateImage = value; OnPropertyChanged(nameof(ToolTemplateImage)); }
        }

        private string toolTemplateFileName;
        public string ToolTemplateFileName
        {
            get { return toolTemplateFileName; }
            set { toolTemplateFileName = value; OnPropertyChanged(nameof(ToolTemplateFileName)); }
        }

        [JsonIgnore]
        private BitmapSource toolCalImage;
        [JsonIgnore]
        public BitmapSource ToolCalImage
        {
            get { return toolCalImage; }
            set { toolCalImage = value; OnPropertyChanged(nameof(ToolCalImage)); OnPropertyChanged(nameof(CalCircle)); }
        }

        private string toolCalFileName;
        public string ToolCalFileName
        {
            get { return toolCalFileName; }
            set { toolCalFileName = value; OnPropertyChanged(nameof(ToolCalFileName)); }
        }

        private Position3D calCircle = new Position3D();
        public Position3D CalCircle
        {
            get { return calCircle; }
            set { calCircle = value; OnPropertyChanged(nameof(CalCircle)); }
        }

        /* Tool ROI for template - captured at specific location */
        public OpenCvSharp.Rect toolROI { get; set; }
        
        public PickToolCalPosition()
        {
            tipPoints = new List<Position3D>();
            calCircle = new Position3D();
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            if (tipPoints == null)
                tipPoints = new List<Position3D>();
            if (calCircle == null)
                calCircle = new Position3D();
        }                 

        public void LoadToolOffsetTemplateImage()
        {
            try
            {
                Mat img = Cv2.ImRead(ToolTemplateFileName, ImreadModes.Color);
                ToolTemplateImage = BitmapSource.Create(img.Width, img.Height, 96, 96, PixelFormats.Bgr24, null, img.Data, (int)(img.Step() * img.Height), (int)img.Step());
            }
            catch (Exception ex)
            {
                Debug.WriteLine("No Template to load. " + ex.ToString());
            }

        }

        public void LoadToolCalImage()
        {
            try
            {
                Mat img = Cv2.ImRead(ToolCalFileName, ImreadModes.Color);
                ToolCalImage = BitmapSource.Create(img.Width, img.Height, 96, 96, PixelFormats.Bgr24, null, img.Data, (int)(img.Step() * img.Height), (int)img.Step());
            }
            catch (Exception ex)
            {
                Debug.WriteLine("No Tool Cal to load. " + ex.ToString());
            }

        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e));
        }
    }
}

