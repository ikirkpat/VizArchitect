using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// <see cref="IMachineSettings"/> over Core's <see cref="ICodeEditorSettings"/> and this machine's
/// code artifacts folders. Core only keeps the picked editor and change list view mode as data; the
/// app decides what they mean.
/// </summary>
public sealed class MachineSettingsApi : IMachineSettings
{
  private readonly ICodeEditorSettings codeEditorSettings;
  private readonly MachineCodeArtifacts codeArtifacts;

  /// <summary>
  /// Wraps this machine's settings.
  /// </summary>
  /// <param name="codeEditorSettings">Where the picked code editor is kept.</param>
  /// <param name="codeArtifacts">This machine's code artifacts folders.</param>
  public MachineSettingsApi(ICodeEditorSettings codeEditorSettings, MachineCodeArtifacts codeArtifacts)
  {
    this.codeEditorSettings = codeEditorSettings;
    this.codeArtifacts = codeArtifacts;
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

  /// <inheritdoc />
  public async Task<IReadOnlyList<CodeArtifactsFolderDto>> CodeArtifactsFolders()
  {
    IReadOnlyList<MachineCodeArtifactsEntry> entries = await Task.Run(codeArtifacts.All);
    return entries
      .Select(entry => new CodeArtifactsFolderDto(entry.SystemFile, entry.Folder, entry.SizeBytes, entry.SystemFileFound))
      .ToList();
  }

  /// <inheritdoc />
  public Task DeleteCodeArtifacts(string systemFile) => Task.Run(() => codeArtifacts.Delete(systemFile));
}
