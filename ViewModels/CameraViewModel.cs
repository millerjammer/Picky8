using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Input;
using System.Diagnostics;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows;

namespace Picky8.ViewModels
{

    public class CameraViewModel : INotifyPropertyChanged
    {
        public MachineModel machine { get; set; }
        public CameraModel camera { get; set; }

        public List<VisualizationStyle> VisualizationView { get; set; }
        public List<ImageProcessingStyle> ImageProcessingView { get; set; }

        private VisualizationStyle selectedVisualizationViewItem;
        public VisualizationStyle SelectedVisualizationViewItem
        {
            get { return selectedVisualizationViewItem; }
            set { selectedVisualizationViewItem = value; camera.selectedViewMat = selectedVisualizationViewItem.viewMat; OnPropertyChanged(nameof(SelectedVisualizationViewItem)); } //Notify listeners
        }

        private ImageProcessingStyle selectedImageProcessingItem;
        public ImageProcessingStyle SelectedImageProcessingItem
        {
            get { return selectedImageProcessingItem; }
            set { selectedImageProcessingItem = value; OnPropertyChanged(nameof(SelectedImageProcessingItem)); } //Notify listeners
        }

        private Visibility showCircleP1Control = Visibility.Collapsed;
        public Visibility ShowCircleP1Control
        {
            get { return showCircleP1Control; }
            set { showCircleP1Control = value; OnPropertyChanged(nameof(ShowCircleP1Control)); }
        }

        private Visibility showCircleP2Control = Visibility.Collapsed;
        public Visibility ShowCircleP2Control
        {
            get { return showCircleP2Control; }
            set { showCircleP2Control = value; OnPropertyChanged(nameof(ShowCircleP2Control)); }
        }

        private Visibility showBrightnessControl = Visibility.Collapsed;
        public Visibility ShowBrightnessControl
        {
            get { return showBrightnessControl; }
            set { showBrightnessControl = value; OnPropertyChanged(nameof(ShowBrightnessControl)); }
        }

        private Visibility showContrastControl = Visibility.Collapsed;
        public Visibility ShowContrastControl
        {
            get { return showContrastControl; }
            set { showContrastControl = value; OnPropertyChanged(nameof(ShowContrastControl)); }
        }

        private Visibility showFocusControl = Visibility.Collapsed;
        public Visibility ShowFocusControl
        {
            get { return showFocusControl; }
            set { showFocusControl = value; OnPropertyChanged(nameof(ShowFocusControl)); }
        }

        public CameraViewModel(Image iFrame, CameraModel iCamera)
        {
            /************************************************************
             * This class adds the 'what' is being displayed in the frame 
             * 
             *************************************************************/

            camera = iCamera;
            camera.FrameImage = iFrame;
            machine = MachineModel.Instance;
            
            /* Listen for SelectedCassette to change, then we can listen for SelectedFeeder */
            /* This should also fire when the camera image changes since camera is property of machine? */
            /* We use this to know what Part we're looking for */
            machine.PropertyChanged += OnMachinePropertyChanged;
            
            VisualizationView = new List<VisualizationStyle>
            {
                new VisualizationStyle("Normal", camera.ColorImage),
                new VisualizationStyle("Grayscale", camera.GrayImage),
                new VisualizationStyle("Threshold", camera.ThresImage),
                new VisualizationStyle("Edge Image", camera.EdgeImage),
                new VisualizationStyle("Dilated Image", camera.DilatedImage),
                new VisualizationStyle("QR Detection", camera.QRDetectImage),
                new VisualizationStyle("ROI Match", camera.MatchImage),
                new VisualizationStyle("ROI Threshold", camera.MatchThresholdImage),
            };
            SelectedVisualizationViewItem = VisualizationView.FirstOrDefault();

            ImageProcessingView = new List<ImageProcessingStyle>
            {
                new ImageProcessingStyle("Normal"),
                new ImageProcessingStyle("ToolTipUpper"),
                new ImageProcessingStyle("QR Code"),
            };
            SelectedImageProcessingItem = ImageProcessingView.FirstOrDefault();
        }

        /* Default Send Notification boilerplate - properties that notify use OnPropertyChanged */
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private void OnMachinePropertyChanged(object sender, PropertyChangedEventArgs e)
        {
           // OnPropertyChanged(nameof(PartInViewIconColor));
            if (machine?.SelectedCassette?.SelectedFeeder?.Part != null)
            {
                machine.downCamera.PartToFind = machine.SelectedCassette.SelectedFeeder.Part;
            }
        }
        public ICommand ButtonFocusLeftCommand { get { return new RelayCommand(ButtonFocusLeft); } }
        private void ButtonFocusLeft()
        {
            if (camera.Settings.Focus > 0)
                camera.Settings.Focus--;
        }

        public ICommand ButtonFocusRightCommand { get { return new RelayCommand(ButtonFocusRight); } }
        private void ButtonFocusRight()
        {
            if (camera.Settings.Focus < 600)
                camera.Settings.Focus++;
        }

        public ICommand ButtonTemplateLeftCommand { get { return new RelayCommand(ButtonTemplateLeft); } }
        private void ButtonTemplateLeft()
        {
            if (camera.Settings.TemplateThreshold > -255)
                camera.Settings.TemplateThreshold--;
        }

        public ICommand ButtonTemplateRightCommand { get { return new RelayCommand(ButtonTemplateRight); } }
        private void ButtonTemplateRight()
        {
            if (camera.Settings.TemplateThreshold < 0)
                camera.Settings.TemplateThreshold++;
        }

        public ICommand ButtonBinaryLeftCommand { get { return new RelayCommand(ButtonBinaryLeft); } }
        private void ButtonBinaryLeft()
        {
            if (camera.Settings.BinaryThreshold > 0)
                camera.Settings.BinaryThreshold--;
        }

        public ICommand ButtonBinaryRightCommand { get { return new RelayCommand(ButtonBinaryRight); } }
        private void ButtonBinaryRight()
        {
            if (camera.Settings.BinaryThreshold < 255)
                camera.Settings.BinaryThreshold++;
        }

        public ICommand ButtonParam1LeftCommand { get { return new RelayCommand(ButtonParam1Left); } }
        private void ButtonParam1Left()
        {
            if (camera.Settings.CircleDetectorP1 > 1)
                camera.Settings.CircleDetectorP1--;
        }

        public ICommand ButtonParam1RightCommand { get { return new RelayCommand(ButtonParam1Right); } }
        private void ButtonParam1Right()
        {
            if (camera.Settings.CircleDetectorP1 < 200)
                camera.Settings.CircleDetectorP1++;
        }

        public ICommand ButtonParam2LeftCommand { get { return new RelayCommand(ButtonParam2Left); } }
        private void ButtonParam2Left()
        {
            if (camera.Settings.CircleDetectorP2 > .2)
                camera.Settings.CircleDetectorP2 -= 0.05;
        }

        public ICommand ButtonParam2RightCommand { get { return new RelayCommand(ButtonParam2Right); } }
        private void ButtonParam2Right()
        {
            if (camera.Settings.CircleDetectorP2 < 1)
                camera.Settings.CircleDetectorP2 += 0.05;
        }

        public ICommand ButtonBrightnessLeftCommand { get { return new RelayCommand(ButtonBrightnessLeft); } }
        private void ButtonBrightnessLeft()
        {
            if (camera.Settings.Brightness > -250)
                camera.Settings.Brightness -= 5;
        }

        public ICommand ButtonBrightnessRightCommand { get { return new RelayCommand(ButtonBrightnessRight); } }
        private void ButtonBrightnessRight()
        {
            if (camera.Settings.Brightness < 250)
                camera.Settings.Brightness += 5;
        }

        public ICommand ButtonContrastLeftCommand { get { return new RelayCommand(ButtonContrastLeft); } }
        private void ButtonContrastLeft()
        {
            if (camera.Settings.Contrast > 5)
                camera.Settings.Contrast -= 5;
        }

        public ICommand ButtonContrastRightCommand { get { return new RelayCommand(ButtonContrastRight); } }
        private void ButtonContrastRight()
        {
            if (camera.Settings.Contrast < 25)
                camera.Settings.Contrast += 5;
        }

        public ICommand SetCircleDetectorCommand { get { return new RelayCommand(SetCircleDetector); } }
        private void SetCircleDetector()
        {
           //machine.SaveSettings();
        }
    }
}
