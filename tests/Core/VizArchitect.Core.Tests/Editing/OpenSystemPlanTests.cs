using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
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
    openSystem.OpenPlan(ItemId.Parse("cache"));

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
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => openSystem.OpenPlan(ItemId.Parse("other")));

    // Then
    Assert.Contains("other", exception.Message);
    Assert.Null(openSystem.OpenPlanId);
  }

  [Fact]
  public void ClosePlan_ClearsIt()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), null);
    openSystem.OpenPlan(ItemId.Parse("cache"));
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
    openSystem.OpenPlan(ItemId.Parse("cache"));

    // When
    openSystem.Apply(new DeletePlanChange(ItemId.Parse("cache")));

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
    openSystem.Apply(new DeletePlanChange(ItemId.Parse("cache")));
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
    openSystem.OpenPlan(ItemId.Parse("cache"));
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
    openSystem.Apply(new DeletePlanChange(ItemId.Parse("cache")));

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
    openSystem.OpenPlan(ItemId.Parse("cache"));
    PlannedSystem? before = openSystem.PlannedView;
    PlanEdit edit = new PlanEdit(
      PlanEditKind.Add,
      PlanItemRef.ForComponent(ItemId.Parse("cache-store")),
      new Dictionary<string, string?> { [PlanFields.Name] = "Cache store" });

    // When
    openSystem.Apply(new SetPlanEntryChange(ItemId.Parse("cache"), edit, openSystem.Clock));

    // Then
    Assert.NotNull(before);
    Assert.Empty(before.Shown.Components);
    Assert.Contains(openSystem.PlannedView!.Shown.Components, component => component.Name == "Cache store");
    Assert.Empty(openSystem.System.Components);
  }

  [Fact]
  public void PlannedView_WithNoPlanOpen_IsNull()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(SystemWithPlan(), null);
    openSystem.OpenPlan(ItemId.Parse("cache"));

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
    openSystem.OpenPlan(ItemId.Parse("cache"));
    PlanEdit edit = new PlanEdit(
      PlanEditKind.Add,
      PlanItemRef.ForCode(ItemKind.Type, CodeOwner.ForBuildUnit(orders, api), cart),
      new Dictionary<string, string?> { [PlanFields.Name] = "Cart", [PlanFields.KindLabel] = "«class»" });
    openSystem.Apply(new SetPlanEntryChange(ItemId.Parse("cache"), edit, openSystem.Clock));
    CodeNode cartNode = new CodeNode(cart, CodeNodeKind.Type, "«class»", "Cart", null, null);
    ReadOutcome outcome = ReadOutcome.Read(orders, api, new[] { cartNode }, Array.Empty<Integration>(), Array.Empty<LinkEnd>());

    // When
    openSystem.Apply(new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, Array.Empty<ExternalPackage>(), FakeClock.AtTen().Now));

    // Then
    PlanFlag flag = Assert.Single(openSystem.PlannedView!.Flags);
    Assert.Equal(OverlayMerge.AlreadyInCodeReason, flag.Reason);
    Assert.Single(openSystem.System.PlanWithId(ItemId.Parse("cache")).Entries);
  }

  private static SoftwareSystem SystemWithPlan()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(ItemId.Parse("cache"), "Add a cache", null, Array.Empty<string>(), FakeClock.AtTen().Now);
    return system;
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
