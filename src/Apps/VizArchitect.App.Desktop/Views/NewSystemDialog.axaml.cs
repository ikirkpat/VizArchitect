using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// File → New system's dialog. Closes with true when confirmed.
/// </summary>
public partial class NewSystemDialog : RuleCheckedDialog
{
  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public NewSystemDialog(NewSystemDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
