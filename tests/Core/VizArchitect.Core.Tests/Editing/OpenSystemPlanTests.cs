using VizArchitect.CodePort;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Core.Tests.Planning;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing;

public class OpenSystemPlanTests
{
  private const string SavedFolderPath = "/systems/shop";

  [Fact]
  public void OpenPlan_SetsOpenPlanIdAndRaisesChanged()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), null);
    int timesChanged = 0;
    openSystem.Changed += (sender, args) => timesChanged++;

    // When
    openSystem.OpenPlan(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")));

    // Then
    Assert.Equal(ItemId.Parse("cache"), openSystem.OpenPlanId);
    Assert.Equal(1, timesChanged);
  }

  [Fact]
  public void OpenPlan_WithNoSuchPlan_Throws()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), null);

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => openSystem.OpenPlan(PlanPlace.InPlansFolderFor(ItemId.Parse("other"))));

    // Then
    Assert.Contains("other", exception.Message);
    Assert.Null(openSystem.OpenPlanId);
  }

  [Fact]
  public void ClosePlan_ClearsIt()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), null);
    openSystem.OpenPlan(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")));
    int timesChanged = 0;
    openSystem.Changed += (sender, args) => timesChanged++;

    // When
    openSystem.ClosePlan();

    // Then
    Assert.Null(openSystem.OpenPlanId);
    Assert.Equal(1, timesChanged);
  }

  [Fact]
  public void RemovingTheOpenPlan_ClosesIt()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), null);
    openSystem.OpenPlan(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")));

    // When
    openSystem.Apply(new DeletePlanChange(PlanPlace.InPlansFolderFor(ItemId.Parse("cache"))));

    // Then
    Assert.Null(openSystem.OpenPlanId);
  }

  [Fact]
  public void DiscardUnsavedChanges_DropsPendingChangesReloadsTheFolderAndLetsGoOfTheLock()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeEditLockStore lockStore = new FakeEditLockStore();
    SoftwareSystem saved = SystemWithPlan();
    store.PutSystem(SavedFolderPath, saved);
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), SavedFolderPath, store, lockStore);
    openSystem.Apply(new DeletePlanChange(PlanPlace.InPlansFolderFor(ItemId.Parse("cache"))));
    bool tookTheLock = lockStore.RecordIn(SavedFolderPath) is not null;
    int timesChanged = 0;
    openSystem.Changed += (sender, args) => timesChanged++;

    // When
    openSystem.DiscardUnsavedChanges();

    // Then
    Assert.True(tookTheLock);
    Assert.False(openSystem.HasUnsavedChanges);
    Assert.Same(saved, openSystem.System);
    Assert.Null(lockStore.RecordIn(SavedFolderPath));
    Assert.Equal(1, timesChanged);
  }

  [Fact]
  public void DiscardUnsavedChanges_KeepsTheOpenPlanWhenItStillExists()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.PutSystem(SavedFolderPath, SystemWithPlan());
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), SavedFolderPath, store);
    openSystem.OpenPlan(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")));
    openSystem.Apply(new StartPlanChange(ItemId.Parse("later"), "Later", null, Array.Empty<string>(), openSystem.Clock));

    // When
    openSystem.DiscardUnsavedChanges();

    // Then
    Assert.Equal(ItemId.Parse("cache"), openSystem.OpenPlanId);
  }

  [Fact]
  public void DiscardUnsavedChanges_OnASystemNeverSaved_DoesNothing()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), null, store);
    openSystem.Apply(new DeletePlanChange(PlanPlace.InPlansFolderFor(ItemId.Parse("cache"))));

    // When
    openSystem.DiscardUnsavedChanges();

    // Then
    Assert.True(openSystem.HasUnsavedChanges);
    Assert.Equal(0, store.LoadCount);
  }

  [Fact]
  public void PlannedView_WithAPlanOpen_IsRebuiltOnChanged()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), null);
    openSystem.OpenPlan(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")));
    PlannedSystem? before = openSystem.PlannedView;
    PlanEdit edit = new PlanEdit(
      PlanEditKind.Add,
      PlanItemRef.ForComponent(ItemId.Parse("cache-store")),
      new Dictionary<string, string?> { [PlanFields.Name] = "Cache store" });

    // When
    openSystem.Apply(new SetPlanEntryChange(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")), edit, openSystem.Clock));

    // Then
    Assert.NotNull(before);
    Assert.Empty(before.Shown.Components);
    Assert.Contains(openSystem.PlannedView!.Shown.Components, component => component.Name == "Cache store");
    Assert.Empty(openSystem.System.Components);
  }

  [Fact]
  public void PlannedView_WithPlanningHelpInThePorts_MarksCallersOfAParameterChange()
  {
    // Given
    PlanningHelpFinder help = new PlanningHelpFinder(new ICodePlanningHelp[] { new FakeCodePlanningHelp() });
    OpenSystem openSystem = FollowShopWithPlanOpen(help);
    string parametersField = PlanFields.DetailPrefix + FakeCodePlanningHelp.ParametersField;

    // When
    EditLoad(openSystem, parametersField, "int id");

    // Then
    Assert.True(openSystem.PlannedView!.StatusOf(FollowPlans.RunPlace).Has(PlanStatus.Modified));
  }

  [Fact]
  public void PlannedView_WithNoPlanningHelp_MarksCallersOfARenameOnly()
  {
    // Given
    OpenSystem parametersChanged = FollowShopWithPlanOpen(null);
    OpenSystem renamed = FollowShopWithPlanOpen(null);
    string parametersField = PlanFields.DetailPrefix + FakeCodePlanningHelp.ParametersField;

    // When
    EditLoad(parametersChanged, parametersField, "int id");
    EditLoad(renamed, PlanFields.Name, "Fetch()");

    // Then
    Assert.False(parametersChanged.PlannedView!.StatusOf(FollowPlans.RunPlace).Has(PlanStatus.Modified));
    Assert.True(renamed.PlannedView!.StatusOf(FollowPlans.RunPlace).Has(PlanStatus.Modified));
  }

  // The follow shop, with plan "cache" open and these ports' planning help.
  private static OpenSystem FollowShopWithPlanOpen(PlanningHelpFinder? help)
  {
    SoftwareSystem system = FollowPlans.Shop();
    system.AddPlan(ItemId.Parse("cache"), "Add a cache", null, Array.Empty<string>(), FakeClock.AtTen().Now);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), planningHelp: help);
    OpenSystem openSystem = new OpenSystem(system, null, ports, Editor.Desktop());
    openSystem.OpenPlan(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")));
    return openSystem;
  }

  private static void EditLoad(OpenSystem openSystem, string field, string value)
  {
    PlanEdit edit = new PlanEdit(PlanEditKind.Edit, FollowPlans.LoadPlace, new Dictionary<string, string?> { [field] = value });
    openSystem.Apply(new SetPlanEntryChange(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")), edit, openSystem.Clock));
  }

  [Fact]
  public void PlannedView_WithNoPlanOpen_IsNull()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), null);
    openSystem.OpenPlan(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")));

    // When
    openSystem.ClosePlan();

    // Then
    Assert.Null(openSystem.PlannedView);
  }

  [Fact]
  public void PlannedView_AfterGeneratingCode_FlagsWhatNoLongerLinesUp()
  {
    // Given
    ItemId orders = ItemId.Parse("orders");
    ItemId api = ItemId.Parse("api");
    CodeKey cart = CodeKey.Parse("T:Shop.Cart");
    SoftwareSystem system = SystemWithPlan();
    system.AddComponent(orders, "Orders", null);
    system.AddBuildUnit(orders, api, "Api", null, null);
    OpenSystem openSystem = NewOpenSystem(system, null);
    openSystem.OpenPlan(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")));
    PlanEdit edit = new PlanEdit(
      PlanEditKind.Add,
      PlanItemRef.ForCode(ItemKind.Type, CodeOwner.ForBuildUnit(orders, api), cart),
      new Dictionary<string, string?> { [PlanFields.Name] = "Cart", [PlanFields.KindLabel] = "«class»" });
    openSystem.Apply(new SetPlanEntryChange(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")), edit, openSystem.Clock));
    CodeNode cartNode = new CodeNode(cart, CodeNodeKind.Type, "«class»", "Cart", null, null);
    ReadOutcome outcome = ReadOutcome.Read(orders, api, new[] { cartNode }, Array.Empty<Integration>(), Array.Empty<LinkEnd>());

    // When
    openSystem.Apply(new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, Array.Empty<ExternalPackage>(), FakeClock.AtTen().Now));

    // Then
    PlanFlag flag = Assert.Single(openSystem.PlannedView!.Flags);
    Assert.Equal(OverlayMerge.AlreadyInCodeReason, flag.Reason);
    Assert.Single(openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(ItemId.Parse("cache"))).Entries);
  }

  [Fact]
  public void StartPlan_SameIdInThePlansFolder_IsRefused()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), null);
    PlanPlace place = PlanPlace.InPlansFolder("cache-again.vap");
    StartPlanChange change = new StartPlanChange(ItemId.Parse("cache"), "Cache again", null, Array.Empty<string>(), openSystem.Clock, place);

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => openSystem.Apply(change));

    // Then
    string expected = string.Format(SoftwareSystem.PlanIdTakenReasonFormat, "cache", "cache.vap");
    Assert.Equal(expected, exception.Message);
    Assert.Single(openSystem.System.Plans);
  }

  [Fact]
  public async Task OpenPlanFile_Elsewhere_IsNotedAsRecent()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeRecentPlans recentPlans = new FakeRecentPlans();
    string folderPath = Path.GetFullPath(SavedFolderPath);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    store.PutSystem(folderPath, system);
    string planFile = Path.GetFullPath("/archive/payments.vap");
    DateTimeOffset startedAt = FakeClock.AtTen().Now;
    store.PutPlanFile(planFile, new Plan(ItemId.Parse("payments"), "Payments", null, Array.Empty<string>(), startedAt, startedAt));
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings(), recentPlans: recentPlans);
    OpenSystem openSystem = new OpenSystem(system, folderPath, ports, Editor.Desktop());

    // When
    await openSystem.OpenPlanFile(planFile);

    // Then
    string systemFilePath = Path.Combine(folderPath, "shop.vas");
    Assert.Equal(new[] { planFile }, await recentPlans.For(systemFilePath));
  }

  [Fact]
  public async Task Save_APlanStartedElsewhere_IsNotedAsRecent()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeRecentPlans recentPlans = new FakeRecentPlans();
    string folderPath = Path.GetFullPath(SavedFolderPath);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    store.PutSystem(folderPath, system);
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings(), recentPlans: recentPlans);
    OpenSystem openSystem = new OpenSystem(system, folderPath, ports, Editor.Desktop());
    string planFile = Path.GetFullPath("/archive/payments.vap");
    PlanPlace place = PlanPlace.AtFile(planFile);
    openSystem.Apply(new StartPlanChange(ItemId.Parse("payments"), "Payments", null, Array.Empty<string>(), openSystem.Clock, place));

    // When
    await openSystem.Save(null);

    // Then
    string systemFilePath = Path.Combine(folderPath, "shop.vas");
    Assert.Equal(new[] { planFile }, await recentPlans.For(systemFilePath));
  }

  [Fact]
  public async Task DeletePlan_Elsewhere_ForgetsItFromRecent()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeRecentPlans recentPlans = new FakeRecentPlans();
    string folderPath = Path.GetFullPath(SavedFolderPath);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    string planFile = Path.GetFullPath("/archive/payments.vap");
    PlanPlace place = PlanPlace.AtFile(planFile);
    DateTimeOffset startedAt = FakeClock.AtTen().Now;
    system.AddPlan(ItemId.Parse("payments"), "Payments", null, Array.Empty<string>(), startedAt, place);
    store.PutSystem(folderPath, system);
    string systemFilePath = Path.Combine(folderPath, "shop.vas");
    await recentPlans.Note(systemFilePath, planFile);
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings(), recentPlans: recentPlans);
    OpenSystem openSystem = new OpenSystem(system, folderPath, ports, Editor.Desktop());
    openSystem.Apply(new DeletePlanChange(place));

    // When
    await openSystem.Save(null);

    // Then
    Assert.Empty(await recentPlans.For(systemFilePath));
  }

  [Fact]
  public async Task SavePlanAs_WritesThePlanAtTheNewFile_AndKeepsTheOldFile()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string folderPath = Path.GetFullPath(SavedFolderPath);
    SoftwareSystem system = SystemWithPlan();
    store.PutSystem(folderPath, system);
    OpenSystem openSystem = NewOpenSystem(system, folderPath, store);
    PlanPlace oldPlace = PlanPlace.InPlansFolderFor(ItemId.Parse("cache"));
    openSystem.OpenPlan(oldPlace);
    openSystem.Apply(new EditPlanChange(oldPlace, ItemId.Parse("cache"), "Add a bigger cache", null, Array.Empty<string>(), openSystem.Clock));
    string planFile = Path.GetFullPath("/archive/cache.vap");

    // When
    await openSystem.SavePlanAs(planFile, null);

    // Then
    FakeSystemFolderStore.SaveCall save = Assert.Single(store.SaveCalls);
    Assert.Contains(ItemRef.ForPlan(PlanPlace.AtFile(planFile)), save.FilesToWrite);
    Assert.Empty(save.FilesToDelete);
  }

  [Fact]
  public async Task SavePlanAs_KeepsThePlanOpenAtItsNewFile()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string folderPath = Path.GetFullPath(SavedFolderPath);
    SoftwareSystem system = SystemWithPlan();
    store.PutSystem(folderPath, system);
    OpenSystem openSystem = NewOpenSystem(system, folderPath, store);
    openSystem.OpenPlan(PlanPlace.InPlansFolderFor(ItemId.Parse("cache")));
    string planFile = Path.GetFullPath("/archive/cache.vap");

    // When
    await openSystem.SavePlanAs(planFile, null);

    // Then
    Assert.Equal(PlanPlace.AtFile(planFile), openSystem.OpenPlanPlace);
  }

  [Fact]
  public async Task SavePlanAs_WriteFails_KeepsThePlanOpenAtItsOldFile()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.SaveFailure = new IOException("The disk is full.");
    string folderPath = Path.GetFullPath(SavedFolderPath);
    SoftwareSystem system = SystemWithPlan();
    store.PutSystem(folderPath, system);
    OpenSystem openSystem = NewOpenSystem(system, folderPath, store);
    PlanPlace oldPlace = PlanPlace.InPlansFolderFor(ItemId.Parse("cache"));
    openSystem.OpenPlan(oldPlace);
    string planFile = Path.GetFullPath("/archive/cache.vap");

    // When
    Task saving = openSystem.SavePlanAs(planFile, null);

    // Then
    await Assert.ThrowsAsync<IOException>(() => saving);
    Assert.Equal(oldPlace, openSystem.OpenPlanPlace);
  }

  [Fact]
  public async Task SavePlanAs_IntoThePlansFolderNextToTheSameId_IsRefused()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string folderPath = Path.GetFullPath(SavedFolderPath);
    SoftwareSystem system = SystemWithPlan();
    PlanPlace elsewhere = PlanPlace.AtFile(Path.GetFullPath("/archive/cache.vap"));
    system.AddPlan(ItemId.Parse("cache"), "Archived cache", null, Array.Empty<string>(), FakeClock.AtTen().Now, elsewhere);
    store.PutSystem(folderPath, system);
    OpenSystem openSystem = NewOpenSystem(system, folderPath, store);
    openSystem.OpenPlan(elsewhere);
    string planFile = Path.Combine(folderPath, PlanPlace.PlansFolderName, "cache-copy.vap");

    // When
    Task saving = openSystem.SavePlanAs(planFile, null);

    // Then
    DomainRuleException refused = await Assert.ThrowsAsync<DomainRuleException>(() => saving);
    Assert.Contains("\"cache\"", refused.Message);
  }

  [Fact]
  public async Task OpenPlanFileElsewhere_FileTouchedByAnotherApp_Reloads()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    string folderPath = Path.GetFullPath(SavedFolderPath);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    store.PutSystem(folderPath, system);
    string planFile = Path.GetFullPath("/archive/payments.vap");
    DateTimeOffset startedAt = FakeClock.AtTen().Now;
    store.PutPlanFile(planFile, new Plan(ItemId.Parse("payments"), "Payments", null, Array.Empty<string>(), startedAt, startedAt));
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings(), folderWatcher: watcher);
    OpenSystem openSystem = new OpenSystem(system, folderPath, ports, Editor.Desktop(), null, FolderStamp.Empty);
    await openSystem.OpenPlanFile(planFile);
    TaskCompletionSource folderChanged = new TaskCompletionSource();
    openSystem.FolderChanged += (sender, args) => folderChanged.TrySetResult();
    FolderStamp written = FolderStamp.Of(new[] { new FolderStampEntry(planFile, 20, DateTime.UnixEpoch) });
    store.ScriptStamps(written);

    // When
    watcher.Touch(planFile);
    await folderChanged.Task.WaitAsync(TimeSpan.FromSeconds(5));

    // Then
    Assert.Equal(written, openSystem.LoadedStamp);
  }

  [Fact]
  public async Task OpenAnotherPlan_StopsWatchingTheOldFile()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    string folderPath = Path.GetFullPath(SavedFolderPath);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    store.PutSystem(folderPath, system);
    DateTimeOffset startedAt = FakeClock.AtTen().Now;
    string paymentsFile = Path.GetFullPath("/archive/payments.vap");
    store.PutPlanFile(paymentsFile, new Plan(ItemId.Parse("payments"), "Payments", null, Array.Empty<string>(), startedAt, startedAt));
    string refundsFile = Path.GetFullPath("/archive/refunds.vap");
    store.PutPlanFile(refundsFile, new Plan(ItemId.Parse("refunds"), "Refunds", null, Array.Empty<string>(), startedAt, startedAt));
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings(), folderWatcher: watcher);
    OpenSystem openSystem = new OpenSystem(system, folderPath, ports, Editor.Desktop());
    await openSystem.OpenPlanFile(paymentsFile);

    // When
    await openSystem.OpenPlanFile(refundsFile);

    // Then
    Assert.Equal(new[] { folderPath, refundsFile }, watcher.WatchedPaths);
  }

  [Fact]
  public async Task SettingsFolderTouched_RecentPlansChanged_ReloadsTheList()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeRecentPlans recentPlans = new FakeRecentPlans();
    FakeFolderWatcher watcher = new FakeFolderWatcher();
    string settingsFolder = "/home/me/.config/VizArchitect";
    string folderPath = Path.GetFullPath(SavedFolderPath);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    store.PutSystem(folderPath, system);
    string planFile = Path.GetFullPath("/archive/payments.vap");
    DateTimeOffset startedAt = FakeClock.AtTen().Now;
    store.PutPlanFile(planFile, new Plan(ItemId.Parse("payments"), "Payments", null, Array.Empty<string>(), startedAt, startedAt));
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings(), folderWatcher: watcher, recentPlans: recentPlans) with { SettingsFolderPath = settingsFolder };
    OpenSystem openSystem = new OpenSystem(system, folderPath, ports, Editor.Desktop(), null, FolderStamp.Empty);
    TaskCompletionSource folderChanged = new TaskCompletionSource();
    openSystem.FolderChanged += (sender, args) => folderChanged.TrySetResult();
    string systemFilePath = Path.Combine(folderPath, "shop.vas");
    await recentPlans.Note(systemFilePath, planFile);

    // When
    watcher.Touch(settingsFolder);
    await folderChanged.Task.WaitAsync(TimeSpan.FromSeconds(5));

    // Then
    Assert.True(openSystem.System.HasPlanAt(PlanPlace.AtFile(planFile)));
  }

  private static SoftwareSystem SystemWithPlan()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(ItemId.Parse("cache"), "Add a cache", null, Array.Empty<string>(), FakeClock.AtTen().Now);
    return system;
  }

  [Fact]
  public void IsSystemOf_SystemFileInItsFolder_IsTrue()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), SavedFolderPath);

    // When
    bool isSystemOf = openSystem.IsSystemOf("/systems/shop/shop.vas");

    // Then
    Assert.True(isSystemOf);
  }

  [Fact]
  public void IsSystemOf_SystemFileInAnotherFolder_IsFalse()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), SavedFolderPath);

    // When
    bool isSystemOf = openSystem.IsSystemOf("/systems/billing/billing.vas");

    // Then
    Assert.False(isSystemOf);
  }

  [Fact]
  public void IsSystemOf_PathWithDotDot_IsTrue()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), SavedFolderPath);

    // When
    bool isSystemOf = openSystem.IsSystemOf("/systems/billing/../shop/shop.vas");

    // Then
    Assert.True(isSystemOf);
  }

  [Fact]
  public void IsSystemOf_NeverSaved_IsFalse()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), null);

    // When
    bool isSystemOf = openSystem.IsSystemOf("/systems/shop/shop.vas");

    // Then
    Assert.False(isSystemOf);
  }

  private static OpenSystem NewOpenSystem(
    SoftwareSystem system,
    string? folderPath,
    FakeSystemFolderStore? store = null,
    FakeEditLockStore? lockStore = null)
  {
    OpenSystemPorts ports = CorePorts.With(store ?? new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore);
    return new OpenSystem(system, folderPath, ports, Editor.Desktop());
  }
}
