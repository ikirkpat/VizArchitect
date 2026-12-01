using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Launching;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Edit → Code Editor…: picks the editor Open in Editor uses on this machine, one the app knows or
/// Other…, given by a command that says where the file goes. It only collects the pick; the view
/// model that opened it saves it after OK.
/// </summary>
public partial class CodeEditorDialogViewModel : RuleCheckedDialogViewModel
{
  private const string FilePlaceholder = "{file}";

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(IsCommandShown))]
  private KnownCodeEditor selectedEditor;

  [ObservableProperty]
  private string? command;

  /// <summary>
  /// Creates the dialog, showing the editor picked now, if any.
  /// </summary>
  /// <param name="current">The editor picked on this machine now, or null.</param>
  public CodeEditorDialogViewModel(CodeEditorDto? current)
  {
    Editors = KnownCodeEditors.All;
    selectedEditor = Editors.FirstOrDefault(editor => editor.Id == current?.EditorId) ?? Editors[0];
    command = current?.Command;
  }

  /// <summary>The dialog's title.</summary>
  public string Title => DialogText.CodeEditorTitle;

  /// <summary>The editors to pick from, Other… last.</summary>
  public IReadOnlyList<KnownCodeEditor> Editors { get; }

  /// <summary>Whether the command field is shown: only for Other….</summary>
  public bool IsCommandShown => SelectedEditor.Id == KnownCodeEditors.OtherId;

  /// <summary>The editor picked, once OK has been accepted; null before.</summary>
  public CodeEditorDto? Picked { get; private set; }

  /// <inheritdoc />
  /// <exception cref="DomainRuleException">Other… is picked with a command that has no {file}.</exception>
  protected override void Accept()
  {
    if (!IsCommandShown)
    {
      Picked = new CodeEditorDto(SelectedEditor.Id, null);
      return;
    }

    string typedCommand = (Command ?? string.Empty).Trim();
    if (!typedCommand.Contains(FilePlaceholder, StringComparison.Ordinal))
    {
      throw new DomainRuleException(DialogText.CodeEditorCommandNeedsFile);
    }

    Picked = new CodeEditorDto(KnownCodeEditors.OtherId, typedCommand);
  }
}
