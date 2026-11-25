using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Edit Code: the dialog that changes where a build unit's code is. Closes with true when
/// confirmed.
/// </summary>
public partial class CodePathDialog : RuleCheckedDialog
{
  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public CodePathDialog(CodePathDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
