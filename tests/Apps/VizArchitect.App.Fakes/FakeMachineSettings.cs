using VizArchitect.Core.Api;

namespace VizArchitect.App.Fakes;

/// <summary>
/// This machine's settings kept in memory for the app's tests. A test that needs a write to fail
/// says so with <see cref="FailNextWriteWith"/>.
/// </summary>
public sealed class FakeMachineSettings : IMachineSettings
{
  private Exception? nextWriteFailure;

  /// <summary>The code editor picked, or null.</summary>
  public CodeEditorDto? Editor { get; set; }

  /// <summary>Whether the hint about picking a code editor has been shown.</summary>
  public bool IsHintShown { get; set; }

  /// <summary>
  /// Makes the next write throw this exception, changing nothing.
  /// </summary>
  public void FailNextWriteWith(Exception exception) => nextWriteFailure = exception;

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
