using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Edit → Code Editor…: the dialog that picks the editor Open in Editor uses on this machine.
/// Closes with true when confirmed.
/// </summary>
public partial class CodeEditorDialog : RuleCheckedDialog
{
  /// <summary>The name of the editor picker.</summary>
  public const string EditorPickerName = "EditorPicker";

  /// <summary>The name of the command field, shown for Other….</summary>
  public const string CommandBoxName = "CommandBox";

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public CodeEditorDialog(CodeEditorDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
