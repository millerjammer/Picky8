using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Diagnostics;
using Picky8.Views;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using Picky8.ViewModels;

namespace Picky8
{
    public partial class MainWindow : Window
    {

        public ObservableCollection<PartModel> Parts { get; set; }
        public MachineModel machine { get; set; }
        public SerialInterface serialInterface { get; set; }

        private CameraView cameraView;
        private TabItem tabToMove;
        private TabItem imageTabItem;
        private SecondaryWindow secondaryWindow;
        private ImageTab imageTab;
        
        private const int GWL_STYLE = -16;
        private const int WS_SYSMENU = 0x00080000; // System Menu (Close Button)

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        public MainWindow()
        {
            InitializeComponent();
            this.DataContext = this;
            Parts = new ObservableCollection<PartModel>
            {
                new PartModel { Description = "RES 100K 0402", Designator = "R1", CenterX = 34.33, CenterY = 4.54 },
                new PartModel { Description = "RES 100K 0402", Designator = "R2", CenterX = 12.33, CenterY = 3.54 },
                new PartModel { Description = "RES 100K 0402", Designator = "R3", CenterX = 7.33, CenterY = 7.54 },
                new PartModel { Description = "CAP 0.1UF 0604", Designator = "C1", CenterX = 3.33, CenterY = 4.54 },
                new PartModel { Description = "IC OPAMP WSON8", Designator = "U1", CenterX = 3.33, CenterY = 4.54 }

            };
            
            /* Start the serial port and machine */
            machine = MachineModel.Instance;
            serialInterface = new SerialInterface();

            /* Start the Camera */
            cameraView = new CameraView(machine.downCamera);
            MainLiveView.Children.Add(cameraView);
        }

        private void PartList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedItem = (PartModel)((ListView)sender).SelectedItem;
            if (selectedItem != null)
            {
                // Do something with the selected item
                Debug.WriteLine($"Selected Item: {selectedItem.Description}");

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
            secondaryWindow.Close();
            Close();
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var hWnd = new WindowInteropHelper(this).Handle;
            int style = GetWindowLong(hWnd, GWL_STYLE);
            SetWindowLong(hWnd, GWL_STYLE, style & ~WS_SYSMENU); // Remove Close button
        }

        public void CloseSecondaryWindow()
        {
            // Reverse the move
            secondaryWindow.SecondaryTabControl.Items.Remove(tabToMove);
            secondaryWindow.SecondaryLiveView.Children.Remove(cameraView);

            // Remove the Image tab
            secondaryWindow.SecondaryTabControl.Items.Remove(imageTabItem);
            
            //Re-enable the button
            var machineTabInstance = machineTab.Content as MachineTab;
            if (machineTabInstance != null)
            {
                machineTabInstance.newWindowButton.Visibility = Visibility.Visible;
            }

            MainTabControl.Items.Add(tabToMove);
            MainLiveView.Children.Add(cameraView);
            secondaryWindow.Close();
            this.Activate(); //
        }

        public void MoveTabToSecondaryWindow()
        {
            // Remove machineTab from the current TabControl
            tabToMove = machineTab;
            MainTabControl.Items.Remove(tabToMove);
            MainLiveView.Children.Remove(cameraView);

            // Create the secondary window
            secondaryWindow = new SecondaryWindow(this);

            // Create an Image tab
            imageTab = new ImageTab(cameraView.cameraVM);
            imageTabItem = new TabItem();
            imageTabItem.Header = "Imager";
            imageTabItem.Content = imageTab;
            secondaryWindow.AddTab(imageTabItem);

            // Add the tab to the secondary window's TabControl
            secondaryWindow.AddTab(tabToMove);
            secondaryWindow.SecondaryLiveView.Children.Add(cameraView);

            // Show the secondary window
            secondaryWindow.Show();
        }
    }
}