using VizArchitect.Core.Editing;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing;

public class MachineCodeArtifactsTests
{
  private static readonly string ShopFolder = Path.GetFullPath("/systems/shop");
  private static readonly string ShopFile = Path.Combine(ShopFolder, "shop.vas");
  private static readonly string ShopArtifacts = Path.GetFullPath("/artifacts/shop");
  private static readonly string GoneFile = Path.GetFullPath("/systems/gone/gone.vas");
  private static readonly string GoneArtifacts = Path.GetFullPath("/artifacts/gone");

  [Fact]
  public async Task All_ListsEachEntryWithItsSizeAndWhetherItsSystemFileIsThere()
  {
    // Given
    Machine machine = new Machine();
    await machine.Folders.Set(ShopFile, ShopArtifacts);
    await machine.Folders.Set(GoneFile, GoneArtifacts);
    machine.Disk.AddFile(ShopFile);
    machine.Store.SizeByFolder[ShopArtifacts] = 2048;

    // When
    IReadOnlyList<MachineCodeArtifactsEntry> entries = await machine.CodeArtifacts.All();

    // Then
    MachineCodeArtifactsEntry[] expected =
    {
      new MachineCodeArtifactsEntry(GoneFile, GoneArtifacts, 0, false),
      new MachineCodeArtifactsEntry(ShopFile, ShopArtifacts, 2048, true),
    };
    Assert.Equal(expected, entries.OrderBy(entry => entry.SystemFile));
  }

  [Fact]
  public async Task Delete_DeletesTheCodeArtifactsAndDropsTheEntry()
  {
    // Given
    Machine machine = new Machine();
    await machine.Folders.Set(ShopFile, ShopArtifacts);
    machine.Disk.AddFile(ShopFile);

    // When
    await machine.CodeArtifacts.Delete(ShopFile);

    // Then
    Assert.Equal(new[] { ShopArtifacts }, machine.Store.Deletes);
    Assert.Empty(machine.Folders.Entries);
    Assert.Null(machine.LockStore.RecordIn(ShopFolder));
  }

  [Fact]
  public async Task Delete_WhenAnotherAppHoldsTheEditLock_ThrowsAndKeepsBoth()
  {
    // Given
    Machine machine = new Machine();
    await machine.Folders.Set(ShopFile, ShopArtifacts);
    machine.Disk.AddFile(ShopFile);
    DateTimeOffset now = machine.Clock.Now;
    machine.LockStore.Put(ShopFolder, new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", now, now));

    // When
    await Assert.ThrowsAsync<EditLockedException>(() => machine.CodeArtifacts.Delete(ShopFile));

    // Then
    Assert.Empty(machine.Store.Deletes);
    Assert.Equal(ShopArtifacts, machine.Folders.Entries[ShopFile]);
  }

  [Fact]
  public async Task Delete_ASystemFileThatsGone_TakesNoLock()
  {
    // Given
    Machine machine = new Machine();
    await machine.Folders.Set(GoneFile, GoneArtifacts);

    // When
    await machine.CodeArtifacts.Delete(GoneFile);

    // Then
    Assert.Equal(new[] { GoneArtifacts }, machine.Store.Deletes);
    Assert.Empty(machine.LockStore.Calls);
    Assert.Empty(machine.Folders.Entries);
  }

  [Fact]
  public async Task Delete_NoEntry_DoesNothing()
  {
    // Given
    Machine machine = new Machine();

    // When
    await machine.CodeArtifacts.Delete(ShopFile);

    // Then
    Assert.Empty(machine.Store.Deletes);
  }

  // This machine's fakes, with the code artifacts over them.
  private sealed class Machine
  {
    public Machine()
    {
      CodeArtifacts = new MachineCodeArtifacts(Folders, Store, Disk, LockStore, Clock, Editor.Desktop());
    }

    public FakeCodeArtifactsFolders Folders { get; } = new FakeCodeArtifactsFolders();

    public FakeSystemFolderStore Store { get; } = new FakeSystemFolderStore();

    public FakeDiskProbe Disk { get; } = new FakeDiskProbe();

    public FakeEditLockStore LockStore { get; } = new FakeEditLockStore();

    public FakeClock Clock { get; } = FakeClock.AtTen();

    public MachineCodeArtifacts CodeArtifacts { get; }
  }
}
