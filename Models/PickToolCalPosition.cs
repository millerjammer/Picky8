using Newtonsoft.Json;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Reflection.PortableExecutable;
using System.Windows.Media.Media3D;


namespace Picky8
{
    public class PickToolCalPosition : INotifyPropertyChanged
    {

        MachineModel machine = MachineModel.Instance;

        private Position3D tipPosition;  //In pixels and MM (for z only)
        public Position3D TipPosition
        {
            get { return tipPosition; }
            set { tipPosition = value; OnPropertyChanged(nameof(TipPosition)); }
        }

        private Position3D tipOffsetMM;  //In mm
        public Position3D TipOffsetMM
        {
            get { return tipOffsetMM; }
            set { tipOffsetMM = value; OnPropertyChanged(nameof(TipOffsetMM)); }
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

        private bool applyOffset;
        public bool ApplyOffset
        {
            get { return applyOffset; }
            set { applyOffset = value; OnPropertyChanged(nameof(ApplyOffset)); }
        }

        /* Tool ROI for template - captured at specific location */
        public OpenCvSharp.Rect toolROI { get; set; }
        
        public PickToolCalPosition()
        {
            tipOffsetMM = new Position3D();
            tipPosition = new Position3D();
        }
                         

        public void LoadToolOffsetTemplateImage()
        {
            try
            {
                Mat img = Cv2.ImRead(ToolTemplateFileName, ImreadModes.Color);
                if (TipPosition != null)
                    Cv2.Circle(img, (int)TipPosition.X, (int)TipPosition.Y, (int)TipPosition.Radius, Scalar.Red);
                ToolTemplateImage = BitmapSource.Create(img.Width, img.Height, 96, 96, PixelFormats.Bgr24, null, img.Data, (int)(img.Step() * img.Height), (int)img.Step());
            }
            catch (Exception ex)
            {
                Debug.WriteLine("No Template to load. " + ex.ToString());
            }

        }
              
        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e));
        }
    }
}

