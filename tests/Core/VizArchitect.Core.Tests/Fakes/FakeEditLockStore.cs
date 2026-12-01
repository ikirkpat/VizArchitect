using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Keeps each system folder's edit lock record in memory, with the same rules as the lock file:
/// taking only works when there's no record, and letting go only with the holder's ID.
/// </summary>
public sealed class FakeEditLockStore : IEditLockStore
{
  private readonly Dictionary<string, EditLockRecord> recordsByFolder = new Dictionary<string, EditLockRecord>();
  private readonly List<string> calls = new List<string>();

  /// <summary>The name of every method called, in order.</summary>
  public IReadOnlyList<string> Calls => calls;

  /// <summary>
  /// Puts a record in a folder, as if another app had taken the lock.
  /// </summary>
  public void Put(string folderPath, EditLockRecord record) => recordsByFolder[folderPath] = record;

  /// <summary>
  /// The record in a folder, read without recording a call.
  /// </summary>
  public EditLockRecord? RecordIn(string folderPath) => recordsByFolder.GetValueOrDefault(folderPath);

  /// <inheritdoc />
  public EditLockRecord? Read(string folderPath)
  {
    calls.Add(nameof(Read));
    return recordsByFolder.GetValueOrDefault(folderPath);
  }

  /// <inheritdoc />
  public bool TryTake(string folderPath, EditLockRecord record)
  {
    calls.Add(nameof(TryTake));
    return recordsByFolder.TryAdd(folderPath, record);
  }

  /// <inheritdoc />
  public void Touch(string folderPath, string holderId, DateTimeOffset lastActivity)
  {
    calls.Add(nameof(Touch));
    if (recordsByFolder.TryGetValue(folderPath, out EditLockRecord? record) && record.HolderId == holderId)
    {
      recordsByFolder[folderPath] = record with { LastActivity = lastActivity };
    }
  }

  /// <inheritdoc />
  public void Release(string folderPath, string holderId)
  {
    calls.Add(nameof(Release));
    DeleteIfHeldBy(folderPath, holderId);
  }

  /// <inheritdoc />
  public void Break(string folderPath, string holderId)
  {
    calls.Add(nameof(Break));
    DeleteIfHeldBy(folderPath, holderId);
  }

  private void DeleteIfHeldBy(string folderPath, string holderId)
  {
    if (recordsByFolder.TryGetValue(folderPath, out EditLockRecord? record) && record.HolderId == holderId)
    {
      recordsByFolder.Remove(folderPath);
    }
  }
}
