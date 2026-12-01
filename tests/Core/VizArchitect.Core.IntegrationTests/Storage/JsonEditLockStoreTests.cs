using VizArchitect.Core.Storage;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class JsonEditLockStoreTests
{
  private static readonly DateTimeOffset Since = new DateTimeOffset(2026, 11, 30, 10, 42, 0, TimeSpan.Zero);

  [Fact]
  public void TryTake_CreatesTheFileOnlyIfItsMissing()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonEditLockStore store = new JsonEditLockStore();
    EditLockRecord desktop = new EditLockRecord(EditLockRecord.DesktopHolder, "desktop-1", "laptop", Since, Since);
    EditLockRecord command = new EditLockRecord(EditLockRecord.CommandHolder, "command-1", "laptop", Since, Since);

    // When
    bool isFirstTaken = store.TryTake(temp.Path, desktop);
    bool isSecondTaken = store.TryTake(temp.Path, command);

    // Then
    Assert.True(isFirstTaken);
    Assert.False(isSecondTaken);
    Assert.True(File.Exists(temp.PathOf(JsonSystemFolderStore.EditLockFileName)));
    Assert.Equal(desktop, store.Read(temp.Path));
    Assert.Single(Directory.EnumerateFileSystemEntries(temp.Path));
  }

  [Fact]
  public void Release_DeletesOnlyWithTheHoldersId()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonEditLockStore store = new JsonEditLockStore();
    EditLockRecord session = new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "laptop", Since, Since);
    store.TryTake(temp.Path, session);

    // When
    store.Release(temp.Path, "someone-else");
    bool isThereAfterWrongId = File.Exists(temp.PathOf(JsonSystemFolderStore.EditLockFileName));
    store.Release(temp.Path, "session-1");

    // Then
    Assert.True(isThereAfterWrongId);
    Assert.Null(store.Read(temp.Path));
  }

  [Fact]
  public void Read_RoundTripsTheRecord()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonEditLockStore store = new JsonEditLockStore();
    EditLockRecord session = new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "laptop", Since, Since);
    store.TryTake(temp.Path, session);
    DateTimeOffset later = Since.AddMinutes(3);

    // When
    store.Touch(temp.Path, "session-1", later);
    EditLockRecord? read = store.Read(temp.Path);

    // Then
    Assert.Equal(session with { LastActivity = later }, read);
    string json = File.ReadAllText(temp.PathOf(JsonSystemFolderStore.EditLockFileName));
    Assert.Contains("\"holder\": \"cli-session\"", json);
  }
}
