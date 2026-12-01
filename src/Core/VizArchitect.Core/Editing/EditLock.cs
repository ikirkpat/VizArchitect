using VizArchitect.Core.Storage;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing;

/// <summary>
/// One editor's hold on a system folder's edit lock: only the holder may change the system. The
/// desktop and a one-off command take it when they need it, replacing a stale holder; a session
/// takes it once, when it starts, and after that only keeps it fresh.
/// </summary>
public sealed class EditLock
{
  /// <summary>How the desktop app is named when it holds the lock.</summary>
  public const string DesktopName = "The desktop app";

  /// <summary>How the command-line app is named when it holds the lock.</summary>
  public const string CommandLineName = "The command-line app";

  /// <summary>Why a session's change is refused once its lock is gone.</summary>
  public const string SessionEndedReason =
    "This command-line session has ended: it lapsed, or another app took over. Start a new one with lock.";

  /// <summary>Why only a session's lock can be taken over.</summary>
  public const string NotASessionReason =
    "Only a command-line session can be taken over. Wait for the other app to save or discard its changes.";

  /// <summary>Why taking the lock failed when another app took it and let go at the same moment.</summary>
  public const string TakenAtTheSameTimeReason = "Another app was taking the edit lock at the same moment. Try again.";

  private const string SinceFormat = "HH:mm";

  private readonly IEditLockStore store;
  private readonly IClock clock;

  /// <summary>
  /// Creates the editor's hold on the lock; nothing is taken yet.
  /// </summary>
  public EditLock(IEditLockStore store, IClock clock, Editor editor)
  {
    this.store = store;
    this.clock = clock;
    Editor = editor;
  }

  /// <summary>Who this hold is for.</summary>
  public Editor Editor { get; }

  /// <summary>
  /// The folder's lock record, or null when nobody holds it.
  /// </summary>
  public EditLockRecord? Read(string folderPath) => store.Read(folderPath);

  /// <summary>
  /// Whether <paramref name="record"/> belongs to another app that's still working.
  /// </summary>
  public bool IsHeldByOther(EditLockRecord? record)
  {
    if (record is null || record.HolderId == Editor.Id)
    {
      return false;
    }

    return !record.IsStale(clock.Now);
  }

  /// <summary>
  /// Makes sure this editor holds the lock: refreshes it if it already does; otherwise the
  /// desktop or a one-off command takes it, replacing a stale holder.
  /// </summary>
  /// <exception cref="EditLockedException">Another app holds it and is still working.</exception>
  /// <exception cref="DomainRuleException">This is a session whose lock is gone.</exception>
  public void Take(string folderPath)
  {
    EditLockRecord? record = store.Read(folderPath);
    if (record is not null && record.HolderId == Editor.Id)
    {
      store.Touch(folderPath, Editor.Id, clock.Now);
      return;
    }

    if (Editor.IsSession)
    {
      throw SessionEnded(record);
    }

    TakeFresh(folderPath, record);
  }

  /// <summary>
  /// Takes the lock for a session that's starting, replacing a stale holder.
  /// </summary>
  /// <exception cref="EditLockedException">Another app holds it and is still working.</exception>
  public void StartSession(string folderPath)
  {
    EditLockRecord? record = store.Read(folderPath);
    TakeFresh(folderPath, record);
  }

  /// <summary>
  /// Shows that this editor is still working, if it holds the lock.
  /// </summary>
  public void Refresh(string folderPath) => store.Touch(folderPath, Editor.Id, clock.Now);

  /// <summary>
  /// Lets go of the lock, if this editor holds it.
  /// </summary>
  public void Release(string folderPath) => store.Release(folderPath, Editor.Id);

  /// <summary>
  /// Ends an agent's session (or clears a stale holder) and takes the lock for this editor, so the
  /// session's next command is told who took over.
  /// </summary>
  /// <exception cref="DomainRuleException">The holder is another app that's still working, not a session.</exception>
  public void TakeOver(string folderPath)
  {
    EditLockRecord? record = store.Read(folderPath);
    if (record is null || record.HolderId == Editor.Id)
    {
      return;
    }

    if (!record.IsSession && !record.IsStale(clock.Now))
    {
      throw new DomainRuleException(NotASessionReason);
    }

    store.Break(folderPath, record.HolderId);
    TakeFresh(folderPath, null);
  }

  /// <summary>
  /// The error for a change refused because <paramref name="record"/>'s holder has the lock.
  /// </summary>
  public static EditLockedException LockedBy(EditLockRecord record)
  {
    string holderName = DesktopName;
    if (record.Holder != EditLockRecord.DesktopHolder)
    {
      holderName = CommandLineName;
    }

    string since = record.Since.ToLocalTime().ToString(SinceFormat);
    string message = $"{holderName} is editing this system (since {since}).";
    return new EditLockedException(message, record.Holder, record.Since, record.Machine);
  }

  private void TakeFresh(string folderPath, EditLockRecord? record)
  {
    DateTimeOffset now = clock.Now;
    if (record is not null)
    {
      if (!record.IsStale(now))
      {
        throw LockedBy(record);
      }

      store.Break(folderPath, record.HolderId);
    }

    EditLockRecord mine = new EditLockRecord(Editor.Holder, Editor.Id, Environment.MachineName, now, now);
    if (store.TryTake(folderPath, mine))
    {
      return;
    }

    EditLockRecord? winner = store.Read(folderPath);
    if (winner is null)
    {
      throw new DomainRuleException(TakenAtTheSameTimeReason);
    }

    throw LockedBy(winner);
  }

  private static DomainRuleException SessionEnded(EditLockRecord? record)
  {
    if (record is null)
    {
      return new DomainRuleException(SessionEndedReason);
    }

    return LockedBy(record);
  }
}
