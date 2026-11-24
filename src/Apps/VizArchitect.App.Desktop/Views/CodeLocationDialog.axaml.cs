using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog that sets the system's code location. Closes with true when confirmed.
/// </summary>
public partial class CodeLocationDialog : RuleCheckedDialog
{
  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public CodeLocationDialog(CodeLocationDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
