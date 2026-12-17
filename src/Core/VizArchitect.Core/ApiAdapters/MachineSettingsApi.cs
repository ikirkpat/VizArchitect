using VizArchitect.Core.Api;
using VizArchitect.Core.Settings;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// <see cref="IMachineSettings"/> over Core's <see cref="ICodeEditorSettings"/>. Core only keeps the
/// picked editor and change list view mode as data; the app decides what they mean.
/// </summary>
public sealed class MachineSettingsApi : IMachineSettings
{
  private readonly ICodeEditorSettings codeEditorSettings;

  /// <summary>
  /// Wraps this machine's code editor settings.
  /// </summary>
  /// <param name="codeEditorSettings">Where the picked code editor is kept.</param>
  public MachineSettingsApi(ICodeEditorSettings codeEditorSettings)
  {
    this.codeEditorSettings = codeEditorSettings;
  }

  /// <inheritdoc />
  public async Task<CodeEditorDto?> CodeEditor()
  {
    CodeEditorChoice? editor = await codeEditorSettings.Get();
    if (editor is null)
    {
      return null;
    }

    return new CodeEditorDto(editor.EditorId, editor.Command);
  }

  /// <inheritdoc />
  public Task SetCodeEditor(CodeEditorDto editor)
  {
    CodeEditorChoice choice = new CodeEditorChoice(editor.EditorId, editor.Command);
    return codeEditorSettings.Set(choice);
  }

  /// <inheritdoc />
  public Task<bool> HasShownEditorHint() => codeEditorSettings.HasShownHint();

  /// <inheritdoc />
  public Task MarkEditorHintShown() => codeEditorSettings.MarkHintShown();

  /// <inheritdoc />
  public Task<ChangeListViewMode?> ChangeListViewMode() => codeEditorSettings.ChangeListViewMode();

  /// <inheritdoc />
  public Task SetChangeListViewMode(ChangeListViewMode mode) => codeEditorSettings.SetChangeListViewMode(mode);
}
