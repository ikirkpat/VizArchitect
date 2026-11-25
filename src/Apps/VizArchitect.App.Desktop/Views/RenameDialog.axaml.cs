using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog that renames a component: its ID and name. Closes with true when confirmed.
/// </summary>
public partial class RenameDialog : RuleCheckedDialog
{
  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public RenameDialog(RenameComponentDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
