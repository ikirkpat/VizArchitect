using VizArchitect.Core.Api;

namespace VizArchitect.App.Fakes;

/// <summary>
/// This machine's settings kept in memory for the app's tests. A test that needs a read or write to
/// fail says so with <see cref="FailNextReadWith"/> or <see cref="FailNextWriteWith"/>.
/// </summary>
public sealed class FakeMachineSettings : IMachineSettings
{
  private Exception? nextWriteFailure;
  private Exception? nextReadFailure;

  /// <summary>The code editor picked, or null.</summary>
  public CodeEditorDto? Editor { get; set; }

  /// <summary>Whether the hint about picking a code editor has been shown.</summary>
  public bool IsHintShown { get; set; }

  /// <summary>The change list view mode picked, or null.</summary>
  public ChangeListViewMode? Mode { get; set; }

  /// <summary>
  /// Makes the next write throw this exception, changing nothing.
  /// </summary>
  public void FailNextWriteWith(Exception exception) => nextWriteFailure = exception;

  /// <summary>
  /// Makes the next read of the change list view mode or the code artifacts folders throw this
  /// exception.
  /// </summary>
  public void FailNextReadWith(Exception exception) => nextReadFailure = exception;

  /// <inheritdoc />
  public Task<CodeEditorDto?> CodeEditor() => Task.FromResult(Editor);

  /// <inheritdoc />
  public Task SetCodeEditor(CodeEditorDto editor)
  {
    ThrowIfWriteFails();
    Editor = editor;
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task<bool> HasShownEditorHint() => Task.FromResult(IsHintShown);

  /// <inheritdoc />
  public Task MarkEditorHintShown()
  {
    ThrowIfWriteFails();
    IsHintShown = true;
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task<ChangeListViewMode?> ChangeListViewMode()
  {
    ThrowIfReadFails();
    return Task.FromResult(Mode);
  }

  /// <inheritdoc />
  public Task SetChangeListViewMode(ChangeListViewMode mode)
  {
    ThrowIfWriteFails();
    Mode = mode;
    return Task.CompletedTask;
  }

  /// <summary>
  /// This machine's code artifacts folders; a delete takes one off.
  /// </summary>
  public List<CodeArtifactsFolderDto> CodeArtifactsFolderEntries { get; } = new List<CodeArtifactsFolderDto>();

  /// <summary>
  /// The system file of each delete of code artifacts, in order.
  /// </summary>
  public List<string> DeletedCodeArtifacts { get; } = new List<string>();

  /// <inheritdoc />
  public Task<IReadOnlyList<CodeArtifactsFolderDto>> CodeArtifactsFolders()
  {
    ThrowIfReadFails();
    IReadOnlyList<CodeArtifactsFolderDto> entries = CodeArtifactsFolderEntries.ToList();
    return Task.FromResult(entries);
  }

  /// <inheritdoc />
  public Task DeleteCodeArtifacts(string systemFile)
  {
    ThrowIfWriteFails();
    DeletedCodeArtifacts.Add(systemFile);
    CodeArtifactsFolderEntries.RemoveAll(entry => entry.SystemFile == systemFile);
    return Task.CompletedTask;
  }

  private void ThrowIfReadFails()
  {
    Exception? failure = nextReadFailure;
    if (failure is null)
    {
      return;
    }

    nextReadFailure = null;
    throw failure;
  }

  private void ThrowIfWriteFails()
  {
    Exception? failure = nextWriteFailure;
    if (failure is null)
    {
      return;
    }

    nextWriteFailure = null;
    throw failure;
  }
}
