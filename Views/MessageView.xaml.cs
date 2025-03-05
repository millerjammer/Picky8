using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Picky8.Views
{
    public partial class MessageView : UserControl
    {
        MessageViewModel messageVM { get; set; }

        public MessageView()
        {
            this.InitializeComponent();
            messageVM = new MessageViewModel();
            this.DataContext = messageVM;
        }

        private void MachineMessageLoadingRow(object sender, DataGridRowEventArgs e)
        {
            //Select the last added row and scroll the window
            messageVM.selectedMachineMessage = messageVM.Messages.Last();
        }

        private void MachineMessageSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MessageGrid.SelectedItem != null)
            {
                MessageGrid.ScrollIntoView(MessageGrid.SelectedItem);
            }
        }
    }
}
