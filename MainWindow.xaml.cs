using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Picky8
{
    public partial class MainWindow : Window
    {

        public ObservableCollection<PartModel> Parts { get; set; }
        public MachineModel machine { get; set; }
        public SerialInterface serialInterface { get; set; }

        public MainWindow()
        {
            InitializeComponent();
            Parts = new ObservableCollection<PartModel>
            {
                new PartModel { Description = "RES 100K 0402", Designator = "R1", CenterX = 34.33, CenterY = 4.54 },
                new PartModel { Description = "RES 100K 0402", Designator = "R2", CenterX = 12.33, CenterY = 3.54 },
                new PartModel { Description = "RES 100K 0402", Designator = "R3", CenterX = 7.33, CenterY = 7.54 },
                new PartModel { Description = "CAP 0.1UF 0604", Designator = "C1", CenterX = 3.33, CenterY = 4.54 },
                new PartModel { Description = "IC OPAMP WSON8", Designator = "U1", CenterX = 3.33, CenterY = 4.54 }

            };

            // Get AppWindow and hide default title bar
            //var hWnd = WindowNative.GetWindowHandle(this);
            //var windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
            //AppWindow appWindow = AppWindow.GetFromWindowId(windowId);

            //appWindow.TitleBar.BackgroundColor = Color.FromArgb(255, 0x22, 0x22, 0x22);
            ///appWindow.TitleBar.ButtonInactiveBackgroundColor = Color.FromArgb(255, 0x22, 0x22, 0x22);
            //appWindow.TitleBar.InactiveBackgroundColor = Color.FromArgb(255, 0x22, 0x22, 0x22);
            //appWindow.TitleBar.ButtonHoverBackgroundColor = Color.FromArgb(255, 0x33, 0x33, 0x33);
            //appWindow.TitleBar.ButtonBackgroundColor = Color.FromArgb(255, 0x22, 0x22, 0x22);
            //appWindow.TitleBar.IconShowOptions = IconShowOptions.HideIconAndSystemMenu;

            Title = "Picky Picker";

            /* Start the serial port and machine */
            machine = MachineModel.Instance;
            serialInterface = new SerialInterface();

            /* Start the Camera */
            CameraView cameraView = new CameraView(machine.downCamera);
            //CameraGrid.Children.Add(cameraView);
        }

        private void PartList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedItem = (PartModel)((ListView)sender).SelectedItem;
            if (selectedItem != null)
            {
                // Do something with the selected item
                Console.WriteLine($"Selected Item: {selectedItem.Description}");

            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}