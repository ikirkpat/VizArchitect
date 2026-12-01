namespace VizArchitect.Core.Storage;

/// <summary>
/// Reads and writes a system folder's edit lock record. Taking it only works when there's no
/// record, so two apps can't both take it; changing or deleting it needs the holder's ID.
/// </summary>
public interface IEditLockStore
{
  /// <summary>
  /// The record in the folder, or null when nobody holds the lock.
  /// </summary>
  EditLockRecord? Read(string folderPath);

  /// <summary>
  /// Writes the record only if the folder has none.
  /// </summary>
  /// <returns>Whether the record was written: false when another app's record was there first.</returns>
  bool TryTake(string folderPath, EditLockRecord record);

  /// <summary>
  /// Sets the record's last activity, if <paramref name="holderId"/> holds the lock.
  /// </summary>
  void Touch(string folderPath, string holderId, DateTimeOffset lastActivity);

  /// <summary>
  /// Deletes the record, if <paramref name="holderId"/> holds the lock: the holder lets go.
  /// </summary>
  void Release(string folderPath, string holderId);

  /// <summary>
  /// Deletes the record, if <paramref name="holderId"/> holds the lock: another app breaks a
  /// stale lock, or takes over a session.
  /// </summary>
  void Break(string folderPath, string holderId);
}
