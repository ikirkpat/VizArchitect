using VizArchitect.App.Desktop.Launching;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Tests.Fakes;

/// <summary>
/// Records each file the app asks to open instead of starting an editor. A test that needs the
/// editor not to start says so with <see cref="FailNextWith"/>.
/// </summary>
public sealed class ScriptedCodeEditorLauncher : ICodeEditorLauncher
{
  private readonly List<OpenedCode> opened = new List<OpenedCode>();
  private string? nextFailure;

  /// <summary>Every open asked for, in order.</summary>
  public IReadOnlyList<OpenedCode> Opened => opened;

  /// <summary>Makes the next open throw an <see cref="IOException"/> with this message.</summary>
  public void FailNextWith(string message) => nextFailure = message;

  /// <inheritdoc />
  public Task Open(CodeSpotDto spot, CodeEditorDto? editor)
  {
    string? failure = nextFailure;
    if (failure is not null)
    {
      nextFailure = null;
      throw new IOException(failure);
    }

    opened.Add(new OpenedCode(spot, editor));
    return Task.CompletedTask;
  }
}

/// <summary>
/// One open the app asked for.
/// </summary>
/// <param name="Spot">Where the code is.</param>
/// <param name="Editor">The editor asked for, or null for the default app.</param>
public sealed record OpenedCode(CodeSpotDto Spot, CodeEditorDto? Editor);
