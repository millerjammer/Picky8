
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Controls;
using Picky8.Models;
using Picky8.ViewModels;
using Picky8.Views;
using Picky8;
using System.Windows;
using System.Diagnostics;
using System.Windows.Data;

namespace Picky8.Views
{
    
    public partial class ProjectView : UserControl
    {
        public ProjectViewModel projectVM { get; set; }
        private bool updatingSelection;
        //public PickListView pickListView { get; set; }
  
        
        public ProjectView()
        {
            
            InitializeComponent();

            projectVM = new ProjectViewModel();  
            this.DataContext = projectVM;
            if (Resources["ProjectCommandProxy"] is Picky8.Utilities.BindingProxy proxy)
                proxy.Data = projectVM;
                     
        }
               

        private void ProjectStatusItem_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is not StackPanel panel || panel.DataContext is not ProjectStatusItem item)
                return;

            int index = ProjectModel.Instance.ProjectStatus.IndexOf(item);
            if (index == 0 && Resources["BoardContextMenu"] is ContextMenu boardMenu)
                panel.ContextMenu = boardMenu;
            else if (index == 1 && Resources["PickListContextMenu"] is ContextMenu pickListMenu)
                panel.ContextMenu = pickListMenu;
        }

        private void TreeViewItem_Changed(object sender, RoutedPropertyChangedEventArgs<object> e)
        {  /* ----------------------------------------------
            * This is a Kluge - for some reason the context
            * menu command binding are null when the view loads
            * so this enforces a binding.  This also addresse
            * the fact that you can bind to treeview selected
            * item.
            * ---------------------------------------------*/

            if (updatingSelection)
                return;

            updatingSelection = true;
            try
            {
            if (DataContext is ProjectViewModel viewModel)
            {
                viewModel.SelectedItem = e.NewValue; // ✅ Correct usage
            }
            
            // Loop through all ContextMenu resources
            foreach (var resource in this.Resources.Values)
            {
                if (resource is ContextMenu menu)
                {
                    foreach (MenuItem menuItem in menu.Items)
                    {
                        // Get the current binding expression for the Command property
                        var bindingExpression = BindingOperations.GetBindingExpression(menuItem, MenuItem.CommandProperty);

                        if (bindingExpression != null)
                        {
                            // Debug to show current binding details
                            Debug.WriteLine($"Binding Path: {bindingExpression.ParentBinding.Path.Path}");
                            Debug.WriteLine($"Binding Source: {bindingExpression.ParentBinding.Source}");
                            Debug.WriteLine($"Binding Mode: {bindingExpression.ParentBinding.Mode}");

                            string input = bindingExpression.ParentBinding.Path.Path;
                            string result = input.Contains('.') ? input.Substring(input.IndexOf('.') + 1) : input;

                            // Now we bind the command correctly
                            var commandBinding = new Binding
                            {
                                Path = new PropertyPath(result),
                                Source = this.DataContext // The correct DataContext is the UserControl's DataContext (ProjectViewModel)
                            };

                            // Apply the binding to the Command property
                            BindingOperations.SetBinding(menuItem, MenuItem.CommandProperty, commandBinding);
                        }
                    }
                    // Invalidate the visual to trigger re-evaluation of bindings
                    menu.InvalidateVisual();
                }
            }
            }
            finally
            {
                updatingSelection = false;
            }
        }
    }
}
