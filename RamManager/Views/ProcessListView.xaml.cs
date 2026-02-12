using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using RamManager.ViewModels;

namespace RamManager.Views;

public partial class ProcessListView : UserControl
{
    public ProcessListView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Handles the "Set" priority button click — gets the combo box selection
    /// and forwards it to the ViewModel command.
    /// </summary>
    private void OnSetPriorityClick(object sender, RoutedEventArgs e)
    {
        if (PriorityCombo.SelectedItem is ProcessPriorityClass priority &&
            DataContext is ProcessListViewModel vm)
        {
            vm.SetPriorityCommand.Execute(priority);
        }
    }
}
