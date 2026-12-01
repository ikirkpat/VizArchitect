using System.Text.Json;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Keeps the edit lock record as indented JSON in <see cref="JsonSystemFolderStore.EditLockFileName"/>
/// at the root of the system folder. Each write goes to a temporary file first, then is moved into
/// place, so another app never reads half a record; taking moves it only if no lock file is there.
/// </summary>
public sealed class JsonEditLockStore : IEditLockStore
{
  private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
  {
    WriteIndented = true,
    IndentSize = 2,
  };

  /// <inheritdoc />
  public EditLockRecord? Read(string folderPath)
  {
    string filePath = LockFilePathOf(folderPath);
    string json;
    try
    {
      json = File.ReadAllText(filePath);
    }
    catch (FileNotFoundException)
    {
      return null;
    }
    catch (DirectoryNotFoundException)
    {
      return null;
    }

    EditLockFileDocument document = Deserialize(json, filePath);
    return new EditLockRecord(document.Holder, document.HolderId, document.Machine, document.Since, document.LastActivity);
  }

  /// <inheritdoc />
  public bool TryTake(string folderPath, EditLockRecord record)
  {
    Directory.CreateDirectory(folderPath);
    string lockFilePath = LockFilePathOf(folderPath);
    string temporaryPath = WriteTemporary(folderPath, record);

    try
    {
      File.Move(temporaryPath, lockFilePath, false);
      return true;
    }
    catch (IOException) when (File.Exists(lockFilePath))
    {
      return false;
    }
    finally
    {
      File.Delete(temporaryPath);
    }
  }

  /// <inheritdoc />
  public void Touch(string folderPath, string holderId, DateTimeOffset lastActivity)
  {
    EditLockRecord? record = Read(folderPath);
    if (record is null || record.HolderId != holderId)
    {
      return;
    }

    EditLockRecord touched = record with { LastActivity = lastActivity };
    string temporaryPath = WriteTemporary(folderPath, touched);
    try
    {
      File.Move(temporaryPath, LockFilePathOf(folderPath), true);
    }
    finally
    {
      File.Delete(temporaryPath);
    }
  }

  /// <inheritdoc />
  public void Release(string folderPath, string holderId) => DeleteIfHeldBy(folderPath, holderId);

  /// <inheritdoc />
  public void Break(string folderPath, string holderId) => DeleteIfHeldBy(folderPath, holderId);

  private void DeleteIfHeldBy(string folderPath, string holderId)
  {
    EditLockRecord? record = Read(folderPath);
    if (record is null || record.HolderId != holderId)
    {
      return;
    }

    File.Delete(LockFilePathOf(folderPath));
  }

  private static string LockFilePathOf(string folderPath) => Path.Combine(folderPath, JsonSystemFolderStore.EditLockFileName);

  // A temporary name of its own, so two apps writing at once never share one.
  private static string WriteTemporary(string folderPath, EditLockRecord record)
  {
    EditLockFileDocument document = new EditLockFileDocument(
      record.Holder,
      record.HolderId,
      record.Machine,
      record.Since,
      record.LastActivity);

    string json = JsonSerializer.Serialize(document, JsonOptions);
    string uniquePart = Guid.NewGuid().ToString("N");
    string temporaryName = $"{JsonSystemFolderStore.EditLockFileName}.{uniquePart}{SafeFileWriter.TemporarySuffix}";
    string temporaryPath = Path.Combine(folderPath, temporaryName);
    File.WriteAllText(temporaryPath, json);
    return temporaryPath;
  }

  private static EditLockFileDocument Deserialize(string json, string filePath)
  {
    try
    {
      EditLockFileDocument? document = JsonSerializer.Deserialize<EditLockFileDocument>(json, JsonOptions);
      if (document is not null)
      {
        return document;
      }
    }
    catch (JsonException exception)
    {
      throw new IOException($"The edit lock file ({filePath}) can't be read: {exception.Message}", exception);
    }

    throw new IOException($"The edit lock file ({filePath}) is empty.");
  }
}
