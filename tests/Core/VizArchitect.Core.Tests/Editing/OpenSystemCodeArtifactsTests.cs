using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing;

public class OpenSystemCodeArtifactsTests
{
  private static readonly string FolderPath = Path.GetFullPath("/systems/shop");
  private static readonly string SystemFile = Path.Combine(FolderPath, "shop.vas");
  private static readonly string DefaultFolder = Path.Combine(CorePorts.ArtifactsRoot, "shop");
  private static readonly string PickedFolder = Path.GetFullPath("/elsewhere/shop-code");

  [Fact]
  public void New_WithAnApartArtifactsFolder_WatchesItToo()
  {
    // Given
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), folderWatcher: watcher);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);

    // When
    OpenSystem openSystem = new OpenSystem(system, FolderPath, ports, Editor.Desktop(), artifactsFolder: PickedFolder);

    // Then
    Assert.Contains(FolderPath, watcher.WatchedPaths);
    Assert.Contains(PickedFolder, watcher.WatchedPaths);
    openSystem.Close();
    Assert.Empty(watcher.WatchedPaths);
  }

  [Fact]
  public async Task Save_FirstSaveOfAMachineOnlySystem_RecordsItsDefaultFolder()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    SystemSessions sessions = NewSessions(store, folders);
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);

    // When
    await openSystem.Save(FolderPath);

    // Then
    SystemPlaces expected = SystemPlaces.Apart(FolderPath, DefaultFolder);
    Assert.Equal(expected, store.SaveCalls[0].Places);
    Assert.Equal(expected, openSystem.Places);
    Assert.Equal(DefaultFolder, folders.Entries[SystemFile]);
  }

  [Fact]
  public async Task Save_FirstSaveOfAThisSystemsFilesSystem_KeepsEverythingInTheSystemFolder()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    SystemSessions sessions = NewSessions(store, folders);
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);
    openSystem.System.SetCodeArtifactsStorage(CodeArtifactsStorage.SystemFiles);

    // When
    await openSystem.Save(FolderPath);

    // Then
    Assert.Equal(SystemPlaces.Shared(FolderPath), store.SaveCalls[0].Places);
    Assert.Empty(folders.Entries);
  }

  [Fact]
  public async Task Save_AfterTheIdChanged_MovesTheEntryToTheNewSystemFile()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.PutSystem(FolderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    await folders.Set(SystemFile, PickedFolder);
    OpenSystem openSystem = await NewSessions(store, folders).Open(SystemFile);
    openSystem.Apply(new EditSystemDetailsChange(ItemId.Parse("store"), "Store", null));

    // When
    await openSystem.Save(null);

    // Then
    string renamedFile = Path.Combine(FolderPath, "store.vas");
    Assert.Equal(PickedFolder, folders.Entries[renamedFile]);
    Assert.False(folders.Entries.ContainsKey(SystemFile));
    Assert.Equal(SystemPlaces.Apart(FolderPath, PickedFolder), openSystem.Places);
  }

  [Fact]
  public async Task Reload_AfterAnotherAppSwitchedTheChoice_UsesTheNewPlaces()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.PutSystem(FolderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    FolderStamp before = StampOfSize(10);
    FolderStamp after = StampOfSize(20);
    store.ScriptStamps(before, before, after, after, after);
    OpenSystem openSystem = await NewSessions(store, new FakeCodeArtifactsFolders()).Open(SystemFile);
    SoftwareSystem switched = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    switched.SetCodeArtifactsStorage(CodeArtifactsStorage.SystemFiles);
    store.PutSystem(FolderPath, switched);
    SystemPlaces placesBefore = openSystem.Places!;

    // When
    await openSystem.ReloadIfFolderChanged();

    // Then
    Assert.Equal(SystemPlaces.Apart(FolderPath, DefaultFolder), placesBefore);
    Assert.Equal(SystemPlaces.Shared(FolderPath), openSystem.Places);
  }

  [Fact]
  public async Task Save_AfterRefreshAll_WritesTheLastRefresh()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystem openSystem = new OpenSystem(system, FolderPath, CorePorts.With(store, new FakeCodeLocationSettings()), Editor.Desktop());
    GenerateCodeChange refreshAll = new GenerateCodeChange(
      Array.Empty<PlannedBuildUnit>(),
      Array.Empty<ReadOutcome>(),
      Array.Empty<ExternalPackage>(),
      DateTimeOffset.Now,
      isRefreshAll: true);

    openSystem.Apply(refreshAll);

    // When
    await openSystem.Save(null);

    // Then
    IReadOnlyList<ItemRef> written = Assert.Single(store.SaveCalls).FilesToWrite;
    Assert.Contains(ItemRef.TheLastRefresh, written);
    Assert.DoesNotContain(ItemRef.TheSystem, written);
  }

  [Fact]
  public void CodeArtifactsFolder_NewMachineOnlySystem_IsTheDefault()
  {
    // Given
    SystemSessions sessions = NewSessions(new FakeSystemFolderStore(), new FakeCodeArtifactsFolders());

    // When
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);

    // Then
    Assert.Equal(DefaultFolder, openSystem.CodeArtifactsFolder);
  }

  [Fact]
  public async Task CodeArtifactsFolder_AfterSetCodeArtifactsPlace_IsThePickedFolder()
  {
    // Given
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(new FakeSystemFolderStore());

    // When
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, PickedFolder);

    // Then
    Assert.Equal(PickedFolder, openSystem.CodeArtifactsFolder);
  }

  [Fact]
  public async Task CodeArtifactsFolder_ThisSystemsFiles_IsNull()
  {
    // Given
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(new FakeSystemFolderStore());

    // When
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.SystemFiles, null);

    // Then
    Assert.Null(openSystem.CodeArtifactsFolder);
    Assert.Equal(CodeArtifactsStorage.SystemFiles, openSystem.System.CodeArtifactsStorage);
  }

  [Fact]
  public async Task PendingCodeArtifactsMove_NothingChanged_IsNull()
  {
    // Given
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(new FakeSystemFolderStore());
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, DefaultFolder);

    // When
    CodeArtifactsMove? move = await openSystem.PendingCodeArtifactsMove();

    // Then
    Assert.Null(move);
  }

  [Fact]
  public async Task PendingCodeArtifactsMove_AnotherFolderPicked_GivesFromToAndWhetherFromHasData()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.HeldByFolder[DefaultFolder] = new CodeArtifactsHeld(true, ItemId.Parse("shop"));
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(store);
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, PickedFolder);

    // When
    CodeArtifactsMove? move = await openSystem.PendingCodeArtifactsMove();

    // Then
    Assert.Equal(new CodeArtifactsMove(DefaultFolder, PickedFolder, true), move);
  }

  [Fact]
  public async Task PendingCodeArtifactsMove_ToThisSystemsFiles_MovesIntoTheSystemFolder()
  {
    // Given
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(new FakeSystemFolderStore());
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.SystemFiles, null);

    // When
    CodeArtifactsMove? move = await openSystem.PendingCodeArtifactsMove();

    // Then
    Assert.Equal(new CodeArtifactsMove(DefaultFolder, FolderPath, false), move);
  }

  [Fact]
  public async Task PendingCodeArtifactsMove_NeverSaved_IsNull()
  {
    // Given
    OpenSystem openSystem = NewSessions(new FakeSystemFolderStore(), new FakeCodeArtifactsFolders()).CreateNew("shop", "Shop", null);
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, PickedFolder);

    // When
    CodeArtifactsMove? move = await openSystem.PendingCodeArtifactsMove();

    // Then
    Assert.Null(move);
    Assert.Equal(PickedFolder, openSystem.CodeArtifactsFolder);
  }

  [Fact]
  public async Task CodeArtifactsFolderHolds_GivesTheStoresAnswer()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    CodeArtifactsHeld held = new CodeArtifactsHeld(true, ItemId.Parse("bank"));
    store.HeldByFolder[PickedFolder] = held;
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(store);

    // When
    CodeArtifactsHeld answer = await openSystem.CodeArtifactsFolderHolds(PickedFolder);

    // Then
    Assert.Equal(held, answer);
  }

  [Fact]
  public async Task Save_MoveToAnotherFolder_MovesThemAndRemembersTheFolder()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.HeldByFolder[DefaultFolder] = new CodeArtifactsHeld(true, ItemId.Parse("shop"));
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(store, folders);
    openSystem.System.SetLastRefreshedAt(DateTimeOffset.Now);
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, PickedFolder);

    // When
    await openSystem.Save(null, CodeArtifactsCarryOver.Move);

    // Then
    SystemPlaces moved = SystemPlaces.Apart(FolderPath, PickedFolder);
    Assert.Equal(new[] { PickedFolder }, store.Deletes);
    Assert.Equal(new[] { (DefaultFolder, PickedFolder) }, store.Moves);
    Assert.Equal(PickedFolder, folders.Entries[SystemFile]);
    Assert.Equal(moved, store.SaveCalls[0].Places);
    Assert.Contains(ItemRef.TheLastRefresh, store.SaveCalls[0].FilesToWrite);
    Assert.Equal(moved, openSystem.Places);
  }

  [Fact]
  public async Task Save_Delete_DeletesTheOldOnes()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.HeldByFolder[DefaultFolder] = new CodeArtifactsHeld(true, ItemId.Parse("shop"));
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(store);
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, PickedFolder);

    // When
    await openSystem.Save(null, CodeArtifactsCarryOver.Delete);

    // Then
    Assert.Equal(new[] { DefaultFolder }, store.Deletes);
    Assert.Empty(store.Moves);
  }

  [Fact]
  public async Task Save_Leave_TouchesNeitherAndReadsTheNewPlace()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.HeldByFolder[DefaultFolder] = new CodeArtifactsHeld(true, ItemId.Parse("shop"));
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(store);
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, PickedFolder);
    int loadsBefore = store.LoadCount;

    // When
    await openSystem.Save(null, CodeArtifactsCarryOver.Leave);

    // Then
    Assert.Empty(store.Deletes);
    Assert.Empty(store.Moves);
    Assert.True(store.LoadCount > loadsBefore);
    Assert.Equal(SystemPlaces.Apart(FolderPath, PickedFolder), openSystem.Places);
  }

  [Fact]
  public async Task Save_MoveToThisSystemsFiles_MovesThemIntoTheSystemFolderAndDropsTheEntry()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(store, folders);
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.SystemFiles, null);

    // When
    await openSystem.Save(null, CodeArtifactsCarryOver.Move);

    // Then
    Assert.Equal(new[] { (DefaultFolder, FolderPath) }, store.Moves);
    Assert.Equal(SystemPlaces.Shared(FolderPath), store.SaveCalls[0].Places);
    Assert.Contains(ItemRef.TheSystem, store.SaveCalls[0].FilesToWrite);
    Assert.Empty(folders.Entries);
    Assert.Equal(SystemPlaces.Shared(FolderPath), openSystem.Places);
  }

  [Fact]
  public async Task Save_LeaveToThisSystemsFiles_KeepsTheEntry()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(store, folders);
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.SystemFiles, null);

    // When
    await openSystem.Save(null, CodeArtifactsCarryOver.Leave);

    // Then
    Assert.Equal(DefaultFolder, folders.Entries[SystemFile]);
    Assert.Equal(SystemPlaces.Shared(FolderPath), openSystem.Places);
  }

  [Fact]
  public async Task Save_FirstSaveWithAPickedFolder_UsesAndRemembersIt()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    OpenSystem openSystem = NewSessions(store, folders).CreateNew("shop", "Shop", null);
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, PickedFolder);

    // When
    await openSystem.Save(FolderPath);

    // Then
    Assert.Equal(SystemPlaces.Apart(FolderPath, PickedFolder), store.SaveCalls[0].Places);
    Assert.Equal(PickedFolder, folders.Entries[SystemFile]);
    Assert.Empty(store.Moves);
  }

  [Fact]
  public async Task Save_WhenTheCarryOverFails_WritesNothing()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.HeldByFolder[DefaultFolder] = new CodeArtifactsHeld(true, ItemId.Parse("shop"));
    store.MoveFailure = new IOException("The folder is in use.");
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(store);
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, PickedFolder);

    // When
    await Assert.ThrowsAsync<IOException>(() => openSystem.Save(null, CodeArtifactsCarryOver.Move));

    // Then
    Assert.Empty(store.SaveCalls);
    Assert.True(openSystem.HasUnsavedChanges);
    Assert.Equal(SystemPlaces.Apart(FolderPath, DefaultFolder), openSystem.Places);
  }

  [Fact]
  public async Task DeleteMachineCodeArtifacts_DeletesThemAndStartsAFreshDefault()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    await folders.Set(SystemFile, PickedFolder);
    store.PutSystem(FolderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    OpenSystem openSystem = await NewSessions(store, folders).Open(SystemFile);
    int loadsBefore = store.LoadCount;

    // When
    await openSystem.DeleteMachineCodeArtifacts();

    // Then
    Assert.Equal(new[] { PickedFolder }, store.Deletes);
    Assert.Equal(DefaultFolder, folders.Entries[SystemFile]);
    Assert.Equal(SystemPlaces.Apart(FolderPath, DefaultFolder), openSystem.Places);
    Assert.True(store.LoadCount > loadsBefore);
  }

  [Fact]
  public async Task DeleteMachineCodeArtifacts_ThisSystemsFiles_Throws()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.SetCodeArtifactsStorage(CodeArtifactsStorage.SystemFiles);
    store.PutSystem(FolderPath, system);
    OpenSystem openSystem = await NewSessions(store, new FakeCodeArtifactsFolders()).Open(SystemFile);

    // When / Then
    await Assert.ThrowsAsync<InvalidOperationException>(() => openSystem.DeleteMachineCodeArtifacts());
    Assert.Empty(store.Deletes);
  }

  [Fact]
  public async Task DeleteMachineCodeArtifacts_WithUnsavedWork_Throws()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    OpenSystem openSystem = await OpenSavedMachineOnlyShop(store);
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));

    // When / Then
    await Assert.ThrowsAsync<InvalidOperationException>(() => openSystem.DeleteMachineCodeArtifacts());
    Assert.Empty(store.Deletes);
  }

  private static Task<OpenSystem> OpenSavedMachineOnlyShop(FakeSystemFolderStore store)
  {
    return OpenSavedMachineOnlyShop(store, new FakeCodeArtifactsFolders());
  }

  private static async Task<OpenSystem> OpenSavedMachineOnlyShop(FakeSystemFolderStore store, FakeCodeArtifactsFolders folders)
  {
    store.PutSystem(FolderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    return await NewSessions(store, folders).Open(SystemFile);
  }

  private static SystemSessions NewSessions(FakeSystemFolderStore store, FakeCodeArtifactsFolders folders)
  {
    CodeArtifactsPlaces places = new CodeArtifactsPlaces(folders, new FakeDiskProbe(), CorePorts.ArtifactsRoot);
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings(), codeArtifactsPlaces: places);
    return new SystemSessions(ports, FrontEnd.Desktop);
  }

  private static FolderStamp StampOfSize(long size)
  {
    return FolderStamp.Of(new[] { new FolderStampEntry("shop.vas", size, DateTime.UnixEpoch) });
  }
}
