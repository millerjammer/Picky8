
using System.Diagnostics;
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
                    Debug.WriteLine("dist: " + ViewModel.distanceToAdvance);

                    // Ensure only one button is active at a time
                    foreach (var btn in buttons)
                    {
                        btn.IsChecked = btn == clickedButton;
                    }
                }
            }
        }

        private void ExportMachineViewButton_Click(object sender, RoutedEventArgs e)
        {
            var parentWindow = Window.GetWindow(this) as MainWindow;
            newWindowButton.Visibility = Visibility.Hidden;
            parentWindow?.MoveTabToSecondaryWindow();
        }
    }
}

