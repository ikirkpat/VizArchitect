using VizArchitect.Core.Editing;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing;

public class EditLockTests
{
  private const string FolderPath = "/systems/shop";

  [Fact]
  public void Take_WhenFree_WritesARecordForTheHolder()
  {
    // Given
    FakeEditLockStore store = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    Editor editor = Editor.Desktop();
    EditLock editLock = new EditLock(store, clock, editor);

    // When
    editLock.Take(FolderPath);

    // Then
    EditLockRecord? record = store.RecordIn(FolderPath);
    Assert.NotNull(record);
    Assert.Equal(EditLockRecord.DesktopHolder, record.Holder);
    Assert.Equal(editor.Id, record.HolderId);
    Assert.Equal(Environment.MachineName, record.Machine);
    Assert.Equal(clock.Now, record.Since);
    Assert.Equal(clock.Now, record.LastActivity);
  }

  [Fact]
  public void Take_WhenAnotherLiveHolderHasIt_ThrowsEditLockedExceptionNamingItAndSince()
  {
    // Given
    FakeEditLockStore store = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    DateTimeOffset since = clock.Now.AddMinutes(-1);
    EditLockRecord session = new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", since, since);
    store.Put(FolderPath, session);
    EditLock editLock = new EditLock(store, clock, Editor.Desktop());

    // When
    EditLockedException exception = Assert.Throws<EditLockedException>(() => editLock.Take(FolderPath));

    // Then
    Assert.Equal(EditLockRecord.SessionHolder, exception.Holder);
    Assert.Equal(since, exception.Since);
    Assert.Equal("build-box", exception.Machine);
    Assert.Contains("command-line app", exception.Message);
    Assert.Same(session, store.RecordIn(FolderPath));
  }

  [Theory]
  [InlineData(EditLockRecord.DesktopHolder, 3)]
  [InlineData(EditLockRecord.CommandHolder, 3)]
  [InlineData(EditLockRecord.SessionHolder, 11)]
  public void Take_WhenTheHolderIsStale_ReplacesIt(string staleHolder, int minutesSinceActivity)
  {
    // Given
    FakeEditLockStore store = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    DateTimeOffset lastActivity = clock.Now.AddMinutes(-minutesSinceActivity);
    store.Put(FolderPath, new EditLockRecord(staleHolder, "someone-else", "build-box", lastActivity, lastActivity));
    Editor editor = Editor.Command();
    EditLock editLock = new EditLock(store, clock, editor);

    // When
    editLock.Take(FolderPath);

    // Then
    EditLockRecord? record = store.RecordIn(FolderPath);
    Assert.Equal(editor.Id, record?.HolderId);
    Assert.Equal(EditLockRecord.CommandHolder, record?.Holder);
  }

  [Fact]
  public void Take_WhenASessionIsAtNineMinutes_IsStillLocked()
  {
    // Given
    FakeEditLockStore store = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    DateTimeOffset lastActivity = clock.Now.AddMinutes(-9);
    store.Put(FolderPath, new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", lastActivity, lastActivity));
    EditLock editLock = new EditLock(store, clock, Editor.Command());

    // When / Then
    Assert.Throws<EditLockedException>(() => editLock.Take(FolderPath));
  }

  [Fact]
  public void Release_OnlyLetsGoOfTheTakersOwnLock()
  {
    // Given
    FakeEditLockStore store = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    EditLock holder = new EditLock(store, clock, Editor.Desktop());
    EditLock other = new EditLock(store, clock, Editor.Command());
    holder.Take(FolderPath);

    // When
    other.Release(FolderPath);
    bool isHeldAfterOthersRelease = store.RecordIn(FolderPath) is not null;
    holder.Release(FolderPath);

    // Then
    Assert.True(isHeldAfterOthersRelease);
    Assert.Null(store.RecordIn(FolderPath));
  }
}
