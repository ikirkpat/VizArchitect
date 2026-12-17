using VizArchitect.Core.Api;

namespace VizArchitect.Core.Settings;

/// <summary>
/// This machine's code editor settings, and the desktop's change list view mode, kept outside every
/// system folder.
/// </summary>
public interface ICodeEditorSettings
{
  /// <summary>
  /// The code editor picked on this machine, or null if none has been.
  /// </summary>
  Task<CodeEditorChoice?> Get();

  /// <summary>
  /// Remembers the code editor picked on this machine.
  /// </summary>
  Task Set(CodeEditorChoice editor);

  /// <summary>
  /// Whether the hint about picking a code editor has been shown on this machine.
  /// </summary>
  Task<bool> HasShownHint();

  /// <summary>
  /// Remembers that the hint about picking a code editor has been shown on this machine.
  /// </summary>
  Task MarkHintShown();

  /// <summary>
  /// The change list view mode last picked on this machine, or null if none has been.
  /// </summary>
  Task<ChangeListViewMode?> ChangeListViewMode();

  /// <summary>
  /// Remembers the change list view mode last picked on this machine.
  /// </summary>
  Task SetChangeListViewMode(ChangeListViewMode mode);
}
