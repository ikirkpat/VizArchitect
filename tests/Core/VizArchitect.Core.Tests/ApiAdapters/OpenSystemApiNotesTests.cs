using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Core.Tests.Planning.Feedback;
using VizArchitect.Domain.Common;
using PlanPlace = VizArchitect.Core.Planning.PlanPlace;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class OpenSystemApiNotesTests
{
  private const string SavedFolderPath = "/systems/shop";
  private static readonly PlanPlace Cache = PlanPlace.InPlansFolderFor(ItemId.Parse("cache"));
  private static readonly string CacheFile = Cache.FullPathIn(SavedFolderPath)!;
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly ThreadPlaceDto OnBilling = ThreadPlaceDto.OnItems(new[] { NoteTargetRef.ForItem(Api.PlanItemRef.ForComponent(BillingId)) });

  [Fact]
  public async Task StartThread_NoPlanOpen_ThrowsDomainRuleException()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    OpenSystemApi api = ApiOn(noteStore, isPlanOpen: false);

    // When
    Task Start() => api.StartThread(OnBilling, "Why?");

    // Then
    await Assert.ThrowsAsync<DomainRuleException>(Start);
    Assert.Empty(noteStore.UpdatedFiles);
  }

  [Fact]
  public async Task StartThread_ATargetNotInThePlan_ThrowsNamingIt_AndWritesNothing()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    OpenSystemApi api = ApiOn(noteStore);
    NoteTargetRef shipping = NoteTargetRef.ForItem(Api.PlanItemRef.ForComponent(ItemId.Parse("shipping")));
    ThreadPlaceDto place = ThreadPlaceDto.OnItems(new[] { OnBilling.Targets[0], shipping });

    // When
    Task Start() => api.StartThread(place, "Why?");

    // Then
    DomainRuleException refusal = await Assert.ThrowsAsync<DomainRuleException>(Start);
    Assert.Contains("shipping", refusal.Message);
    Assert.Empty(noteStore.UpdatedFiles);
  }

  [Fact]
  public async Task StartThread_BuildUnitNamedAsCodeBox_IsSavedAsForBuildUnit()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    OpenSystemApi api = ApiOn(noteStore);
    CodeBoxRef coreBox = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(BillingId, CoreId));
    ThreadPlaceDto place = ThreadPlaceDto.OnItems(new[] { NoteTargetRef.ForItem(Api.PlanItemRef.ForBox(ItemKind.BuildUnit, coreBox)) });

    // When
    await api.StartThread(place, "Why?");

    // Then
    NoteThread thread = Assert.Single(noteStore.ThreadsOf(CacheFile).All);
    NoteTarget target = Assert.Single(thread.Place.Targets);
    Assert.Equal(Core.Planning.PlanItemRef.ForBuildUnit(BillingId, CoreId), target.Item);
  }

  [Fact]
  public async Task StartThread_RaisesNotesChangedNotChanged()
  {
    // Given
    OpenSystemApi api = ApiOn(new FakePlanNoteStore());
    int timesNotesChanged = 0;
    int timesChanged = 0;
    api.NotesChanged += (sender, args) => timesNotesChanged++;
    api.Changed += (sender, args) => timesChanged++;

    // When
    await api.StartThread(OnBilling, "Why?");

    // Then
    Assert.Equal(1, timesNotesChanged);
    Assert.Equal(0, timesChanged);
  }

  [Fact]
  public async Task StartThread_InsideWorld_IsSaved()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    OpenSystemApi api = ApiOn(noteStore);

    // When
    await api.StartThread(ThreadPlaceDto.InsideWorld(), "About everything");

    // Then
    NoteThread thread = Assert.Single(noteStore.ThreadsOf(CacheFile).All);
    Assert.True(thread.Place.IsInsideWorld);
  }

  [Fact]
  public void Thread_ReturnsCommentAndRepliesInOrder()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    NoteTarget billing = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(BillingId));
    NoteThread started = ThreadResolverTests.ThreadOn(billing);
    Note first = new Note("n-00000002", "Because.", PlanThreadsTests.Agent, PlanThreadsTests.Ten, null);
    Note second = new Note("n-00000003", "Thanks.", PlanThreadsTests.Ian, PlanThreadsTests.Ten, null);
    noteStore.Put(CacheFile, PlanThreads.Of(new[] { started with { Replies = new[] { first, second } } }));
    OpenSystemApi api = ApiOn(noteStore);

    // When
    ThreadDto thread = api.Thread("t-00000001");

    // Then
    Assert.Equal("Why?", thread.Comment.Text);
    Assert.Equal(new[] { "Because.", "Thanks." }, thread.Replies.Select(reply => reply.Text));
    Assert.Equal(OnBilling, thread.Place);
  }

  [Fact]
  public void Thread_OnlyFoundTargetsInPlace()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    NoteTarget billing = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(BillingId));
    NoteTarget gone = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(ItemId.Parse("gone")));
    noteStore.Put(CacheFile, PlanThreads.Of(new[] { ThreadResolverTests.ThreadOn(billing, gone) }));
    OpenSystemApi api = ApiOn(noteStore);

    // When
    ThreadDto thread = api.Thread("t-00000001");

    // Then
    Assert.Equal(OnBilling, thread.Place);
  }

  [Fact]
  public void Thread_OutOfDate_ThrowsNoSuchThread()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    NoteTarget gone = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(ItemId.Parse("gone")));
    noteStore.Put(CacheFile, PlanThreads.Of(new[] { ThreadResolverTests.ThreadOn(gone) }));
    OpenSystemApi api = ApiOn(noteStore);

    // When
    void Read() => api.Thread("t-00000001");

    // Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(Read);
    Assert.Contains("t-00000001", refusal.Message);
  }

  [Fact]
  public void Thread_Unknown_ThrowsNoSuchThread()
  {
    // Given
    OpenSystemApi api = ApiOn(new FakePlanNoteStore());

    // When
    void Read() => api.Thread("t-deadbeef");

    // Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(Read);
    Assert.Contains("t-deadbeef", refusal.Message);
  }

  [Fact]
  public void Thread_NoPlanOpen_Throws()
  {
    // Given
    OpenSystemApi api = ApiOn(new FakePlanNoteStore(), isPlanOpen: false);

    // When
    void Read() => api.Thread("t-00000001");

    // Then
    Assert.Throws<DomainRuleException>(Read);
  }

  [Fact]
  public void Threads_LeavesOutOutOfDateThreads()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    NoteTarget billing = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(BillingId));
    NoteTarget gone = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(ItemId.Parse("gone")));
    NoteThread found = ThreadResolverTests.ThreadOn(billing);
    NoteThread outOfDate = ThreadResolverTests.ThreadOn(gone) with { Id = "t-00000002" };
    noteStore.Put(CacheFile, PlanThreads.Of(new[] { found, outOfDate }));
    OpenSystemApi api = ApiOn(noteStore);

    // When
    IReadOnlyList<ThreadDto> threads = api.Threads(new ThreadFilter(null, false));

    // Then
    Assert.Equal(new[] { "t-00000001" }, threads.Select(thread => thread.Id));
  }

  [Fact]
  public void Threads_OnBuildUnitNamedAsCodeBox_MatchesForBuildUnit()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    NoteTarget core = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForBuildUnit(BillingId, CoreId));
    noteStore.Put(CacheFile, PlanThreads.Of(new[] { ThreadResolverTests.ThreadOn(core) }));
    OpenSystemApi api = ApiOn(noteStore);
    CodeBoxRef coreBox = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(BillingId, CoreId));
    NoteTargetRef on = NoteTargetRef.ForItem(Api.PlanItemRef.ForBox(ItemKind.BuildUnit, coreBox));

    // When
    IReadOnlyList<ThreadDto> threads = api.Threads(new ThreadFilter(on, false));

    // Then
    Assert.Single(threads);
  }

  [Fact]
  public void Threads_OnNamesNothingInThePlan_Throws()
  {
    // Given
    OpenSystemApi api = ApiOn(new FakePlanNoteStore());
    NoteTargetRef shipping = NoteTargetRef.ForItem(Api.PlanItemRef.ForComponent(ItemId.Parse("shipping")));

    // When
    void Read() => api.Threads(new ThreadFilter(shipping, false));

    // Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(Read);
    Assert.Contains("shipping", refusal.Message);
  }

  [Fact]
  public void Threads_NoPlanOpen_Throws()
  {
    // Given
    OpenSystemApi api = ApiOn(new FakePlanNoteStore(), isPlanOpen: false);

    // When
    void Read() => api.Threads(new ThreadFilter(null, false));

    // Then
    Assert.Throws<DomainRuleException>(Read);
  }

  [Fact]
  public void ThreadList_WithNoPlanOpen_IsEmpty()
  {
    // Given
    OpenSystemApi api = ApiOn(new FakePlanNoteStore(), isPlanOpen: false);

    // When
    IReadOnlyList<ListedThreadDto> threads = api.ThreadList(CodeGrouping.Namespace);

    // Then
    Assert.Empty(threads);
  }

  [Fact]
  public void ThreadList_LeavesOutOutOfDateThreadsAndKeepsOldestFirst()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    NoteTarget billing = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(BillingId));
    NoteTarget gone = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(ItemId.Parse("gone")));
    NoteThread first = ThreadResolverTests.ThreadOn(billing);
    NoteThread outOfDate = ThreadResolverTests.ThreadOn(gone) with { Id = "t-00000002" };
    NoteThread third = ThreadResolverTests.ThreadAt(ThreadPlace.InsideWorld()) with { Id = "t-00000003" };
    noteStore.Put(CacheFile, PlanThreads.Of(new[] { first, outOfDate, third }));
    OpenSystemApi api = ApiOn(noteStore);

    // When
    IReadOnlyList<ListedThreadDto> threads = api.ThreadList(CodeGrouping.Namespace);

    // Then
    Assert.Equal(new[] { "t-00000001", "t-00000003" }, threads.Select(listed => listed.Thread.Id));
  }

  [Fact]
  public void ThreadList_GivesEachThreadItsNamesAndWhereItShows()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    NoteTarget billing = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(BillingId));
    noteStore.Put(CacheFile, PlanThreads.Of(new[] { ThreadResolverTests.ThreadOn(billing) }));
    OpenSystemApi api = ApiOn(noteStore);

    // When
    IReadOnlyList<ListedThreadDto> threads = api.ThreadList(CodeGrouping.Namespace);

    // Then
    ListedThreadDto listed = Assert.Single(threads);
    Assert.Equal("Billing", Assert.Single(listed.Targets).Name);
    Assert.Equal(new ThreadViewRef(Api.PlanItemRef.ForSystem(ItemId.Parse("shop"))), listed.ShowsIn);
  }

  [Fact]
  public void ThreadsOn_NoPlanOpen_IsEmpty()
  {
    // Given
    OpenSystemApi api = ApiOn(new FakePlanNoteStore(), isPlanOpen: false);

    // When
    IReadOnlyList<ThreadDto> threads = api.ThreadsOn(new ThreadViewRef(null));

    // Then
    Assert.Empty(threads);
  }

  [Fact]
  public async Task ThreadsOn_SafeFromAnotherThread()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    NoteTarget billing = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(BillingId));
    noteStore.Put(CacheFile, PlanThreads.Of(new[] { ThreadResolverTests.ThreadOn(billing) }));
    OpenSystemApi api = ApiOn(noteStore);
    ThreadViewRef systemView = new ThreadViewRef(Api.PlanItemRef.ForSystem(ItemId.Parse("shop")));

    // When
    IReadOnlyList<ThreadDto> threads = await Task.Run(() => api.ThreadsOn(systemView));

    // Then
    Assert.Single(threads);
  }

  [Fact]
  public async Task Reply_AddsTheReply()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    NoteTarget billing = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(BillingId));
    noteStore.Put(CacheFile, PlanThreads.Of(new[] { ThreadResolverTests.ThreadOn(billing) }));
    OpenSystemApi api = ApiOn(noteStore);

    // When
    await api.Reply("t-00000001", "Because.");

    // Then
    NoteThread thread = Assert.Single(noteStore.ThreadsOf(CacheFile).All);
    Assert.Equal("Because.", Assert.Single(thread.Replies).Text);
  }

  [Fact]
  public async Task Reply_OutOfDateThread_ThrowsNoSuchThread()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    NoteTarget gone = NoteTarget.ForItem(Core.Planning.PlanItemRef.ForComponent(ItemId.Parse("gone")));
    noteStore.Put(CacheFile, PlanThreads.Of(new[] { ThreadResolverTests.ThreadOn(gone) }));
    OpenSystemApi api = ApiOn(noteStore);

    // When
    Task Reply() => api.Reply("t-00000001", "Because.");

    // Then
    DomainRuleException refusal = await Assert.ThrowsAsync<DomainRuleException>(Reply);
    Assert.Contains("t-00000001", refusal.Message);
    Assert.Empty(noteStore.UpdatedFiles);
  }

  [Fact]
  public async Task Reply_NoPlanOpen_Throws()
  {
    // Given
    FakePlanNoteStore noteStore = new FakePlanNoteStore();
    OpenSystemApi api = ApiOn(noteStore, isPlanOpen: false);

    // When
    Task Reply() => api.Reply("t-00000001", "Because.");

    // Then
    await Assert.ThrowsAsync<DomainRuleException>(Reply);
    Assert.Empty(noteStore.UpdatedFiles);
  }

  // ThreadResolverTests' shop, saved, with plan "cache" open unless told otherwise.
  internal static OpenSystemApi ApiOn(FakePlanNoteStore noteStore, bool isPlanOpen = true, FakeNoteAuthorFinder? finder = null)
  {
    SoftwareSystem system = ThreadResolverTests.Shop();
    system.AddPlan(ItemId.Parse("cache"), "Add a cache", null, Array.Empty<string>(), FakeClock.AtTen().Now);
    FakeNoteAuthorFinder usedFinder = finder ?? FakeNoteAuthorFinder.Person();
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), noteStore: noteStore, noteAuthorFinder: usedFinder);
    OpenSystem openSystem = new OpenSystem(system, SavedFolderPath, ports, Editor.Desktop(), loadedStamp: FolderStamp.Empty);
    if (isPlanOpen)
    {
      openSystem.OpenPlan(Cache);
    }

    IReadOnlyList<ICodeAdapter> adapters = new ICodeAdapter[] { new FakeCodeAdapter() };
    return new OpenSystemApi(openSystem, adapters, new FakeDiskProbe());
  }
}
