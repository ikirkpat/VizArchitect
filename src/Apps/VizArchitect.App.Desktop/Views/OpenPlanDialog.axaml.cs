using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog that picks a plan to open, from the list or with Browse…. Closes with true once a
/// plan or a plan file is picked.
/// </summary>
public partial class OpenPlanDialog : Window
{
  /// <summary>The plan list's name, for tests.</summary>
  public const string PlanListName = "PlanList";

  /// <summary>The Browse… button's name, for tests.</summary>
  public const string BrowseButtonName = "BrowseButton";

  private readonly OpenPlanDialogViewModel viewModel;

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public OpenPlanDialog(OpenPlanDialogViewModel viewModel)
  {
    InitializeComponent();

    this.viewModel = viewModel;
    DataContext = viewModel;
    viewModel.PropertyChanged += OnViewModelChanged;
  }

  /// <inheritdoc />
  protected override void OnClosed(EventArgs args)
  {
    viewModel.PropertyChanged -= OnViewModelChanged;
    base.OnClosed(args);
  }

  // A plan file picked with Browse… is the answer, so the dialog closes.
  private void OnViewModelChanged(object? sender, PropertyChangedEventArgs args)
  {
    if (args.PropertyName != nameof(OpenPlanDialogViewModel.PickedFile) || viewModel.PickedFile is null)
    {
      return;
    }

    Close(true);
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
