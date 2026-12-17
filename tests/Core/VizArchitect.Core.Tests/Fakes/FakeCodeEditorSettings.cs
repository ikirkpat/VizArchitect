using VizArchitect.Core.Api;
using VizArchitect.Core.Settings;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Keeps this machine's code editor settings in memory.
/// </summary>
public sealed class FakeCodeEditorSettings : ICodeEditorSettings
{
  /// <summary>The editor picked, or null.</summary>
  public CodeEditorChoice? Editor { get; set; }

  /// <summary>Whether the hint has been shown.</summary>
  public bool IsHintShown { get; set; }

  /// <summary>The change list view mode picked, or null.</summary>
  public ChangeListViewMode? Mode { get; set; }

  /// <inheritdoc />
  public Task<CodeEditorChoice?> Get() => Task.FromResult(Editor);

  /// <inheritdoc />
  public Task Set(CodeEditorChoice editor)
  {
    Editor = editor;
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task<bool> HasShownHint() => Task.FromResult(IsHintShown);

  /// <inheritdoc />
  public Task MarkHintShown()
  {
    IsHintShown = true;
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task<ChangeListViewMode?> ChangeListViewMode() => Task.FromResult(Mode);

  /// <inheritdoc />
  public Task SetChangeListViewMode(ChangeListViewMode mode)
  {
    Mode = mode;
    return Task.CompletedTask;
  }
}
