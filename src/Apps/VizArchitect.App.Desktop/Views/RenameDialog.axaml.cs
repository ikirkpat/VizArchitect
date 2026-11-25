using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog that renames a component or a build unit: its ID and name. Closes with true when
/// confirmed.
/// </summary>
public partial class RenameDialog : RuleCheckedDialog
{
  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public RenameDialog(RenameDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
