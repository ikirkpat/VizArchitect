using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanChangesViewModelTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeBoxRef Cart = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Cart"));
  private const string CartProblem = "This already exists in the code.";

  [Fact]
  public void Hide_ThenShow_TogglesIsHidden()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanChangesViewModel changes = NewChanges(openSystem);
    changes.Reload();
    double chosenWidth = 360;
    changes.Width = chosenWidth;
    changes.IsCollapsed = true;

    // When
    changes.HideCommand.Execute(null);
    bool isHiddenAfterHide = changes.IsHidden;
    double shownWidthWhileHidden = changes.ShownWidth;
    changes.ShowCommand.Execute(null);

    // Then
    Assert.True(isHiddenAfterHide);
    Assert.Equal(PlanChangesViewModel.HiddenStripWidth, shownWidthWhileHidden);
    Assert.False(changes.IsHidden);
    Assert.Equal(chosenWidth, changes.ShownWidth);
    Assert.True(changes.IsCollapsed);
    Assert.True(changes.IsShown);
  }

  [Fact]
  public void Reload_BuildsTheTreeWithLabelsAndLooks()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    openSystem.PlanChanges = new[] { SystemChange() };
    PlanChangesViewModel changes = NewChanges(openSystem);

    // When
    changes.Reload();

    // Then
    Assert.True(changes.IsShown);
    PlanChangeItemViewModel system = Assert.Single(changes.Items);
    Assert.Equal("Shop", system.Name);
    Assert.Equal(PlanLook.Changed, system.PlanLook);
    PlanChangeItemViewModel orders = Assert.Single(system.Children);
    Assert.Equal("«component»", orders.KindLabel);
    Assert.Equal("Renamed", orders.PlanStatusText);
    Assert.Equal("renamed from Sales", orders.What);
    PlanChangeItemViewModel cart = Assert.Single(Assert.Single(orders.Children).Children);
    Assert.Equal(PlanLook.New, cart.PlanLook);
    Assert.Equal(CartProblem, cart.Problem);
    Assert.True(cart.HasProblem);
  }

  [Fact]
  public void Header_IsThePlansTitle()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanChangesViewModel changes = NewChanges(openSystem);

    // When
    changes.Reload();

    // Then
    Assert.Equal("Add payments", changes.Header);
  }

  [Fact]
  public void Collapse_HidesTheTree()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanChangesViewModel changes = NewChanges(openSystem);
    changes.Reload();

    // When
    changes.IsCollapsed = true;

    // Then
    Assert.True(changes.IsShown);
    Assert.False(changes.IsTreeShown);
  }

  [Theory]
  [InlineData(false, "Collapse")]
  [InlineData(true, "Expand")]
  public void CollapseButtonText_SaysWhatClickingItDoes(bool isCollapsed, string expected)
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanChangesViewModel changes = NewChanges(openSystem);

    // When
    changes.IsCollapsed = isCollapsed;

    // Then
    Assert.Equal(expected, changes.CollapseButtonText);
  }

  [Fact]
  public void Reload_WithNoPlan_HidesThePanel()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.PlanChanges = new[] { SystemChange() };
    PlanChangesViewModel changes = NewChanges(openSystem);

    // When
    changes.Reload();

    // Then
    Assert.False(changes.IsShown);
    Assert.Empty(changes.Items);
  }

  [Fact]
  public void Entry_Jump_GoesToItsLevelAndSelectsIt()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null, null);
    OpenAPlan(openSystem);
    openSystem.PlanChanges = new[] { SystemChange() };
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.PlanChanges.ViewMode = ChangeListViewMode.Structured;
    map.PlanChanges.Reload();
    PlanChangeItemViewModel api = map.PlanChanges.Items[0].Children[0].Children[0];

    // When
    api.JumpCommand.Execute(null);

    // Then
    ComponentLevelViewModel level = Assert.IsType<ComponentLevelViewModel>(map.Level);
    Assert.Equal(OrdersId, level.ComponentId);
    Assert.Equal(ApiId.Value, level.Selection.SingleBox?.Key);
  }

  [Fact]
  public void Reload_StartsTypesCollapsed_AndTheFilesHoldingThemOpen()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanChangeDto pay = Code(ItemKind.Member, "M:Shop.Cart.Pay", "Pay", "«method»");
    PlanChangeDto cart = Code(ItemKind.Type, "T:Shop.Cart", "Cart", "«class»", pay);
    PlanChangeDto cartFile = Code(ItemKind.CodeFile, "file:Cart.cs", "Cart.cs", "«file»", cart);
    openSystem.PlanChanges = new[] { BuildUnitChange(cartFile) };
    PlanChangesViewModel changes = NewChanges(openSystem);

    // When
    changes.Reload();

    // Then
    PlanChangeItemViewModel api = changes.Items[0];
    PlanChangeItemViewModel file = api.Children[0];
    Assert.True(api.IsExpanded);
    Assert.True(file.IsExpanded);
    Assert.False(file.Children[0].IsExpanded);
  }

  [Fact]
  public void Reload_StartsAFileWithNoTypeChangesCollapsed()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanChangeDto main = Code(ItemKind.Member, "M:Shop.Startup.Main", "Main", "«method»");
    PlanChangeDto programFile = Code(ItemKind.CodeFile, "file:Program.cs", "Program.cs", "«file»", main);
    openSystem.PlanChanges = new[] { BuildUnitChange(programFile) };
    PlanChangesViewModel changes = NewChanges(openSystem);

    // When
    changes.Reload();

    // Then
    Assert.False(changes.Items[0].Children[0].IsExpanded);
  }

  [Fact]
  public void Reload_KeepsWhatTheUserExpanded()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanChangeDto cart = Code(ItemKind.Type, "T:Shop.Cart", "Cart", "«class»");
    PlanChangeDto cartFile = Code(ItemKind.CodeFile, "file:Cart.cs", "Cart.cs", "«file»", cart);
    openSystem.PlanChanges = new[] { BuildUnitChange(cartFile) };
    PlanChangesViewModel changes = NewChanges(openSystem);
    changes.Reload();
    changes.Items[0].Children[0].Children[0].IsExpanded = true;
    changes.Items[0].Children[0].IsExpanded = false;

    // When
    changes.Reload();

    // Then
    PlanChangeItemViewModel file = changes.Items[0].Children[0];
    Assert.False(file.IsExpanded);
    Assert.True(file.Children[0].IsExpanded);
  }

  [Fact]
  public void Reload_AnotherPlan_StartsFromTheDefaults()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanChangeDto cart = Code(ItemKind.Type, "T:Shop.Cart", "Cart", "«class»");
    openSystem.PlanChanges = new[] { BuildUnitChange(cart) };
    PlanChangesViewModel changes = NewChanges(openSystem);
    changes.Reload();
    changes.Items[0].Children[0].IsExpanded = true;
    ItemId otherPlanId = ItemId.Parse("add-refunds");
    openSystem.StartWithPlans(new PlanDto(otherPlanId, "Add refunds", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(otherPlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(otherPlanId));

    // When
    changes.Reload();

    // Then
    Assert.False(changes.Items[0].Children[0].IsExpanded);
  }

  private static PlanChangeDto BuildUnitChange(params PlanChangeDto[] children)
  {
    PlanItemRef item = PlanItemRef.ForBuildUnit(OrdersId, ApiId);
    CodeScopeRef level = CodeScopeRef.ForComponent(OrdersId);
    return Change(item, "Orders API", "«build unit»", PlanStatus.Unchanged, null, level, children);
  }

  private static PlanChangeDto Code(ItemKind kind, string key, string name, string kindLabel, params PlanChangeDto[] children)
  {
    CodeBoxRef box = CodeBoxRef.ForNode(Api, CodeKey.Parse(key));
    PlanItemRef item = PlanItemRef.ForBox(kind, box);
    return Change(item, name, kindLabel, PlanStatus.Modified, null, null, children);
  }

  private static PlanChangeDto SystemChange()
  {
    PlanChangeDto cart = new PlanChangeDto(
      PlanItemRef.ForBox(ItemKind.Type, Cart),
      "Cart",
      "«class»",
      new PlanStatusDto(new[] { PlanStatus.New }, CartProblem),
      null,
      CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api)),
      Cart,
      Array.Empty<PlanChangeDto>());
    PlanChangeDto api = Change(PlanItemRef.ForBuildUnit(OrdersId, ApiId), "Orders API", "«build unit»", PlanStatus.Unchanged, null, CodeScopeRef.ForComponent(OrdersId), cart);
    PlanChangeDto orders = Change(PlanItemRef.ForComponent(OrdersId), "Orders", "«component»", PlanStatus.Renamed, "renamed from Sales", null, api);
    return Change(PlanItemRef.ForSystem(ShopId), "Shop", "«system»", PlanStatus.Modified, null, null, orders);
  }

  private static PlanChangeDto Change(
    PlanItemRef item,
    string name,
    string kind,
    PlanStatus status,
    string? what,
    CodeScopeRef? level,
    params PlanChangeDto[] children)
  {
    PlanStatusDto planStatus = new PlanStatusDto(new[] { status }, null);
    return new PlanChangeDto(item, name, kind, planStatus, what, level, null, children);
  }

  [Fact]
  public async Task PickMode_SetsModeRelaysOutAndNotes()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    openSystem.PlanChanges = new[] { SystemChange() };
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.Mode = ChangeListViewMode.Structured;
    ChangeListModeMemory memory = ChangeListModeMemoryTests.NewMemory(settings, new ScriptedDialogService());
    await memory.Load();
    PlanChangesViewModel changes = NewChanges(openSystem, new ScriptedDialogService(), memory);
    changes.Reload();
    ChangeListViewMode startingMode = changes.ViewMode;
    PlanChangeItemViewModel firstItem = changes.Items[0];

    // When
    await changes.PickModeCommand.ExecuteAsync(ChangeListViewMode.Compact);

    // Then
    Assert.Equal(ChangeListViewMode.Structured, startingMode);
    Assert.Equal(ChangeListViewMode.Compact, changes.ViewMode);
    Assert.True(changes.IsCompact);
    Assert.False(changes.IsStructured);
    Assert.False(changes.IsMinimal);
    Assert.NotSame(firstItem, changes.Items[0]);
    Assert.Equal(ChangeListViewMode.Compact, memory.Last);
    Assert.Equal(ChangeListViewMode.Compact, settings.Mode);
  }

  [Fact]
  public async Task CollapseAndHide_KeepMode()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanChangesViewModel changes = NewChanges(openSystem);
    changes.Reload();
    await changes.PickModeCommand.ExecuteAsync(ChangeListViewMode.Compact);

    // When
    changes.IsCollapsed = true;
    changes.HideCommand.Execute(null);
    changes.ShowCommand.Execute(null);
    changes.IsCollapsed = false;

    // Then
    Assert.Equal(ChangeListViewMode.Compact, changes.ViewMode);
    Assert.True(changes.IsCompact);
  }

  [Fact]
  public async Task Compact_ClosedEntryStillFolds()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    openSystem.PlanChanges = ChangeTrees.RequestExample();
    PlanChangesViewModel changes = NewChanges(openSystem);
    changes.Reload();
    await changes.PickModeCommand.ExecuteAsync(ChangeListViewMode.Compact);
    LineNamed(changes, "Core").IsExpanded = false;
    LineNamed(changes, "ClassroomsController").IsExpanded = false;

    // When
    changes.Reload();

    // Then
    PlanChangeItemViewModel core = LineNamed(changes, "Core");
    PlanChangeItemViewModel controller = LineNamed(changes, "ClassroomsController");
    Assert.Equal("API#MiRead/Api/", core.Path);
    Assert.False(core.IsExpanded);
    Assert.Equal("Endpoints/Classrooms/", controller.Path);
    Assert.False(controller.IsExpanded);
  }

  [Fact]
  public async Task FoldedLine_JumpsAndRevertsLastEntry()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    openSystem.PlanChanges = ChangeTrees.RequestExample();
    List<PlanChangeDto> jumped = new List<PlanChangeDto>();
    PlanChangesViewModel changes = NewChanges(openSystem, (change, way) => jumped.Add(change));
    changes.Reload();
    await changes.PickModeCommand.ExecuteAsync(ChangeListViewMode.Compact);
    PlanChangeItemViewModel controller = LineNamed(changes, "ClassroomsController");

    // When
    controller.JumpCommand.Execute(null);
    await controller.RevertCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("ClassroomsController", Assert.Single(jumped).Name);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new object?[] { controller.Change.Item }, write.Arguments);
  }

  [Fact]
  public async Task MinimalLine_JumpsAndReverts()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    openSystem.PlanChanges = ChangeTrees.RequestExample();
    List<PlanChangeDto> jumped = new List<PlanChangeDto>();
    PlanChangesViewModel changes = NewChanges(openSystem, (change, way) => jumped.Add(change));
    changes.Reload();
    await changes.PickModeCommand.ExecuteAsync(ChangeListViewMode.Minimal);
    PlanChangeItemViewModel someClass = LineNamed(changes, "SomeClass");

    // When
    someClass.JumpCommand.Execute(null);
    await someClass.RevertCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("SomeClass", Assert.Single(jumped).Name);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new object?[] { someClass.Change.Item }, write.Arguments);
    Assert.Empty(someClass.Children);
  }

  [Fact]
  public async Task Reload_KeepsModeAcrossChangesAndPlans()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    ItemId otherPlanId = ItemId.Parse("add-refunds");
    PlanDto otherPlan = new PlanDto(otherPlanId, "Add refunds", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(otherPlanId), null);
    openSystem.StartWithPlans(openSystem.Plans.Append(otherPlan).ToArray());
    openSystem.PlanChanges = ChangeTrees.RequestExample();
    PlanChangesViewModel changes = NewChanges(openSystem);
    changes.Reload();
    await changes.PickModeCommand.ExecuteAsync(ChangeListViewMode.Compact);
    LineNamed(changes, "Core").IsExpanded = false;

    // When
    changes.Reload();
    bool isClosedAfterChange = !LineNamed(changes, "Core").IsExpanded;
    openSystem.OpenPlan(FakePlans.InPlansFolder(otherPlanId));
    changes.Reload();

    // Then
    Assert.True(isClosedAfterChange);
    Assert.Equal(ChangeListViewMode.Compact, changes.ViewMode);
    Assert.Equal("Add refunds", changes.Header);
    PlanChangeItemViewModel core = LineNamed(changes, "Core");
    Assert.Equal("API#MiRead/Api/", core.Path);
    Assert.True(core.IsExpanded);
  }

  /// <summary>Makes a change list over the given system, in Structured mode, that jumps through the given action.</summary>
  private static PlanChangesViewModel NewChanges(FakeOpenSystem openSystem, Action<PlanChangeDto, OpenWay> jump)
  {
    PlanChangesViewModel changes = NewChanges(openSystem, new ScriptedDialogService(), null, jump);
    changes.ViewMode = ChangeListViewMode.Structured;
    return changes;
  }

  /// <summary>The one line in the list with this name, at any depth.</summary>
  internal static PlanChangeItemViewModel LineNamed(PlanChangesViewModel changes, string name)
  {
    return Flattened(changes.Items).Single(item => item.Name == name);
  }

  private static IEnumerable<PlanChangeItemViewModel> Flattened(IEnumerable<PlanChangeItemViewModel> items)
  {
    return items.SelectMany(item => Flattened(item.Children).Prepend(item));
  }

  [Fact]
  public void Reload_ReloadsTheCommentsList()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    openSystem.ListedThreads = new[] { PlanCommentsViewModelTests.Listed("t-1") };
    PlanChangesViewModel changes = NewChanges(openSystem);

    // When
    changes.Reload();

    // Then
    Assert.Single(changes.Comments.Rows);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void PickingARegionChange_TurnsTheViewOnAndGoesToIt(bool isOnTheWorldLevel)
  {
    // Given
    CodeScopeRef scope = isOnTheWorldLevel ? CodeScopeRef.ForWorld() : CodeScopeRef.ForSystem();
    ItemId domainId = ItemId.Parse("domain");
    CodeBoxRef domain = CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(domainId));
    PlanStatusDto isNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    openSystem.ScriptCodeMap(scope, RegionBoxes.Map(RegionBoxes.Circle("domain")));
    openSystem.PlanChanges = new[]
    {
      new PlanChangeDto(PlanItemRef.ForRegion(domainId), "Domain", "«region»", isNew, null, scope, domain, Array.Empty<PlanChangeDto>()),
    };
    SystemMapViewModel map = NewMap(openSystem);
    map.IsShowingRegions = false;

    // When
    map.PlanChanges.Items[0].JumpCommand.Execute(null);

    // Then
    Assert.True(map.IsShowingRegions);
    Assert.Equal(scope, map.Level.ScopeRef);
    Assert.Equal(RegionBoxes.KeyOf("domain"), map.Level.Selection.SingleBox?.Key);
  }

  [Fact]
  public void PickingANodeTakenOutOfItsRegion_GoesToTheNode()
  {
    // Given
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId));
    PlanStatusDto moved = new PlanStatusDto(new[] { PlanStatus.Moved }, null);
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.PlanChanges = new[]
    {
      new PlanChangeDto(PlanItemRef.ForRegionPlacement(orders), "Orders", "«component»", moved, "taken out of Domain", null, orders, Array.Empty<PlanChangeDto>()),
    };
    SystemMapViewModel map = NewMap(openSystem);

    // When
    map.PlanChanges.Items[0].JumpCommand.Execute(null);

    // Then
    Assert.Equal(OrdersId.Value, map.Level.Selection.SingleBox?.Key);
  }

  private static SystemMapViewModel NewMap(FakeOpenSystem openSystem)
  {
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService(), NoCodeEditor.Open, new InlineBackgroundRunner());
    map.PlanChanges.ViewMode = ChangeListViewMode.Structured;
    map.PlanChanges.Reload();
    return map;
  }

  /// <summary>Makes a change list over the given system that answers no dialogs, in Structured mode.</summary>
  internal static PlanChangesViewModel NewChanges(FakeOpenSystem openSystem)
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
    return NewChanges(openSystem, dialogs);
  }

  /// <summary>Makes a change list over the given system that asks the given dialogs, in Structured mode.</summary>
  internal static PlanChangesViewModel NewChanges(FakeOpenSystem openSystem, ScriptedDialogService dialogs)
  {
    PlanChangesViewModel changes = NewChanges(openSystem, dialogs, null);
    changes.ViewMode = ChangeListViewMode.Structured;
    return changes;
  }

  /// <summary>
  /// Makes a change list over the given system that starts in the given memory's mode, and jumps
  /// through the given action (nowhere when null).
  /// </summary>
  internal static PlanChangesViewModel NewChanges(
    FakeOpenSystem openSystem,
    ScriptedDialogService dialogs,
    ChangeListModeMemory? memory,
    Action<PlanChangeDto, OpenWay>? jump = null)
  {
    MapActivity activity = new MapActivity(new InlineBackgroundRunner());
    PlanCommentsViewModel comments = PlanCommentsViewModelTests.CommentsOf(openSystem);
    Action<PlanChangeDto, OpenWay> jumpTo = jump ?? ((change, way) => { });
    return new PlanChangesViewModel(openSystem, dialogs, activity, jumpTo, comments, memory);
  }

  private static FakeOpenSystem SystemWithPlanOpen()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    OpenAPlan(openSystem);
    return openSystem;
  }

  private static void OpenAPlan(FakeOpenSystem openSystem)
  {
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
  }
}
