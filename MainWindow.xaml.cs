using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Diagnostics;
using Picky8.Models;
using Picky8.ViewModels;
using Picky8.Utilities;
using Picky8.Views;
using Picky8;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Wpf.Ui.Controls;

namespace Picky8
{
    public class TabItemViewModel
    {/*----------------------------------------------
      * This allows the View to change automatically
      * based on the selected Tab
      *----------------------------------------------*/

        public string TabTitle { get; set; }
        public UserControl Tab { get; set; }
        public UserControl View { get; set; }  
    }

    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        public MachineModel machine { get; set; }
        public SerialInterface serialInterface { get; set; }

        private string statusMessage = "No project file loaded";
        public string StatusMessage
        {
            get { return statusMessage; }
            set { statusMessage = value; OnPropertyChanged(nameof(StatusMessage)); }
        }
        
        /* Tabs and Views */
        private TabItemViewModel selectedTab;
        public TabItemViewModel SelectedTab
        {
            get { return selectedTab; }
            set { selectedTab = value; OnPropertyChanged(nameof(SelectedTab)); }
        }
        public ObservableCollection<TabItemViewModel> Tabs { get; set; }
        private TabItemViewModel detachedTabVM;

        /* Views */
        private ProjectView projectView;
        private PickToolView toolsView;
        private CalibrationView calView;
        private MessageView messageView;
        private SettingsView settingsView;

        /* Tabs */
        private ProjectTab projectTab;
        private MachineTab machineTab;
        private ToolsTab toolsTab;
        private PartsTab partsTab;
        private CalibrationTab calTab;
        private MessageTab messageTab;
        private SettingsTab settingsTab;
        private MultiCamView camerasView;


        private SecondaryWindow secondaryWindow;

        /* Customizable Title */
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
            UiThreadWatchdog.Start();
            ApplyAssemblyVersionTitle();
                        
            /* Start the serial port and machine */
            machine = MachineModel.Instance;
            serialInterface = new SerialInterface();
            machine.Serial = serialInterface;

            /* Create Views */
            projectTab = new ProjectTab();
            projectView = new ProjectView();
            calView = new CalibrationView();
            machineTab = new MachineTab();
            toolsTab = new ToolsTab();
            partsTab = new PartsTab();
            calTab = new CalibrationTab();
            messageTab = new MessageTab();
            camerasView = new MultiCamView();
            messageView = new MessageView();

            settingsView = new SettingsView(machine.Settings);
            settingsTab = new SettingsTab(settingsView.SettingsVM);


            Tabs = new ObservableCollection<TabItemViewModel>
            {
                new TabItemViewModel { TabTitle = "Project", Tab = projectTab, View = projectView },
                new TabItemViewModel { TabTitle = "Tools", Tab = toolsTab, View = projectView },
                new TabItemViewModel { TabTitle = "Parts", Tab = partsTab, View = projectView },
                new TabItemViewModel { TabTitle = "Machine", Tab = machineTab, View = camerasView},
                new TabItemViewModel { TabTitle = "Messages", Tab = messageTab, View = messageView },
                new TabItemViewModel { TabTitle = "Calibration", Tab = calTab, View = calView },
                new TabItemViewModel { TabTitle = "Settings", Tab = settingsTab, View = settingsView }
            };

            SelectedTab = Tabs.First();
            ProjectModel.Instance.PropertyChanged += Project_PropertyChanged;
            ProjectModel.Instance.Board.PropertyChanged += Board_PropertyChanged;
            RefreshProjectStatus();

        }

        public void RefreshProjectStatus()
        {
            StatusMessage = ProjectModel.Instance.GetStatusBarText();
        }

        private void Project_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ProjectModel.ProjectFileName) ||
                e.PropertyName == nameof(ProjectModel.PickListFileName) ||
                e.PropertyName == nameof(ProjectModel.Path) ||
                e.PropertyName == nameof(ProjectModel.Name) ||
                e.PropertyName == nameof(ProjectModel.Board))
            {
                if (e.PropertyName == nameof(ProjectModel.Board) && ProjectModel.Instance.Board != null)
                    ProjectModel.Instance.Board.PropertyChanged += Board_PropertyChanged;
                RefreshProjectStatus();
            }
        }

        private void Board_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(BoardModel.AlignmentSummary))
            {
                ProjectModel.Instance.UpdateBoardStatus();
                RefreshProjectStatus();
            }
        }
        private void ApplyAssemblyVersionTitle()
        {
            Version? version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            string display = version == null ? "Picky8" : string.Format("Picky8 v{0}.{1}.{2}", version.Major, version.Minor, version.Build);
            Title = display;
            AppTitleText.Text = display;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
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
            secondaryWindow?.Close();
            Close();
        }

        private bool lastProjectRestoreAttempted;

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var hWnd = new WindowInteropHelper(this).Handle;
            int style = GetWindowLong(hWnd, GWL_STYLE);
            SetWindowLong(hWnd, GWL_STYLE, style & ~WS_SYSMENU); // Remove Close button

            if (lastProjectRestoreAttempted)
                return;
            lastProjectRestoreAttempted = true;

            Debug.WriteLine("Startup restore: MainWindow Loaded fired.");
            if (ProjectTabViewModel.TryOpenLastProject(out string message))
            {
                RefreshProjectStatus();
                Debug.WriteLine("Startup restore succeeded: " + StatusMessage);
            }
            else if (!string.IsNullOrWhiteSpace(message))
            {
                StatusMessage = message;
                Debug.WriteLine("Startup restore failed: " + message);
            }
        }

        public void CloseSecondaryWindow()
        {
            //Re-enable the button
            var machineTabInstance = detachedTabVM.Tab as MachineTab;
            if (machineTabInstance != null)
            {
                machineTabInstance.newWindowButton.Visibility = Visibility.Visible;
            }
                       
            secondaryWindow.Close();
            Tabs.Insert(1, detachedTabVM);
            detachedTabVM = null;
            this.Activate(); 
        }

        public void OpenSecondaryWindow()
        {
            detachedTabVM =  Tabs.FirstOrDefault(t => t.TabTitle == "Machine");
            Tabs.Remove(detachedTabVM);
            
            // Create the secondary window
            secondaryWindow = new SecondaryWindow(this);
                    

            // Add the tab to the secondary window's TabControl
            TabItem machineTabItem = new TabItem();
            machineTabItem.Header = "Machine";
            machineTabItem.Content = machineTab;
            secondaryWindow.AddTab(machineTabItem);
            secondaryWindow.SecondaryLiveView.Children.Add(camerasView);

            // Show the secondary window
            secondaryWindow.Show();
        }
    }
}