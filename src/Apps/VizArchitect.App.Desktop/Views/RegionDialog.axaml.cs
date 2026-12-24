using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog for a region's ID, name, description, shape and color. Closes with true when confirmed.
/// </summary>
public partial class RegionDialog : RuleCheckedDialog
{
  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public RegionDialog(RegionDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
