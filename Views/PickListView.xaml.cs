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
using Picky8.Models;
using Picky8.ViewModels;

namespace Picky8.Views
{
    public partial class PickListView : UserControl
    {
        public PickListViewModel pickVM { get; set; }
        private bool updatingSelection;

        public PickListView(ProjectViewModel projectVM)
        {
            InitializeComponent();
            pickVM = new PickListViewModel();
            this.DataContext = pickVM;
            if (Resources["PickListCommandProxy"] is Picky8.Utilities.BindingProxy proxy)
                proxy.Data = pickVM;
            pickVM.machine.PropertyChanged += Machine_PropertyChanged;
        }

        private void PickListGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (updatingSelection)
                return;

            updatingSelection = true;
            try
            {
                pickVM.SelectedParts.Clear();
                foreach (object item in PickListGrid.SelectedItems)
                {
                    if (item is PartModel part)
                        pickVM.SelectedParts.Add(part);
                }
            }
            finally
            {
                updatingSelection = false;
            }
        }

        private void Machine_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(MachineModel.SelectedPickListPart))
                return;

            PartModel? part = pickVM.machine.SelectedPickListPart;
            if (part == null)
                return;

            Dispatcher.BeginInvoke(() =>
            {
                if (updatingSelection || ReferenceEquals(PickListGrid.SelectedItem, part))
                {
                    PickListGrid.ScrollIntoView(part);
                    return;
                }

                updatingSelection = true;
                try
                {
                    PickListGrid.SelectedItem = part;
                    PickListGrid.ScrollIntoView(part);
                }
                finally
                {
                    updatingSelection = false;
                }
            });
        }
    }
}
