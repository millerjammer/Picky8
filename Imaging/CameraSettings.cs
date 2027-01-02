using OpenCvSharp;
using System;
using System.ComponentModel;
using System.Diagnostics;


namespace Picky8
{
    public class CameraSettings : INotifyPropertyChanged
    {
        private bool isManualFocus = false;
        public bool IsManualFocus
        {
            get { return isManualFocus; }
            set { isManualFocus = value; SetCameraFocus(); OnPropertyChanged(nameof(IsManualFocus)); }
        }

        private int focus = 393;
        public int Focus
        {
            get { return focus; }
            set { focus = value; SetCameraFocus(); OnPropertyChanged(nameof(Focus)); }
        }

        private int brightness = 0;
        public int Brightness
        {
            get { return brightness; }
            set { brightness = value; SetCameraBrightness(); OnPropertyChanged(nameof(Brightness)); }
        }

        private int contrast = 15;
        public int Contrast
        {
            get { return contrast; }
            set { contrast = value; SetCameraContrast(); OnPropertyChanged(nameof(Contrast)); }
        }

        private int binaryThreshold = 100;
        public int BinaryThreshold
        {
            get { return binaryThreshold; }
            set { binaryThreshold = value; OnPropertyChanged(nameof(BinaryThreshold)); }
        }

        private double templateMatchMinScore = 0.6;
        public double TemplateMatchMinScore
        {
            get { return templateMatchMinScore > 0 ? templateMatchMinScore : 0.6; }
            set { templateMatchMinScore = value; OnPropertyChanged(nameof(TemplateMatchMinScore)); }
        }

        private int templateThreshold = -190;
        public int TemplateThreshold
        {
            get { return templateThreshold; }
            set { templateThreshold = value; OnPropertyChanged(nameof(TemplateThreshold)); }
        }

        private int circleDetectorP1 = 100;
        public int CircleDetectorP1
        {
            get { return circleDetectorP1; }
            set { circleDetectorP1 = value; OnPropertyChanged(nameof(CircleDetectorP1)); }
        }

        private double circleDetectorP2 = 0.65;
        public double CircleDetectorP2
        {
            get { return circleDetectorP2; }
            set { circleDetectorP2 = value; OnPropertyChanged(nameof(CircleDetectorP2)); }
        }

        private CameraModel camera;
           

        public CameraSettings() 
        {
            
        }

        public void ApplySettings(CameraModel _camera)
        {
            camera = _camera;
            SetCameraFocus();
            SetCameraBrightness();
            SetCameraContrast();
        }

        private void SetCameraBrightness()
        {
            if (camera == null || camera.Capture == null)
                return;
            int value = (int)camera.Capture.Get(VideoCaptureProperties.Brightness);
            camera.Capture.Set(VideoCaptureProperties.Brightness, Brightness);
            Debug.WriteLine("Brightness " + value + " -> " + Brightness);
        }

        private void SetCameraContrast()
        {
            if (camera == null || camera.Capture == null)
                return;
            int value = (int)camera.Capture.Get(VideoCaptureProperties.Contrast);
            camera.Capture.Set(VideoCaptureProperties.Contrast, Contrast);
            Debug.WriteLine("Contrast " + value + " -> " + Contrast);
        }


        private void SetCameraFocus()
        {
            if(camera == null)
            {
                return;
            }
            if (IsManualFocus == true)
            {
                int value = (int)camera.Capture.Get(VideoCaptureProperties.Focus);
                camera.Capture.Set(VideoCaptureProperties.Focus, Focus);
                Debug.WriteLine("Manual Focus " + value + " -> " + Focus);
            }
            else
            {
                camera?.Capture?.Set(VideoCaptureProperties.AutoFocus, 1);
            }
        }

        public CameraSettings Clone() => (CameraSettings)this.MemberwiseClone();

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e));
        }
    }
}
