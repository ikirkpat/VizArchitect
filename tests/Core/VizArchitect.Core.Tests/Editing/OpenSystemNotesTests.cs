using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Core.Tests.Planning.Feedback;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing;

public class OpenSystemNotesTests
{
  private const string SavedFolderPath = "/systems/shop";
  private static readonly PlanPlace Cache = PlanPlace.InPlansFolderFor(ItemId.Parse("cache"));
  private static readonly string CacheFile = Cache.FullPathIn(SavedFolderPath)!;

  [Fact]
  public async Task StartThread_DoesNotRaiseChangedOrAddUnsavedWork()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    OpenSystem openSystem = OpenSystemWithPlan(noteStore);
    int timesChanged = 0;
    openSystem.Changed += (sender, args) => timesChanged++;

    // When
    await openSystem.Notes.Start(PlanThreadsTests.OnOrders, "Why?");

    // Then
    Assert.Equal(0, timesChanged);
    Assert.False(openSystem.HasUnsavedChanges);
    Assert.Single(noteStore.ThreadsOf(CacheFile).All);
  }

  [Fact]
  public async Task StartThread_WhileAnotherAppHoldsTheEditLock_Works()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    FakeEditLockStore lockStore = new FakeEditLockStore();
    DateTimeOffset now = FakeClock.AtTen().Now;
    lockStore.Put(SavedFolderPath, new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", now, now));
    OpenSystem openSystem = OpenSystemWithPlan(noteStore, lockStore);

    // When
    await openSystem.Notes.Start(PlanThreadsTests.OnOrders, "Why?");

    // Then
    Assert.False(openSystem.CanEdit);
    Assert.Single(noteStore.ThreadsOf(CacheFile).All);
  }

  [Fact]
  public async Task Save_FirstSave_FlushesHeldNotes()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), noteStore: noteStore);
    OpenSystem openSystem = new OpenSystem(system, SavedFolderPath, ports, Editor.Desktop(), loadedStamp: FolderStamp.Empty);
    openSystem.Apply(new StartPlanChange(ItemId.Parse("cache"), "Add a cache", null, Array.Empty<string>(), openSystem.Clock));
    openSystem.OpenPlan(Cache);
    await openSystem.Notes.Start(PlanThreadsTests.OnOrders, "Why?");
    bool wasWritten = noteStore.UpdatedFiles.Count > 0;

    // When
    await openSystem.Save(null);

    // Then
    Assert.False(wasWritten);
    Assert.Single(noteStore.ThreadsOf(CacheFile).All);
  }

  [Fact]
  public async Task SavePlanAs_CarriesThreadsOver()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    noteStore.Put(CacheFile, OneThread());
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    OpenSystem openSystem = OpenSystemWithPlan(noteStore, store: store);
    store.PutSystem(SavedFolderPath, openSystem.System);
    string newFile = Path.GetFullPath("/archive/cache.vap");

    // When
    await openSystem.SavePlanAs(newFile, null);

    // Then
    Assert.Single(noteStore.ThreadsOf(newFile).All);
    Assert.Single(openSystem.Notes.Threads.All);
  }

  [Fact]
  public async Task IdRenameMovesTheFile_CarriesThreadsOver()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    noteStore.Put(CacheFile, OneThread());
    OpenSystem openSystem = OpenSystemWithPlan(noteStore);
    ItemId newId = ItemId.Parse("big-cache");
    openSystem.Apply(new EditPlanChange(Cache, newId, "Add a cache", null, Array.Empty<string>(), openSystem.Clock));
    string newFile = PlanPlace.InPlansFolderFor(newId).FullPathIn(SavedFolderPath)!;

    // When
    await openSystem.Save(null);

    // Then
    Assert.Single(noteStore.ThreadsOf(newFile).All);
    Assert.Single(openSystem.Notes.Threads.All);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void FolderTouched_OnlyThreadsChanged_TakesTheStampAndDoesNotReload(bool hasUnsavedWork)
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    noteStore.PutPlanPart(CacheFile, "plan");
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    OpenSystem openSystem = OpenSystemWithPlan(noteStore, store: store, watcher: watcher, loadedStamp: StampWithPlanFileOfSize(10));
    store.PutSystem(SavedFolderPath, openSystem.System);
    if (hasUnsavedWork)
    {
      store.ScriptStamps(StampWithPlanFileOfSize(10));
      openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    }

    noteStore.Put(CacheFile, OneThread());
    store.ScriptStamps(StampWithPlanFileOfSize(20));
    int notesChanged = 0;
    openSystem.Notes.NotesChanged += (sender, args) => notesChanged++;

    // When
    watcher.Touch(SavedFolderPath);

    // Then
    Assert.Equal(StampWithPlanFileOfSize(20), openSystem.LoadedStamp);
    Assert.Equal(0, store.LoadCount);
    Assert.Equal(1, notesChanged);
    Assert.Equal(hasUnsavedWork, openSystem.HasUnsavedChanges);
  }

  [Fact]
  public void FolderTouched_PlanPartChanged_UsesTheExistingPath()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    noteStore.PutPlanPart(CacheFile, "plan");
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    OpenSystem openSystem = OpenSystemWithPlan(noteStore, store: store, watcher: watcher, loadedStamp: StampWithPlanFileOfSize(10));
    store.PutSystem(SavedFolderPath, openSystem.System);
    noteStore.PutPlanPart(CacheFile, "plan, edited elsewhere");
    store.ScriptStamps(StampWithPlanFileOfSize(20));

    // When
    watcher.Touch(SavedFolderPath);

    // Then
    Assert.Equal(1, store.LoadCount);
  }

  [Fact]
  public async Task OwnNoteWrite_KeepsACurrentStampCurrent()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    OpenSystem openSystem = OpenSystemWithPlan(noteStore, store: store, loadedStamp: StampWithPlanFileOfSize(10));
    store.ScriptStamps(StampWithPlanFileOfSize(10), StampWithPlanFileOfSize(30));

    // When
    await openSystem.Notes.Start(PlanThreadsTests.OnOrders, "Why?");

    // Then
    Assert.Equal(StampWithPlanFileOfSize(30), openSystem.LoadedStamp);
  }

  [Fact]
  public async Task DiscardOrClose_DropsHeldNotes()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), noteStore: noteStore);
    OpenSystem openSystem = new OpenSystem(system, SavedFolderPath, ports, Editor.Desktop(), loadedStamp: FolderStamp.Empty);
    openSystem.Apply(new StartPlanChange(ItemId.Parse("cache"), "Add a cache", null, Array.Empty<string>(), openSystem.Clock));
    openSystem.OpenPlan(Cache);
    await openSystem.Notes.Start(PlanThreadsTests.OnOrders, "Why?");

    // When
    openSystem.ClosePlan();
    openSystem.OpenPlan(Cache);

    // Then
    Assert.Empty(openSystem.Notes.Threads.All);
    Assert.Empty(noteStore.UpdatedFiles);
  }

  [Fact]
  public void RevertAll_LeavesThreadsAlone()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    noteStore.Put(CacheFile, OneThread());
    OpenSystem openSystem = OpenSystemWithPlan(noteStore);
    PlanItemRef orders = PlanItemRef.ForComponent(ItemId.Parse("orders"));
    Dictionary<string, string?> fields = new Dictionary<string, string?> { [PlanFields.Name] = "Orders", [PlanFields.Description] = null };
    PlanEdit addOrders = new PlanEdit(PlanEditKind.Add, orders, fields);
    openSystem.Apply(new SetPlanEntryChange(Cache, addOrders, openSystem.Clock));

    // When
    openSystem.Apply(new RevertPlanItemChange(Cache, orders, openSystem.Clock));

    // Then
    Assert.Single(openSystem.Notes.Threads.All);
    Assert.Empty(noteStore.UpdatedFiles);
  }

  private static PlanThreads OneThread()
  {
    return PlanThreads.Empty.Start(PlanThreadsTests.OnOrders, "Why?", PlanThreadsTests.Ian, PlanThreadsTests.Ten);
  }

  // The system file, and the open plan's file at a size; only the plan file's entry changes.
  private static FolderStamp StampWithPlanFileOfSize(long size)
  {
    FolderStampEntry systemFile = new FolderStampEntry("shop.vas", 10, DateTime.UnixEpoch);
    FolderStampEntry planFile = new FolderStampEntry("plans/cache.vap", size, DateTime.UnixEpoch);
    return FolderStamp.Of(new[] { systemFile, planFile });
  }

  // A saved system "shop" with plan "cache" open.
  internal static OpenSystem OpenSystemWithPlan(
    FakePlanNoteStore noteStore,
    FakeEditLockStore? lockStore = null,
    FakeSystemFolderStore? store = null,
    FakeFolderWatcher? watcher = null,
    FolderStamp? loadedStamp = null)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(ItemId.Parse("cache"), "Add a cache", null, Array.Empty<string>(), FakeClock.AtTen().Now);
    OpenSystemPorts ports = CorePorts.With(store ?? new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, folderWatcher: watcher, noteStore: noteStore);
    OpenSystem openSystem = new OpenSystem(system, SavedFolderPath, ports, Editor.Desktop(), loadedStamp: loadedStamp ?? FolderStamp.Empty);
    openSystem.OpenPlan(Cache);
    return openSystem;
  }
}
