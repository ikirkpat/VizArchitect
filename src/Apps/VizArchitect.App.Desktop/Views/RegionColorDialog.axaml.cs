using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog for only a region's color. Closes with true when confirmed.
/// </summary>
public partial class RegionColorDialog : RuleCheckedDialog
{
  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public RegionColorDialog(RegionColorDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
