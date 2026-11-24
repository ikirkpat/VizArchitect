using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog for an item's ID, name and description: a new system, the open system's details,
/// or a component. Closes with true when confirmed.
/// </summary>
public partial class ItemDetailsDialog : RuleCheckedDialog
{
  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public ItemDetailsDialog(ItemDetailsDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
