using System.Windows;


namespace Picky8.Dialogs
{
    public partial class ConfirmationDialog : Window
    {
        public ConfirmationDialog()
        {
            InitializeComponent();
            DataContextChanged += (_, _) =>
            {
                if (DataContext is ViewModels.DialogViewModel vm && !string.IsNullOrWhiteSpace(vm.Button2Text))
                    Button2.Visibility = Visibility.Visible;
                else
                    Button2.Visibility = Visibility.Collapsed;
            };
        }
    }
}
