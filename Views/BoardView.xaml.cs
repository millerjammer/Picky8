using Picky8.ViewModels;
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
    public partial class BoardView : UserControl
    {
        BoardViewModel boardViewModel { get; set; }
        
        public BoardView()
        {
            InitializeComponent();
            boardViewModel = new BoardViewModel();
            this.DataContext = boardViewModel;
        }

        private void Align1_SelectionChanged(object sender, SelectionChangedEventArgs e) { MarkUserSelection(sender, 1); }
        private void Align2_SelectionChanged(object sender, SelectionChangedEventArgs e) { MarkUserSelection(sender, 2); }
        private void Align3_SelectionChanged(object sender, SelectionChangedEventArgs e) { MarkUserSelection(sender, 3); }
        private void Align4_SelectionChanged(object sender, SelectionChangedEventArgs e) { MarkUserSelection(sender, 4); }

        private void MarkUserSelection(object sender, int slot)
        {
            if (sender is ComboBox combo && (combo.IsDropDownOpen || combo.IsKeyboardFocusWithin))
                boardViewModel.project.Board.MarkSlotUserSelected(slot);
        }
    }
}
