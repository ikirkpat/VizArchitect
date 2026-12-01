using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Editing;

/// <summary>
/// Who is changing an open system, as the edit lock names it: the desktop app, an agent's
/// command-line session, or one command-line change.
/// </summary>
public sealed record Editor
{
  private Editor(string holder, string id)
  {
    Holder = holder;
    Id = id;
  }

  /// <summary>Which app it is, as the lock record names it (see <see cref="EditLockRecord"/>).</summary>
  public string Holder { get; }

  /// <summary>Its own ID: the desktop's for this open system, a session's token, or one command's.</summary>
  public string Id { get; }

  /// <summary>Whether it's an agent's command-line session.</summary>
  public bool IsSession => Holder == EditLockRecord.SessionHolder;

  /// <summary>The desktop app, with a new ID.</summary>
  public static Editor Desktop() => new Editor(EditLockRecord.DesktopHolder, NewId());

  /// <summary>One command-line change outside a session, with a new ID.</summary>
  public static Editor Command() => new Editor(EditLockRecord.CommandHolder, NewId());

  /// <summary>An agent's command-line session, named by its token.</summary>
  public static Editor Session(string token) => new Editor(EditLockRecord.SessionHolder, token);

  /// <summary>A new ID for an editor or a session's token.</summary>
  public static string NewId() => Guid.NewGuid().ToString("N");
}
