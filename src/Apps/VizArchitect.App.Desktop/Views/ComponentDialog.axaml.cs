using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog that adds or edits a component. Closes with true when confirmed.
/// </summary>
public partial class ComponentDialog : RuleCheckedDialog
{
  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public ComponentDialog(ComponentDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
