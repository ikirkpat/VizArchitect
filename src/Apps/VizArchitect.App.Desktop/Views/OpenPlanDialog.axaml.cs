using Avalonia.Controls;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog that picks a plan to open. Closes with true once a plan is picked.
/// </summary>
public partial class OpenPlanDialog : Window
{
  /// <summary>The plan list's name, for tests.</summary>
  public const string PlanListName = "PlanList";

  private readonly OpenPlanDialogViewModel viewModel;

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public OpenPlanDialog(OpenPlanDialogViewModel viewModel)
  {
    InitializeComponent();

    this.viewModel = viewModel;
    DataContext = viewModel;
  }

  private void OnOk(object? sender, RoutedEventArgs args)
  {
    if (!viewModel.Confirm())
    {
      return;
    }

    Close(true);
  }

  private void OnCancel(object? sender, RoutedEventArgs args) => Close(false);
}
