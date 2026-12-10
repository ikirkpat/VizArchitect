using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class OpenSystemApiThreadingTests
{
  private const string SavedFolderPath = "/systems/shop";

  [Fact]
  public async Task Changed_ForAWriteOnAnotherThread_IsRaisedLaterOnTheThreadThatOpenedTheSystem()
  {
    // Given
    QueuedSynchronizationContext ownerThread = new QueuedSynchronizationContext();
    OpenSystemApi api = ownerThread.Owning(() => NewApi(NewOpenSystem()));
    List<SynchronizationContext?> raisedOn = new List<SynchronizationContext?>();
    api.Changed += (sender, args) => raisedOn.Add(SynchronizationContext.Current);

    // When
    await Task.Run(() => api.AddComponent(ItemId.Parse("orders"), "Orders", null));
    int raisedBeforeTheOwnerThreadRuns = raisedOn.Count;
    ownerThread.RunPosted();

    // Then
    Assert.Equal(0, raisedBeforeTheOwnerThreadRuns);
    Assert.Equal(new SynchronizationContext?[] { ownerThread }, raisedOn);
  }

  [Fact]
  public async Task Current_AfterAWriteOnAnotherThread_ShowsItBeforeChangedIsRaised()
  {
    // Given
    QueuedSynchronizationContext ownerThread = new QueuedSynchronizationContext();
    OpenSystemApi api = ownerThread.Owning(() => NewApi(NewOpenSystem()));

    // When
    await Task.Run(() => api.AddComponent(ItemId.Parse("orders"), "Orders", null));

    // Then
    Assert.Equal(new[] { "Orders" }, api.Current.Components.Select(component => component.Name));
  }

  [Fact]
  public async Task Writes_FromSeveralThreadsAtOnce_AllApply()
  {
    // Given
    OpenSystemApi api = NewApi(NewOpenSystem());
    IEnumerable<int> numbers = Enumerable.Range(1, 40);

    // When
    await Task.WhenAll(numbers.Select(number => Task.Run(() => api.AddComponent(ItemId.Parse("c" + number), "C" + number, null))));

    // Then
    Assert.Equal(40, api.Current.Components.Count);
  }

  [Fact]
  public void FolderTouched_UnderAnOwnerThread_IsFollowedInTheBackground_WithChangedRaisedOnTheOwnerThread()
  {
    // Given
    QueuedSynchronizationContext ownerThread = new QueuedSynchronizationContext();
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, clock, watcher);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemApi api = ownerThread.Owning(() => NewApi(new OpenSystem(system, SavedFolderPath, ports, Editor.Desktop())));
    int timesChanged = 0;
    api.Changed += (sender, args) => timesChanged++;

    // When
    lockStore.Put(SavedFolderPath, new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", clock.Now, clock.Now));
    watcher.Touch(SavedFolderPath);
    bool isLockReadWithoutTheOwnerThread = SpinWait.SpinUntil(() => !api.CanEdit, TimeSpan.FromSeconds(5));
    bool isChangedWaitingForTheOwnerThread = SpinWait.SpinUntil(() => ownerThread.WaitingCount > 0, TimeSpan.FromSeconds(5));
    ownerThread.RunPosted();

    // Then
    Assert.True(isLockReadWithoutTheOwnerThread);
    Assert.True(isChangedWaitingForTheOwnerThread);
    Assert.Equal(1, timesChanged);
  }

  private static OpenSystem NewOpenSystem()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    return new OpenSystem(system, null, CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), Editor.Desktop());
  }

  private static OpenSystemApi NewApi(OpenSystem openSystem)
  {
    IReadOnlyList<ICodeAdapter> adapters = new ICodeAdapter[] { new FakeCodeAdapter() };
    return new OpenSystemApi(openSystem, adapters, new FakeDiskProbe());
  }
}
