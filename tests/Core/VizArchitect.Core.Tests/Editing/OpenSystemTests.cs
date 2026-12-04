using VizArchitect.Core.Storage;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing;

public class OpenSystemTests
{
  private const string SavedFolderPath = "/systems/shop";

  [Fact]
  public void Apply_AddsChangeToPendingAndRaisesChanged()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ChangeForTest change = new ChangeForTest(false);
    int timesChanged = 0;
    openSystem.Changed += (sender, args) => timesChanged++;

    // When
    openSystem.Apply(change);

    // Then
    Assert.Equal(new ISystemChange[] { change }, openSystem.PendingChanges);
    Assert.True(change.WasApplied);
    Assert.Equal(1, timesChanged);
  }

  [Fact]
  public void Apply_WhenChangeBreaksARule_KeepsPendingAsItWasAndRethrows()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ChangeForTest change = new ChangeForTest(true);

    // When / Then
    Assert.Throws<DomainRuleException>(() => openSystem.Apply(change));
    Assert.Empty(openSystem.PendingChanges);
  }

  [Fact]
  public void HasUnsavedChanges_IsTrueOnlyWhilePendingIsNotEmpty()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    bool hadUnsavedChangesBefore = openSystem.HasUnsavedChanges;

    // When
    openSystem.Apply(new ChangeForTest(false));

    // Then
    Assert.False(hadUnsavedChangesBefore);
    Assert.True(openSystem.HasUnsavedChanges);
  }

  [Fact]
  public async Task Save_SendsTheGatheredFilesToTheStoreAndEmptiesPending()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.Apply(new AddComponentChange(ordersId, "Orders", null));
    string folderPath = "/systems/shop";

    // When
    await openSystem.Save(folderPath);

    // Then
    FakeSystemFolderStore.SaveCall call = Assert.Single(store.SaveCalls);
    Assert.Same(openSystem.System, call.System);
    Assert.Equal(folderPath, call.FolderPath);
    Assert.Equal(new[] { ItemRef.TheSystem, ItemRef.ForComponent(ordersId) }, call.FilesToWrite);
    Assert.Empty(call.FilesToDelete);
    Assert.Empty(openSystem.PendingChanges);
    Assert.False(openSystem.HasUnsavedChanges);
  }

  [Fact]
  public async Task Save_WritesTheFileOfAnAddedBuildUnit()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    openSystem.Apply(new AddComponentChange(ordersId, "Orders", null));
    openSystem.Apply(new AddBuildUnitChange(ordersId, apiId, "API", null, null));

    // When
    await openSystem.Save("/systems/shop");

    // Then
    FakeSystemFolderStore.SaveCall call = Assert.Single(store.SaveCalls);
    Assert.Contains(ItemRef.ForBuildUnit(ordersId, apiId), call.FilesToWrite);
    Assert.Empty(call.FilesToDelete);
  }

  [Fact]
  public async Task Save_AfterAddingAnExternalSystem_WritesItsFile()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);
    await openSystem.Save("/systems/shop");
    ItemId paymentsId = ItemId.Parse("payments");
    openSystem.Apply(new AddExternalSystemChange(paymentsId, "Payments", null));

    // When
    await openSystem.Save(null);

    // Then
    FakeSystemFolderStore.SaveCall call = store.SaveCalls[1];
    Assert.Equal(new[] { ItemRef.ForExternalSystem(paymentsId) }, call.FilesToWrite);
    Assert.Empty(call.FilesToDelete);
  }

  [Fact]
  public async Task Save_AfterAddIntegration_WritesOnlyTheSourceBuildUnitFile()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    ItemId webId = ItemId.Parse("web");
    ItemId domainId = ItemId.Parse("domain");
    openSystem.Apply(new AddComponentChange(ordersId, "Orders", null));
    openSystem.Apply(new AddBuildUnitChange(ordersId, webId, "Web", null, null));
    openSystem.Apply(new AddBuildUnitChange(ordersId, domainId, "Domain", null, null));
    await openSystem.Save("/systems/shop");
    Integration link = new Integration(
      LinkEnd.ForBuildUnit(ordersId, webId),
      IntegrationCatalog.PackageManagerId,
      LinkEnd.ForBuildUnit(ordersId, domainId),
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);
    openSystem.Apply(new AddIntegrationChange(link));

    // When
    await openSystem.Save(null);

    // Then
    FakeSystemFolderStore.SaveCall call = store.SaveCalls[1];
    Assert.Equal(new[] { ItemRef.ForBuildUnit(ordersId, webId) }, call.FilesToWrite);
    Assert.Empty(call.FilesToDelete);
  }

  [Fact]
  public async Task Save_DropsDeletesOfFilesThatAreWrittenAgain()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId firstId = ItemId.Parse("a");
    ItemId secondId = ItemId.Parse("b");
    system.AddComponent(firstId, "Orders", null);
    OpenSystem openSystem = new OpenSystem(system, "/systems/shop", CorePorts.With(store, new FakeCodeLocationSettings()), Editor.Desktop());
    openSystem.Apply(new EditComponentChange(firstId, secondId, "Orders", null));
    openSystem.Apply(new EditComponentChange(secondId, firstId, "Orders", null));

    // When
    await openSystem.Save(null);

    // Then
    FakeSystemFolderStore.SaveCall call = Assert.Single(store.SaveCalls);
    Assert.Equal(new[] { ItemRef.ForComponent(firstId) }, call.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForComponent(secondId) }, call.FilesToDelete);
  }

  [Fact]
  public async Task Save_FirstSave_UsesTheGivenFolderFromThenOn()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);
    string folderPath = "/systems/shop";
    await openSystem.Save(folderPath);
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));

    // When
    await openSystem.Save(null);

    // Then
    Assert.Equal(folderPath, openSystem.FolderPath);
    Assert.Equal(folderPath, store.SaveCalls[1].FolderPath);
  }

  [Fact]
  public async Task Save_WhenTheStoreFails_KeepsPendingAndRethrows()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.SaveFailure = new IOException("Disk full");
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);

    // When
    await Assert.ThrowsAsync<IOException>(() => openSystem.Save("/systems/shop"));

    // Then
    Assert.Single(openSystem.PendingChanges);
    Assert.Null(openSystem.FolderPath);
  }

  [Fact]
  public async Task SetMachineCodeLocation_OnASavedSystem_StoresItRightAwayByFolderAndStaysSaved()
  {
    // Given
    FakeCodeLocationSettings settings = new FakeCodeLocationSettings();
    string folderPath = "/systems/shop";
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystem openSystem = new OpenSystem(system, folderPath, CorePorts.With(new FakeSystemFolderStore(), settings), Editor.Desktop());
    string codePath = "/code/shop";

    // When
    await openSystem.SetMachineCodeLocation(codePath);

    // Then
    Assert.Equal(codePath, settings.SettingsByFolder[folderPath].Path);
    Assert.Equal(CodeLocationSource.Machine, settings.SettingsByFolder[folderPath].PickedSource);
    Assert.False(openSystem.HasUnsavedChanges);
    Assert.Equal(codePath, openSystem.CodeLocation);
  }

  [Fact]
  public async Task SetMachineCodeLocation_OnANeverSavedSystem_IsStoredAtTheFirstSaveByTheNewFolder()
  {
    // Given
    FakeCodeLocationSettings settings = new FakeCodeLocationSettings();
    SystemSessions sessions = new SystemSessions(CorePorts.With(new FakeSystemFolderStore(), settings), FrontEnd.Desktop);
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);
    string codePath = "/code/shop";
    string folderPath = "/systems/shop";
    await openSystem.SetMachineCodeLocation(codePath);
    bool wasStoredBeforeSaving = settings.SettingsByFolder.Count > 0;

    // When
    await openSystem.Save(folderPath);

    // Then
    Assert.False(wasStoredBeforeSaving);
    Assert.Equal(codePath, settings.SettingsByFolder[folderPath].Path);
    Assert.Equal(codePath, openSystem.CodeLocation);
  }

  [Fact]
  public async Task SetSharedCodeLocation_StoresItRelativeToTheFolderAndMarksUnsaved()
  {
    // Given
    string folderPath = Path.GetFullPath("/systems/shop");
    string codePath = Path.GetFullPath("/systems/shop-code");
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystem openSystem = new OpenSystem(system, folderPath, CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), Editor.Desktop());

    // When
    await openSystem.SetSharedCodeLocation(codePath);

    // Then
    Assert.Equal(Path.Combine("..", "shop-code"), system.SharedCodeLocation);
    Assert.True(openSystem.HasUnsavedChanges);
    Assert.Equal(codePath, openSystem.CodeLocation);
  }

  [Fact]
  public async Task SetSharedCodeLocation_OnANeverSavedSystem_IsRefused()
  {
    // Given
    SystemSessions sessions = new SystemSessions(CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), FrontEnd.Desktop);
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);

    // When / Then
    await Assert.ThrowsAsync<DomainRuleException>(() => openSystem.SetSharedCodeLocation("/code/shop"));
    Assert.Null(openSystem.System.SharedCodeLocation);
  }

  [Fact]
  public async Task PickCodeLocationSource_StoresThePickRightAway()
  {
    // Given
    FakeCodeLocationSettings settings = new FakeCodeLocationSettings();
    string folderPath = "/systems/shop";
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystem openSystem = new OpenSystem(system, folderPath, CorePorts.With(new FakeSystemFolderStore(), settings), Editor.Desktop());

    // When
    await openSystem.PickCodeLocationSource(CodeLocationSource.Shared);

    // Then
    Assert.Equal(CodeLocationSource.Shared, settings.SettingsByFolder[folderPath].PickedSource);
    Assert.False(openSystem.HasUnsavedChanges);
  }

  [Theory]
  [InlineData("/code/machine", null, null, "machine")]
  [InlineData(null, "../shared", null, "shared")]
  [InlineData("/code/machine", "../shared", null, "machine")]
  [InlineData("/code/machine", "../shared", CodeLocationSource.Machine, "machine")]
  [InlineData("/code/machine", "../shared", CodeLocationSource.Shared, "shared")]
  [InlineData("/code/machine", null, CodeLocationSource.Shared, "machine")]
  [InlineData(null, null, null, null)]
  public void CodeLocation_UsesThePickedSource_OrWhicheverExists_ResolvingSharedAgainstTheFolder(
    string? machinePath,
    string? sharedPath,
    CodeLocationSource? pickedSource,
    string? expectedSource)
  {
    // Given
    string folderPath = Path.GetFullPath("/systems/shop");
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.SetSharedCodeLocation(sharedPath);
    MachineCodeLocation machine = new MachineCodeLocation(machinePath, pickedSource);

    // When
    OpenSystem openSystem = new OpenSystem(system, folderPath, CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), Editor.Desktop(), machine);

    // Then
    string? expected = expectedSource switch
    {
      "machine" => machinePath,
      "shared" => Path.GetFullPath(Path.Combine(folderPath, sharedPath!)),
      _ => null,
    };

    Assert.Equal(expected, openSystem.CodeLocation);
  }

  [Fact]
  public void Apply_RaisesChangedWithTheAppliedChange()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ChangeForTest change = new ChangeForTest(false);
    ISystemChange? raisedChange = null;
    openSystem.Changed += (sender, args) => raisedChange = args.Change;

    // When
    openSystem.Apply(change);

    // Then
    Assert.Same(change, raisedChange);
  }

  [Fact]
  public async Task Save_RaisesChangedWithNoChange()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new ChangeForTest(false));
    List<SystemChangedEventArgs> raised = new List<SystemChangedEventArgs>();
    openSystem.Changed += (sender, args) => raised.Add(args);

    // When
    await openSystem.Save("/systems/shop");

    // Then
    Assert.NotEmpty(raised);
    Assert.All(raised, args => Assert.Null(args.Change));
  }

  [Fact]
  public async Task SetMachineCodeLocation_RaisesChangedWithNoChange()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    List<SystemChangedEventArgs> raised = new List<SystemChangedEventArgs>();
    openSystem.Changed += (sender, args) => raised.Add(args);

    // When
    await openSystem.SetMachineCodeLocation("/code/shop");

    // Then
    SystemChangedEventArgs args = Assert.Single(raised);
    Assert.Null(args.Change);
  }

  [Fact]
  public void CodePathFor_AFullPathInsideTheCodeLocation_IsMadeRelative()
  {
    // Given
    string codeLocation = Path.GetFullPath("/code/shop");
    OpenSystem openSystem = NewOpenSystemWithCodeLocation(codeLocation);
    string fullPath = Path.Combine(codeLocation, "src", "Orders.Api", "Orders.Api.csproj");

    // When
    CodePath codePath = openSystem.CodePathFor(fullPath);

    // Then
    Assert.Equal("src/Orders.Api/Orders.Api.csproj", codePath.Value);
  }

  [Fact]
  public void CodePathFor_ARelativePath_IsKept()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithCodeLocation(Path.GetFullPath("/code/shop"));

    // When
    CodePath codePath = openSystem.CodePathFor("src/Orders.Api");

    // Then
    Assert.Equal("src/Orders.Api", codePath.Value);
  }

  [Fact]
  public void CodePathFor_APathOutsideTheCodeLocation_IsRefused()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithCodeLocation(Path.GetFullPath("/code/shop"));
    string outside = Path.GetFullPath("/code/other/src");

    // When / Then
    Assert.Throws<DomainRuleException>(() => openSystem.CodePathFor(outside));
  }

  [Fact]
  public void CodePathFor_WithNoCodeLocation_IsRefused()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();

    // When / Then
    Assert.Throws<DomainRuleException>(() => openSystem.CodePathFor("src/Orders.Api"));
  }

  [Fact]
  public void CodePathFor_APathThatDoesNotExist_IsAccepted()
  {
    // Given
    string codeLocation = Path.GetFullPath("/no-such-folder/shop");
    OpenSystem openSystem = NewOpenSystemWithCodeLocation(codeLocation);
    string fullPath = Path.Combine(codeLocation, "not-written-yet");

    // When
    CodePath codePath = openSystem.CodePathFor(fullPath);

    // Then
    Assert.Equal("not-written-yet", codePath.Value);
  }

  [Fact]
  public void Apply_TakesTheEditLockAsItsEditor()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    OpenSystem openSystem = NewSavedOpenSystem(lockStore);

    // When
    openSystem.Apply(new ChangeForTest(false));

    // Then
    EditLockRecord? record = lockStore.RecordIn(SavedFolderPath);
    Assert.Equal(openSystem.Editor.Id, record?.HolderId);
    Assert.Equal(EditLockRecord.DesktopHolder, record?.Holder);
  }

  [Fact]
  public void Apply_WhenAnotherAppHoldsTheLock_ThrowsAndChangesNothing()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    EditLockRecord session = new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", clock.Now, clock.Now);
    lockStore.Put(SavedFolderPath, session);
    OpenSystem openSystem = NewSavedOpenSystem(lockStore, clock);
    ChangeForTest change = new ChangeForTest(false);

    // When / Then
    Assert.Throws<EditLockedException>(() => openSystem.Apply(change));
    Assert.False(change.WasApplied);
    Assert.Empty(openSystem.PendingChanges);
    Assert.Same(session, lockStore.RecordIn(SavedFolderPath));
  }

  [Fact]
  public void Apply_WhenTheFolderChangedSinceItWasLoaded_ReadsItAgainFirst()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SoftwareSystem saved = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    SoftwareSystem savedByOtherApp = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    savedByOtherApp.AddComponent(ItemId.Parse("billing"), "Billing", null);
    store.PutSystem(SavedFolderPath, savedByOtherApp);
    FolderStamp loadedStamp = FolderStamp.Of(new[] { new FolderStampEntry("shop.vas", 10, DateTime.UnixEpoch) });
    FolderStamp newStamp = FolderStamp.Of(new[] { new FolderStampEntry("shop.vas", 20, DateTime.UnixEpoch) });
    store.ScriptStamps(newStamp);
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings());
    OpenSystem openSystem = new OpenSystem(saved, SavedFolderPath, ports, Editor.Desktop(), null, loadedStamp);

    // When
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));

    // Then
    Assert.Equal(new[] { "billing", "orders" }, openSystem.System.Components.Select(component => component.Id.Value));
    Assert.Equal(newStamp, openSystem.LoadedStamp);
  }

  [Fact]
  public async Task Save_AsADesktopOrOneOffCommand_LetsGoOfTheLock()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    OpenSystem openSystem = NewSavedOpenSystem(lockStore);
    openSystem.Apply(new ChangeForTest(false));
    bool wasHeld = lockStore.RecordIn(SavedFolderPath) is not null;

    // When
    await openSystem.Save(null);

    // Then
    Assert.True(wasHeld);
    Assert.Null(lockStore.RecordIn(SavedFolderPath));
  }

  [Fact]
  public async Task Save_InASession_KeepsTheLockAndRefreshesItsLastActivity()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    DateTimeOffset started = clock.Now;
    lockStore.Put(SavedFolderPath, new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", started, started));
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, clock);
    OpenSystem openSystem = new OpenSystem(system, SavedFolderPath, ports, Editor.Session("session-1"));
    openSystem.Apply(new ChangeForTest(false));
    clock.Advance(TimeSpan.FromMinutes(3));

    // When
    await openSystem.Save(null);

    // Then
    EditLockRecord? record = lockStore.RecordIn(SavedFolderPath);
    Assert.Equal("session-1", record?.HolderId);
    Assert.Equal(started, record?.Since);
    Assert.Equal(clock.Now, record?.LastActivity);
  }

  [Fact]
  public void TakeOverEditLock_BreaksASessionsLock_AndRefusesADesktopsOrCommands()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    OpenSystem openSystem = NewSavedOpenSystem(lockStore, clock);
    int timesChanged = 0;
    openSystem.Changed += (sender, args) => timesChanged++;
    EditLockRecord session = new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", clock.Now, clock.Now);
    EditLockRecord otherDesktop = new EditLockRecord(EditLockRecord.DesktopHolder, "desktop-2", "laptop", clock.Now, clock.Now);
    EditLockRecord command = new EditLockRecord(EditLockRecord.CommandHolder, "command-1", "build-box", clock.Now, clock.Now);

    // When
    lockStore.Put(SavedFolderPath, session);
    openSystem.TakeOverEditLock();
    EditLockRecord? afterSession = lockStore.RecordIn(SavedFolderPath);
    lockStore.Put(SavedFolderPath, otherDesktop);
    Assert.Throws<DomainRuleException>(() => openSystem.TakeOverEditLock());
    lockStore.Put(SavedFolderPath, command);
    Assert.Throws<DomainRuleException>(() => openSystem.TakeOverEditLock());

    // Then
    Assert.Equal(openSystem.Editor.Id, afterSession?.HolderId);
    Assert.Equal(1, timesChanged);
    Assert.Same(command, lockStore.RecordIn(SavedFolderPath));
  }

  [Fact]
  public void WhileTheDesktopHoldsTheLock_EachHeartbeatRefreshesItsLastActivity()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    FakeHeartbeat heartbeat = new FakeHeartbeat();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, clock, heartbeat: heartbeat);
    OpenSystem openSystem = new OpenSystem(system, SavedFolderPath, ports, Editor.Desktop());
    openSystem.Apply(new ChangeForTest(false));
    clock.Advance(TimeSpan.FromSeconds(OpenSystem.HeartbeatSeconds));

    // When
    heartbeat.Tick();

    // Then
    Assert.Equal(new[] { TimeSpan.FromSeconds(OpenSystem.HeartbeatSeconds) }, heartbeat.Intervals);
    Assert.Equal(clock.Now, lockStore.RecordIn(SavedFolderPath)?.LastActivity);
  }

  [Fact]
  public void WhenTheFolderIsTouched_ReReadsTheLock_AndRaisesChangedIfTheHolderChanged()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, clock, watcher);
    OpenSystem openSystem = new OpenSystem(system, SavedFolderPath, ports, Editor.Desktop());
    int timesChanged = 0;
    openSystem.Changed += (sender, args) => timesChanged++;
    bool couldEditBefore = openSystem.CanEdit;

    // When
    lockStore.Put(SavedFolderPath, new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", clock.Now, clock.Now));
    watcher.Touch(SavedFolderPath);
    watcher.Touch(SavedFolderPath);

    // Then
    Assert.True(couldEditBefore);
    Assert.False(openSystem.CanEdit);
    Assert.Equal(1, timesChanged);
  }

  [Fact]
  public void Close_LetsGoOfTheLockAndStopsWatching()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    FakeHeartbeat heartbeat = new FakeHeartbeat();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, null, watcher, heartbeat);
    OpenSystem openSystem = new OpenSystem(system, SavedFolderPath, ports, Editor.Desktop());
    openSystem.Apply(new ChangeForTest(false));
    bool wasWatching = watcher.WatchedPaths.Contains(SavedFolderPath);

    // When
    openSystem.Close();

    // Then
    Assert.True(wasWatching);
    Assert.Null(lockStore.RecordIn(SavedFolderPath));
    Assert.Empty(watcher.WatchedPaths);
    Assert.False(heartbeat.IsRunning);
  }

  [Fact]
  public async Task Close_InASession_KeepsTheLockUntilTheSessionEnds()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    EditLockRecord session = new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", clock.Now, clock.Now);
    lockStore.Put(SavedFolderPath, session);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, clock);
    OpenSystem openSystem = new OpenSystem(system, SavedFolderPath, ports, Editor.Session("session-1"));
    openSystem.Apply(new ChangeForTest(false));
    await openSystem.Save(null);

    // When
    openSystem.Close();

    // Then
    Assert.Equal("session-1", lockStore.RecordIn(SavedFolderPath)?.HolderId);
  }

  [Fact]
  public void WhenTheFolderChanges_WithNoUnsavedWork_ReloadsAndRaisesFolderChanged()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    SoftwareSystem saved = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    SoftwareSystem savedByOtherApp = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    savedByOtherApp.AddComponent(ItemId.Parse("billing"), "Billing", null);
    store.PutSystem(SavedFolderPath, savedByOtherApp);
    store.ScriptStamps(StampOfSize(20));
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings(), folderWatcher: watcher);
    OpenSystem openSystem = new OpenSystem(saved, SavedFolderPath, ports, Editor.Desktop(), null, StampOfSize(10));
    int timesFolderChanged = 0;
    int timesChanged = 0;
    openSystem.FolderChanged += (sender, args) => timesFolderChanged++;
    openSystem.Changed += (sender, args) => timesChanged++;

    // When
    watcher.Touch(SavedFolderPath);

    // Then
    Assert.Same(savedByOtherApp, openSystem.System);
    Assert.Equal(StampOfSize(20), openSystem.LoadedStamp);
    Assert.Equal(1, timesFolderChanged);
    Assert.Equal(1, timesChanged);
  }

  [Fact]
  public void WhenTheFolderChanges_WithUnsavedWork_KeepsIt()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    SoftwareSystem saved = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    store.PutSystem(SavedFolderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings(), folderWatcher: watcher);
    OpenSystem openSystem = new OpenSystem(saved, SavedFolderPath, ports, Editor.Desktop(), null, FolderStamp.Empty);
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    store.ScriptStamps(StampOfSize(20));
    int timesFolderChanged = 0;
    openSystem.FolderChanged += (sender, args) => timesFolderChanged++;

    // When
    watcher.Touch(SavedFolderPath);

    // Then
    Assert.Same(saved, openSystem.System);
    Assert.True(openSystem.HasUnsavedChanges);
    Assert.Equal(0, timesFolderChanged);
    Assert.Equal(0, store.LoadCount);
  }

  [Fact]
  public async Task WhenTheSettingsFileChanges_ReReadsThisMachinesCodeLocationAndRaisesChanged()
  {
    // Given
    FakeCodeLocationSettings settings = new FakeCodeLocationSettings();
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    string settingsFolder = "/home/me/.config/VizArchitect";
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), settings, folderWatcher: watcher) with { SettingsFolderPath = settingsFolder };
    OpenSystem openSystem = new OpenSystem(system, SavedFolderPath, ports, Editor.Desktop());
    int timesChanged = 0;
    openSystem.Changed += (sender, args) => timesChanged++;

    // When
    await settings.SetPath(SavedFolderPath, "/code/shop");
    watcher.Touch(settingsFolder);

    // Then
    Assert.Equal("/code/shop", openSystem.CodeLocation);
    Assert.Equal(1, timesChanged);
  }

  private static FolderStamp StampOfSize(long size)
  {
    return FolderStamp.Of(new[] { new FolderStampEntry("shop.vas", size, DateTime.UnixEpoch) });
  }

  private static OpenSystem NewSavedOpenSystem(FakeEditLockStore lockStore, FakeClock? clock = null)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, clock);
    return new OpenSystem(system, SavedFolderPath, ports, Editor.Desktop());
  }

  private static OpenSystem NewOpenSystemWithCodeLocation(string codeLocation)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    MachineCodeLocation machine = new MachineCodeLocation(codeLocation, null);
    return new OpenSystem(system, null, CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), Editor.Desktop(), machine);
  }

  private static OpenSystem NewOpenSystem()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeCodeLocationSettings settings = new FakeCodeLocationSettings();
    return new OpenSystem(system, null, CorePorts.With(store, settings), Editor.Desktop());
  }

  /// <summary>
  /// A stand-in change, so these tests don't depend on any real change. It records being applied,
  /// or breaks a rule when told to.
  /// </summary>
  private sealed class ChangeForTest : ISystemChange
  {
    private readonly bool shouldBreakARule;

    public ChangeForTest(bool shouldBreakARule)
    {
      this.shouldBreakARule = shouldBreakARule;
    }

    public bool WasApplied { get; private set; }

    public IReadOnlyList<ItemRef> FilesToWrite { get; } = new[] { ItemRef.TheSystem };

    public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

    public ChangeSummary? Summary { get; } = null;

    public void ApplyTo(SoftwareSystem system)
    {
      if (shouldBreakARule)
      {
        throw new DomainRuleException("Broken on purpose.");
      }

      WasApplied = true;
    }
  }

  [Fact]
  public async Task Save_AfterGenerate_PassesCodeAndPackageFilesToTheStore()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(ordersId, "Orders", null);
    system.AddBuildUnit(ordersId, apiId, "API", null, null);
    OpenSystem openSystem = new OpenSystem(system, "/systems/shop", CorePorts.With(store, new FakeCodeLocationSettings()), Editor.Desktop());
    CodeNode service = new CodeNode(CodeKey.Parse("T:Api.Service"), CodeNodeKind.Type, "«class»", "Service", null, null);
    LinkEnd source = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForBuildUnit(ordersId, apiId), service.Key);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForPackage("json@1.0.0"), CodeKey.Parse("T:Json.Convert"));
    Integration call = new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
    CodeNode convert = new CodeNode(CodeKey.Parse("T:Json.Convert"), CodeNodeKind.Type, "«class»", "Convert", null, null);
    ReadOutcome outcome = ReadOutcome.Read(ordersId, apiId, new[] { service }, new[] { call }, Array.Empty<LinkEnd>());
    ExternalPackage package = new ExternalPackage("Json", "1.0.0", false, new[] { convert });
    openSystem.Apply(new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, new[] { package }, DateTimeOffset.Now));

    // When
    await openSystem.Save(null);

    // Then
    IReadOnlyList<ItemRef> written = Assert.Single(store.SaveCalls).FilesToWrite;
    Assert.Contains(ItemRef.ForBuildUnitCode(ordersId, apiId), written);
    Assert.Contains(ItemRef.ForExternalPackage("json@1.0.0"), written);
  }
}
