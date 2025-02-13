


using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Wpf.Ui.Controls;

namespace Picky8
{
    public partial class MachineTab : UserControl
    {
        public MachineTabViewModel ViewModel { get; set; }

        private double[] distToAdvValue = { 0.1, 1.0, 10.0, 100.0 };

        private Window newWindow;
        private TabView newTabView;
        private TabView originalTabView;
        private TabViewItem newTabViewItem;

        public MachineTab()
        {
            ViewModel = new MachineTabViewModel();
            this.DataContext = ViewModel;
            this.InitializeComponent();

            /* Defaults */
            Btn2.IsChecked = true; ViewModel.distanceToAdvance = distToAdvValue[1];
            /* Dynamics TODO: set a property for z-limit so it's dynamic */
            ZSlider.IsDirectionReversed = true;
            ZSlider.Maximum = Constants.ZPROBE_LIMIT;
            ZSlider.Minimum = 0;
            
        }

        private void RSlider_MouseCaptureLost(object sender, RoutedEventArgs e)
        {
            var slider = sender as Slider;
            if (slider != null)
            {
                MachineModel machine = MachineModel.Instance;
                machine.Messages.Add(GCommand.G_SetRotation(slider.Value));
            }
        }

        private void ZSlider_MouseCaptureLost(object sender, RoutedEventArgs e)
        {
            var slider = sender as Slider;
            if (slider != null)
            {
                MachineModel machine = MachineModel.Instance;
                machine.Messages.Add(GCommand.G_ProbeZ(slider.Value));
            }
        }

        private void DistanceButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton clickedButton)
            {
                var buttons = new[] { Btn1, Btn2, Btn3, Btn4 };
                int index = Array.IndexOf(buttons, clickedButton); // Get the index of sender

                if (index >= 0)
                {
                    ViewModel.distanceToAdvance = distToAdvValue[index];
                    Console.WriteLine("dist: " + ViewModel.distanceToAdvance);

                    // Ensure only one button is active at a time
                    foreach (var btn in buttons)
                    {
                        btn.IsChecked = btn == clickedButton;
                    }
                }
            }
        }

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
           // var tabItem = this.FindParent<TabViewItem>();
           // var originalTabView = tabItem?.FindParent<TabView>();

            //if (tabItem == null || originalTabView == null) return;

            if (newWindow != null) return; // Prevent opening multiple windows

            newWindow = new MainWindow();
            newTabView = new TabView();
            newTabViewItem = new TabViewItem();

            // Remove tab from original TabView and add to new TabView
            // originalTabView.TabItems.Remove(tabItem);
            if (MachineRibbon.Parent is UIElement parent)
            {
                var parentPanel = parent as Panel;
                parentPanel?.Children.Remove(MachineRibbon);
            }

            newWindow.Content = newTabView;
            //newTabView.TabItems.Add(newTabViewItem);
            //newTabViewItem.Content = new MachineTab();


            //newWindow.Content = newTabView;
            //newWindow.Closed += (s, e) => CloseNewWindow(tabItem, originalTabView);
            newWindow.Activate();
        }
    }
}

