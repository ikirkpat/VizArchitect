using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog that asks which system to open a plan file with. Closes with true once a system is
/// chosen.
/// </summary>
public partial class PlanSystemDialog : Window
{
  /// <summary>The name of the line with the path of the plan's system, for tests.</summary>
  public const string SystemPathTextName = "SystemPathText";

  /// <summary>The Use {open system} button's name, for tests.</summary>
  public const string UseOpenSystemButtonName = "UseOpenSystemButton";

  /// <summary>The Open with This System button's name, for tests.</summary>
  public const string UsePlansSystemButtonName = "UsePlansSystemButton";

  /// <summary>The Choose Another System… button's name, for tests.</summary>
  public const string ChooseAnotherButtonName = "ChooseAnotherButton";

  private readonly PlanSystemDialogViewModel viewModel;

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public PlanSystemDialog(PlanSystemDialogViewModel viewModel)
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

  // A chosen system is the answer, so the dialog closes.
  private void OnViewModelChanged(object? sender, PropertyChangedEventArgs args)
  {
    bool isSystemChosen = args.PropertyName == nameof(PlanSystemDialogViewModel.Chosen) && viewModel.Chosen is not null;
    bool isOpenSystemChosen = args.PropertyName == nameof(PlanSystemDialogViewModel.IsOpenSystemChosen) && viewModel.IsOpenSystemChosen;
    if (!isSystemChosen && !isOpenSystemChosen)
    {
      return;
    }

    Close(true);
  }

  private void OnCancel(object? sender, RoutedEventArgs args) => Close(false);
}
