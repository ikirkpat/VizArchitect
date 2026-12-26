using System.Globalization;
using VizArchitect.App.Desktop.Launching;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CodeLevelViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId LoggingId = ItemId.Parse("logging");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly Func<IReadOnlyList<BuildUnitRef>, Task> NoGeneration = refs => Task.CompletedTask;
  private static readonly CodeCrumbDto[] ApiPath = { new CodeCrumbDto("Orders API", ApiScope) };
  private static readonly PlanStatusDto RemovedStatus = new PlanStatusDto(new[] { PlanStatus.Removed }, null);
  private static readonly PlanStatusDto ModifiedStatus = new PlanStatusDto(new[] { PlanStatus.Modified }, null);

  [Fact]
  public void Reload_BoxesFromCodeMap_WithKindLabelAndShape()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type), Box("M:Shop.Order.Save", "Save()", "«method»", CodeNodeKind.Member)));

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    Assert.Equal(2, level.Boxes.Count);
    MapBoxViewModel order = level.Boxes[0];
    Assert.Equal("Order", order.Name);
    Assert.Equal("«class»", order.KindLabel);
    Assert.Equal(BoxShape.Type, order.Shape);
    Assert.Equal(CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order")), order.Node);
    Assert.True(order.CanExpand);
    Assert.Equal(BoxShape.Member, level.Boxes[1].Shape);
    Assert.NotEqual(level.Boxes[0].Key, level.Boxes[1].Key);
    Assert.Equal(ApiScope, Assert.Single(openSystem.CodeMapRequests).Scope);
  }

  [Fact]
  public void OpenBox_WithContents_DrillsIn()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type)));
    List<CodeScopeRef> opened = new List<CodeScopeRef>();
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope, opened.Add);

    // When
    level.OpenBoxCommand.Execute(new BoxOpenRequest(level.Boxes[0], OpenWay.InPlace));

    // Then
    Assert.Equal(CodeScopeRef.ForBox(CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"))), Assert.Single(opened));
  }

  [Fact]
  public void OpenBox_NewTabInFront_AsksNavigatorWithPlace()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type)));
    List<CodeScopeRef> openedInPlace = new List<CodeScopeRef>();
    List<(MapPlace Place, OpenWay Way)> openedElsewhere = new List<(MapPlace Place, OpenWay Way)>();
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope, openedInPlace.Add);
    level.OpenElsewhere = (place, way) => openedElsewhere.Add((place, way));

    // When
    level.OpenBoxCommand.Execute(new BoxOpenRequest(level.Boxes[0], OpenWay.NewTabInFront));

    // Then
    CodeKey orderKey = CodeKey.Parse("T:Shop.Order");
    CodeBoxRef order = CodeBoxRef.ForNode(Api, orderKey);
    CodeScopeRef orderScope = CodeScopeRef.ForBox(order);
    MapPlace expected = MapPlace.ForCode(orderScope);
    (MapPlace Place, OpenWay Way) opened = Assert.Single(openedElsewhere);
    Assert.Equal((expected, OpenWay.NewTabInFront), opened);
    Assert.Empty(openedInPlace);
  }

  [Fact]
  public void Open_BoxWithFlow_OpensItsFlowLevel()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto save = Box("M:Shop.Order.Save", "Save()", "«method»", CodeNodeKind.Member) with { HasFlow = true };
    openSystem.ScriptCodeMap(ApiScope, MapOf(save));
    List<CodeBoxRef> openedFlows = new List<CodeBoxRef>();
    CodeLevelViewModel level = new CodeLevelViewModel(
      openSystem,
      ApiScope,
      new ScriptedDialogService(),
      scope => { },
      NoGeneration,
      () => CodeShowOptions.Default,
      NoCodeEditor.Open,
      new MapActivity(new InlineBackgroundRunner()),
      openedFlows.Add);

    // When
    level.OpenBoxCommand.Execute(new BoxOpenRequest(level.Boxes[0], OpenWay.InPlace));

    // Then
    Assert.Equal(save.Ref, Assert.Single(openedFlows));
  }

  [Fact]
  public void Open_MemberWithoutFlow_ShowsWhyNot()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("M:Shop.Order.Save", "Save()", "«method»", CodeNodeKind.Member)));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    List<CodeBoxRef> openedFlows = new List<CodeBoxRef>();
    CodeLevelViewModel level = new CodeLevelViewModel(
      openSystem,
      ApiScope,
      dialogs,
      scope => { },
      NoGeneration,
      () => CodeShowOptions.Default,
      NoCodeEditor.Open,
      new MapActivity(new InlineBackgroundRunner()),
      openedFlows.Add);

    // When
    level.OpenBoxCommand.Execute(new BoxOpenRequest(level.Boxes[0], OpenWay.InPlace));

    // Then
    Assert.Equal(new[] { FakeOpenSystem.NoScriptedFlowReason }, dialogs.ErrorsShown);
    Assert.Empty(openedFlows);
  }

  [Fact]
  public void MapMenu_IsOnlyAddRegion_NoAddRenameRemove()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type)));

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.Equal(MapText.AddRegion, Assert.Single(level.MapMenuItems).Header);
    Assert.Equal(new[] { MapText.Open, MapText.OpenInNewTab, MapText.SplitToNewWindow, MapText.Expand, MapText.Hide, MapText.HideEverythingElse, MapText.ShowConnectionsTo, MapText.ShowConnectionsFrom, MapText.MoveToRegion }, level.BoxMenuItems.Select(item => item.Header));
    Assert.False(level.RemoveSelectedCommand.CanExecute(null));
  }

  [Fact]
  public void FoldsBoxes_IsTrue()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type)));

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    Assert.True(level.FoldsBoxes);
  }

  [Fact]
  public void HasMenuItems_IsFalseForAnEmptyMenu()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type)));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    bool hasNoItems = level.HasMenuItems(Array.Empty<MapMenuItemViewModel>());
    bool hasBoxMenuItems = level.HasMenuItems(level.BoxMenuItems);

    // Then
    Assert.False(hasNoItems);
    Assert.True(hasBoxMenuItems);
  }

  [Fact]
  public void EmptyHint_NeverGenerated()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: false);

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    Assert.True(level.IsEmpty);
    Assert.Equal(MapText.NeverGeneratedHint, level.EmptyHint);
  }

  [Fact]
  public void EmptyHint_GeneratedButNoPublicCode()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    Assert.Equal(MapText.NoPublicCodeHint, level.EmptyHint);
  }

  [Fact]
  public void Lines_FromCodeMap_LabelWithCount()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto line = Box("T:Shop.Line", "Line", "«class»", CodeNodeKind.Type);
    CodeLineDto calls = new CodeLineDto(order.Ref, line.Ref, "calls", 3, null);
    openSystem.ScriptCodeMap(ApiScope, new CodeMapDto(new[] { order, line }, new[] { calls }, ApiPath));

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    MapLineViewModel shown = Assert.Single(level.Lines);
    Assert.Null(shown.Link);
    Assert.Equal(MapBoxViewModel.KeyOf(order.Ref), shown.SourceKey);
    Assert.Equal(MapBoxViewModel.KeyOf(line.Ref), shown.TargetKey);
    Assert.Equal("calls", shown.Label);
    Assert.Equal(3, shown.Count);
  }

  [Fact]
  public void SourcePointsOf_TypeBox_GivesCodePoints()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type), Box("M:Shop.Order.Save", "Save()", "«method»", CodeNodeKind.Member)));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.SourcePointsOf(level.Boxes[0]);
    level.SourcePointsOf(level.Boxes[1]);

    // Then
    Assert.Equal(new[] { ItemKind.Type, ItemKind.Member }, openSystem.SourcePointKindsAsked);
  }

  [Fact]
  public void StartLinking_OnCodeLevel_ShowsFromCodeOnly()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type)));
    CodeLevelViewModel level = new CodeLevelViewModel(openSystem, ApiScope, dialogs, scope => { }, NoGeneration, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    SourcePointDto reference = new SourcePointDto(ItemId.Parse("reference"), "reference", IntegrationIcon.Call);

    // When
    level.StartLinking(level.Boxes[0], reference);

    // Then
    Assert.Null(level.Linking);
    Assert.Equal(new[] { MapText.FromCodeOnly }, dialogs.ErrorsShown);
  }

  [Fact]
  public void LineMenu_HasNoRemove()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    Assert.DoesNotContain(level.LineMenuItems, item => item.Header == MapText.RemoveIntegration);
  }

  [Fact]
  public void Expand_AddsToExpandedAndReloads()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.Selection.Replace(level.Boxes[0]);

    // When
    level.ExpandCommand.Execute(null);

    // Then
    Assert.Equal(2, openSystem.CodeMapRequests.Count);
    Assert.Equal(new[] { order.Ref }, openSystem.CodeMapRequests[1].Expanded);
    Assert.Equal(MapText.Expand, Assert.Single(level.BoxMenuItems, item => item.Command == level.ExpandCommand).Header);
  }

  [Fact]
  public void ViewStateCopy_ThenApply_KeepsHiddenExpandedAndCollapsed()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, cart));
    CodeLevelViewModel source = NewLevel(openSystem, ApiScope);
    MapBoxViewModel orderBox = source.Boxes.Single(box => box.Name == "Order");
    MapBoxViewModel cartBox = source.Boxes.Single(box => box.Name == "Cart");
    source.ExpandCommand.Execute(orderBox);
    source.Selection.Replace(cartBox);
    source.HideCommand.Execute(null);
    CodeLevelViewModel copy = NewLevel(openSystem, ApiScope);
    LevelViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    Assert.Equal(new[] { "Cart" }, copy.HiddenBoxes.Select(box => box.Name));
    Assert.Equal(new[] { order.Ref }, openSystem.CodeMapRequests[^1].Expanded);
  }

  [Fact]
  public void Collapse_RemovesIt()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type) with { IsExpanded = true };
    openSystem.ScriptCodeMap(ApiScope, MapOf(order));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.ExpandCommand.Execute(level.Boxes[0]);
    level.Selection.Replace(level.Boxes[0]);

    // When
    bool canExpand = level.ExpandCommand.CanExecute(null);
    level.CollapseCommand.Execute(null);

    // Then
    Assert.False(canExpand);
    Assert.Empty(openSystem.CodeMapRequests[^1].Expanded);
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.Collapse);
  }

  [Fact]
  public void Expand_CannotRunOnMember()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("M:Shop.Order.Save", "Save()", "«method»", CodeNodeKind.Member)));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    bool canExpand = level.ExpandCommand.CanExecute(level.Boxes[0]);

    // Then
    Assert.False(canExpand);
  }

  [Fact]
  public void Reload_ExpandedBox_HoldsChildBoxes()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto save = Box("M:Shop.Order.Save", "Save()", "«method»", CodeNodeKind.Member);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type) with { IsExpanded = true, Children = new[] { save } };
    openSystem.ScriptCodeMap(ApiScope, MapOf(order));

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    MapBoxViewModel box = Assert.Single(level.Boxes);
    Assert.True(box.IsExpanded);
    Assert.Equal(MapBoxViewModel.KeyOf(save.Ref), Assert.Single(box.Children).Key);
  }

  [Fact]
  public void Reload_MapsOwnershipToBoxes()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(
      Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed),
      Box("T:Core.Store", "Store", "«class»", CodeNodeKind.Type, CodeOwnership.OtherOwned),
      Box("T:Json.Convert", "Convert", "«class»", CodeNodeKind.Type, CodeOwnership.External)));

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    Assert.Equal(
      new[] { BoxOwnership.Owned, BoxOwnership.OtherOwned, BoxOwnership.External },
      level.Boxes.Select(box => box.Ownership));
  }

  [Fact]
  public void BuildUnitBox_CarriesStatusBadges()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    DateTimeOffset generatedAt = new DateTimeOffset(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);
    CodeBoxRef core = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("core")));
    CodeBoxRef data = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("data")));
    CodeBoxDto coreBox = new CodeBoxDto(core, "Core", "«build unit»", null, CodeOwnership.OtherOwned, true, false, false, Array.Empty<CodeBoxDto>(), generatedAt, null, true);
    CodeBoxDto dataBox = new CodeBoxDto(data, "Data", "«build unit»", null, CodeOwnership.OtherOwned, true, false, false, Array.Empty<CodeBoxDto>(), null, "Not restored.", false);
    openSystem.ScriptCodeMap(ApiScope, MapOf(coreBox, dataBox, Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type)));

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    string generated = string.Format(CultureInfo.CurrentCulture, MapText.GeneratedFormat, generatedAt.ToLocalTime());
    Assert.Equal(generated, level.Boxes[0].StatusText);
    Assert.True(level.Boxes[0].IsMarkedNew);
    Assert.Equal(MapText.NeverGenerated, level.Boxes[1].StatusText);
    Assert.True(level.Boxes[1].IsCodeNotFound);
    Assert.Null(level.Boxes[2].StatusText);
  }

  [Fact]
  public void BoxMenu_OtherBuildUnit_HasMoveToComponent()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxRef core = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("core")));
    CodeBoxDto coreBox = new CodeBoxDto(core, "Core", "«build unit»", null, CodeOwnership.OtherOwned, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(ApiScope, MapOf(coreBox, Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type)));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.Selection.Replace(level.Boxes[0]);
    IReadOnlyList<MapMenuItemViewModel> coreMenu = level.BoxMenuItems;
    level.Selection.Replace(level.Boxes[1]);
    IReadOnlyList<MapMenuItemViewModel> orderMenu = level.BoxMenuItems;

    // Then
    Assert.Contains(coreMenu, item => item.Header == MapText.MoveToComponent);
    Assert.DoesNotContain(orderMenu, item => item.Header == MapText.MoveToComponent);
  }

  [Fact]
  public async Task SelectedMismatchedLine_RefreshGeneratesThatBuildUnit()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    BuildUnitRef core = new BuildUnitRef(OrdersId, ItemId.Parse("core"));
    openSystem.ScriptCodeMap(ApiScope, MapWithMismatch(new MismatchDto(core, "Orders Core", null, true)));
    List<IReadOnlyList<BuildUnitRef>> generated = new List<IReadOnlyList<BuildUnitRef>>();
    CodeLevelViewModel level = new CodeLevelViewModel(
      openSystem,
      ApiScope,
      new ScriptedDialogService(),
      scope => { },
      refs =>
      {
        generated.Add(refs);
        return Task.CompletedTask;
      },
      () => CodeShowOptions.Default,
      NoCodeEditor.Open,
      new MapActivity(new InlineBackgroundRunner()));

    level.Selection.Replace(level.Lines[0]);

    // When
    await level.RefreshMismatchedCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { core }, Assert.Single(generated));
    Assert.NotNull(level.Selection.SingleLine?.Mismatch);
  }

  [Fact]
  public void LineMenu_Mismatched_HasRefresh()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    BuildUnitRef core = new BuildUnitRef(OrdersId, ItemId.Parse("core"));
    openSystem.ScriptCodeMap(ApiScope, MapWithMismatch(new MismatchDto(core, "Orders Core", null, true)));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.Selection.Replace(level.Lines[0]);

    // Then
    MapMenuItemViewModel refresh = Assert.Single(level.LineMenuItems);
    Assert.Equal(MapText.Refresh, refresh.Header);
    Assert.True(refresh.Command.CanExecute(null));
  }

  [Fact]
  public void LineMenu_CannotRefresh_HasNone()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    BuildUnitRef gone = new BuildUnitRef(OrdersId, ItemId.Parse("gone"));
    openSystem.ScriptCodeMap(ApiScope, MapWithMismatch(new MismatchDto(gone, "gone", null, false)));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.Selection.Replace(level.Lines[0]);

    // Then
    Assert.Empty(level.LineMenuItems);
    Assert.False(level.RefreshMismatchedCommand.CanExecute(null));
  }

  [Fact]
  public void Hide_BoxInsideAnExpandedBox_TakesItAndItsLinesOff()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto save = Box("M:Shop.Order.Save", "Save()", "«method»", CodeNodeKind.Member);
    CodeBoxDto total = Box("M:Shop.Order.Total", "Total", "«property»", CodeNodeKind.Member);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type) with { IsExpanded = true, Children = new[] { save, total } };
    CodeBoxDto root = Box("T:Shop.Root", "Root", "«class»", CodeNodeKind.Type);
    CodeLineDto calls = new CodeLineDto(root.Ref, save.Ref, "calls", 1, null);
    openSystem.ScriptCodeMap(ApiScope, new CodeMapDto(new[] { order, root }, new[] { calls }, ApiPath));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.Selection.Replace(level.AllBoxes.Single(box => box.Node == save.Ref));

    // When
    level.HideCommand.Execute(null);

    // Then
    MapBoxViewModel orderBox = level.Boxes.Single(box => box.Node == order.Ref);
    Assert.Equal(new[] { "Total" }, orderBox.Children.Select(child => child.Name));
    Assert.Empty(level.Lines);
    Assert.Equal("Save() «method»", Assert.Single(level.HiddenBoxes).Text);
  }

  [Fact]
  public void Hide_ExpandedBox_TakesTheLinesOfWhatsInsideItOffToo()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto save = Box("M:Shop.Order.Save", "Save()", "«method»", CodeNodeKind.Member);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type) with { IsExpanded = true, Children = new[] { save } };
    CodeBoxDto root = Box("T:Shop.Root", "Root", "«class»", CodeNodeKind.Type);
    CodeLineDto calls = new CodeLineDto(root.Ref, save.Ref, "calls", 1, null);
    openSystem.ScriptCodeMap(ApiScope, new CodeMapDto(new[] { order, root }, new[] { calls }, ApiPath));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.Selection.Replace(level.Boxes.Single(box => box.Node == order.Ref));

    // When
    level.HideCommand.Execute(null);

    // Then
    Assert.Equal("Root", Assert.Single(level.Boxes).Name);
    Assert.Empty(level.Lines);
  }

  [Fact]
  public void Reload_TypeBox_SaysWhatItInheritsAndImplements()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    BaseTypesDto baseTypes = new BaseTypesDto(new[] { "Entity" }, new[] { "IOrder", "IAudited" });
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type) with { BaseTypes = baseTypes };
    openSystem.ScriptCodeMap(ApiScope, MapOf(order));

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    Assert.Equal("inherits Entity; implements IOrder, IAudited", level.Boxes[0].BaseTypesText);
  }

  [Fact]
  public void Reload_TypeBox_OnlyImplementing_SaysJustThat()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    BaseTypesDto baseTypes = new BaseTypesDto(Array.Empty<string>(), new[] { "IOrder" });
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type) with { BaseTypes = baseTypes };
    CodeBoxDto root = Box("T:Shop.Root", "Root", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, root));

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    Assert.Equal("implements IOrder", level.Boxes[0].BaseTypesText);
    Assert.Null(level.Boxes[1].BaseTypesText);
  }

  [Fact]
  public void Reload_RolledUpReferencesLine_IsLabeledAndIsARollUp()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto root = Box("T:Shop.Root", "Root", "«class»", CodeNodeKind.Type);
    CodeBoxDto orders = Box("N:Shop.Orders", "Orders", "«namespace»", CodeNodeKind.Namespace);
    CodeLineDto references = new CodeLineDto(root.Ref, orders.Ref, "references", 4, null, IsRollUp: true);
    openSystem.ScriptCodeMap(ApiScope, new CodeMapDto(new[] { root, orders }, new[] { references }, ApiPath));

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    MapLineViewModel line = Assert.Single(level.Lines);
    Assert.Equal("references", line.Label);
    Assert.Equal(4, line.Count);
    Assert.True(line.IsRollUp);
  }

  [Fact]
  public void LineMenu_OnARolledUpLine_HasShowBreakdown_AndOnAPatternLineDoesNot()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto line = Box("T:Shop.Line", "Line", "«class»", CodeNodeKind.Type);
    CodeLineDto rolledUp = new CodeLineDto(order.Ref, line.Ref, "references", 3, null, IsRollUp: true);
    CodeLineDto calls = new CodeLineDto(line.Ref, order.Ref, "calls", 1, null);
    openSystem.ScriptCodeMap(ApiScope, new CodeMapDto(new[] { order, line }, new[] { rolledUp, calls }, ApiPath));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.Selection.Replace(level.Lines[0]);
    List<string> rolledUpMenu = level.LineMenuItems.Select(item => item.Header).ToList();
    level.Selection.Replace(level.Lines[1]);
    List<string> callsMenu = level.LineMenuItems.Select(item => item.Header).ToList();

    // Then
    Assert.Equal(new[] { MapText.ShowBreakdown }, rolledUpMenu);
    Assert.Empty(callsMenu);
  }

  [Fact]
  public async Task ShowBreakdown_OnAReferencesLine_ShowsEachFoundPatternsCount()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto root = Box("T:Shop.Root", "Root", "«class»", CodeNodeKind.Type);
    CodeBoxDto orders = Box("N:Shop.Orders", "Orders", "«namespace»", CodeNodeKind.Namespace);
    PatternCountDto[] breakdown = { new PatternCountDto("calls", 3), new PatternCountDto("inherits", 2) };
    CodeLineDto rolledUp = new CodeLineDto(root.Ref, orders.Ref, "references", 5, null, ArrowHeadStyle.Open, breakdown, IsRollUp: true);
    openSystem.ScriptCodeMap(ApiScope, new CodeMapDto(new[] { root, orders }, new[] { rolledUp }, ApiPath));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CodeLevelViewModel level = new CodeLevelViewModel(openSystem, ApiScope, dialogs, opened => { }, NoGeneration, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Lines[0]);

    // When
    await level.ShowBreakdownCommand.ExecuteAsync(null);

    // Then
    ShownInfo info = Assert.Single(dialogs.InfoShown);
    Assert.Equal(DialogText.BreakdownTitle, info.Title);
    string expected = string.Join(Environment.NewLine, "5 links from \"Root\" to \"Orders\":", "calls: 3", "inherits: 2");
    Assert.Equal(expected, info.Message);
  }

  [Fact]
  public void WhileReadOnly_RefreshAndLinkingAreOff_OpenAndHideStayOn()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    BuildUnitRef core = new BuildUnitRef(OrdersId, ItemId.Parse("core"));
    openSystem.ScriptCodeMap(ApiScope, MapWithMismatch(new MismatchDto(core, "Orders Core", null, true)));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    openSystem.LockBy(EditLockHolder.CliSession, new DateTimeOffset(2026, 11, 30, 10, 42, 0, TimeSpan.Zero));
    level.Selection.Replace(level.Lines[0]);
    bool canRefresh = level.RefreshMismatchedCommand.CanExecute(null);
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.True(level.IsReadOnly);
    Assert.False(canRefresh);
    Assert.Empty(level.SourcePointsOf(level.Boxes[0]));
    Assert.True(level.OpenBoxCommand.CanExecute(new BoxOpenRequest(level.Boxes[0], OpenWay.InPlace)));
    Assert.True(level.HideCommand.CanExecute(null));
  }

  private static CodeMapDto MapWithMismatch(MismatchDto mismatch)
  {
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto line = Box("T:Shop.Line", "Line", "«class»", CodeNodeKind.Type);
    CodeLineDto calls = new CodeLineDto(order.Ref, line.Ref, "calls", 1, mismatch);
    return new CodeMapDto(new[] { order, line }, new[] { calls }, ApiPath);
  }

  [Fact]
  public void Collapse_AContextBoxThatStartsOpen_AsksCoreToKeepItCollapsed_AndExpandOpensItAgain()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId));
    openSystem.AnswerCodeMap(request =>
    {
      bool isOpen = request.Collapsed?.Contains(orders) != true;
      CodeBoxDto box = new CodeBoxDto(orders, "Orders", "«component»", null, CodeOwnership.OtherOwned, true, isOpen, false, Array.Empty<CodeBoxDto>(), null, null, false);
      return MapOf(box);
    });
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    MapBoxViewModel ordersBox = Assert.Single(level.Boxes);
    bool isOpenAtFirst = ordersBox.IsExpanded;

    // When
    level.CollapseCommand.Execute(ordersBox);
    bool isOpenAfterCollapse = level.Boxes[0].IsExpanded;
    IReadOnlyCollection<CodeBoxRef>? collapsedAsked = openSystem.CodeMapRequests[^1].Collapsed;
    level.ExpandCommand.Execute(level.Boxes[0]);

    // Then
    Assert.True(isOpenAtFirst);
    Assert.False(isOpenAfterCollapse);
    Assert.Equal(new[] { orders }, collapsedAsked);
    Assert.True(level.Boxes[0].IsExpanded);
    Assert.Empty(openSystem.CodeMapRequests[^1].Collapsed!);
  }

  [Fact]
  public void ComponentBox_HasAKeyOfItsOwn()
  {
    // Given
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId));
    CodeBoxRef api = CodeBoxRef.ForOwner(Api);

    // When
    string ordersKey = MapBoxViewModel.KeyOf(orders);

    // Then
    Assert.NotEqual(MapBoxViewModel.KeyOf(api), ordersKey);
    Assert.Contains(OrdersId.Value, ordersKey);
  }

  [Fact]
  public async Task OpenInEditor_TypeWithSpotAndPickedEditor_OpensItsFileAtItsLineInThatEditor()
  {
    // Given
    FakeMachineSettings settings = new FakeMachineSettings();
    CodeEditorDto vsCode = new CodeEditorDto(KnownCodeEditors.VsCodeId, null);
    settings.Editor = vsCode;
    ScriptedCodeEditorLauncher launcher = new ScriptedCodeEditorLauncher();
    CodeSpotDto spot = OrderSpotAtLine(12);
    CodeLevelViewModel level = LevelWithOrderBox(spot, settings, launcher, new ScriptedDialogService());

    // When
    await level.OpenInEditorCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new OpenedCode(spot, vsCode), Assert.Single(launcher.Opened));
  }

  [Fact]
  public async Task OpenInEditor_BoxWithAProblem_ShowsTheProblemAndOpensNothing()
  {
    // Given
    ScriptedCodeEditorLauncher launcher = new ScriptedCodeEditorLauncher();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CodeSpotDto spot = new CodeSpotDto(null, null, null, "Refresh first.");
    CodeLevelViewModel level = LevelWithOrderBox(spot, new FakeMachineSettings(), launcher, dialogs);

    // When
    await level.OpenInEditorCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { "Refresh first." }, dialogs.ErrorsShown);
    Assert.Empty(launcher.Opened);
  }

  [Fact]
  public async Task OpenInEditor_NoEditorPicked_OpensWithTheDefaultAppAndOffersTheHintOnce()
  {
    // Given
    FakeMachineSettings settings = new FakeMachineSettings();
    ScriptedCodeEditorLauncher launcher = new ScriptedCodeEditorLauncher();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    CodeLevelViewModel level = LevelWithOrderBox(OrderSpotAtLine(12), settings, launcher, dialogs);

    // When
    await level.OpenInEditorCommand.ExecuteAsync(null);
    await level.OpenInEditorCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(2, launcher.Opened.Count);
    Assert.All(launcher.Opened, opened => Assert.Null(opened.Editor));
    Assert.Equal(new[] { MapText.EditorHintQuestion }, dialogs.ConfirmQuestionsAsked);
    Assert.True(settings.IsHintShown);
  }

  [Fact]
  public async Task OpenInEditor_HintAccepted_OpensTheCodeEditorDialog()
  {
    // Given
    FakeMachineSettings settings = new FakeMachineSettings();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    dialogs.AnswerDialog(dialog => ((CodeEditorDialogViewModel)dialog).Confirm());
    CodeLevelViewModel level = LevelWithOrderBox(OrderSpotAtLine(12), settings, new ScriptedCodeEditorLauncher(), dialogs);

    // When
    await level.OpenInEditorCommand.ExecuteAsync(null);

    // Then
    Assert.NotNull(settings.Editor);
  }

  [Fact]
  public async Task OpenInEditor_WhenTheEditorCannotStart_ShowsTheError()
  {
    // Given
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.Editor = new CodeEditorDto(KnownCodeEditors.RiderId, null);
    ScriptedCodeEditorLauncher launcher = new ScriptedCodeEditorLauncher();
    launcher.FailNextWith("Rider isn't installed.");
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CodeLevelViewModel level = LevelWithOrderBox(OrderSpotAtLine(12), settings, launcher, dialogs);

    // When
    await level.OpenInEditorCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { "Rider isn't installed." }, dialogs.ErrorsShown);
  }

  [Fact]
  public async Task OpenInEditor_WhileAnotherAppHoldsTheEditLock_StillOpens()
  {
    // Given
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.Editor = new CodeEditorDto(KnownCodeEditors.VsCodeId, null);
    ScriptedCodeEditorLauncher launcher = new ScriptedCodeEditorLauncher();
    CodeLevelViewModel level = LevelWithOrderBox(OrderSpotAtLine(12), settings, launcher, new ScriptedDialogService());
    FakeOpenSystem openSystem = (FakeOpenSystem)level.OpenSystem;
    openSystem.LockBy(EditLockHolder.CliSession, new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));

    // When
    bool canRun = level.OpenInEditorCommand.CanExecute(null);
    await level.OpenInEditorCommand.ExecuteAsync(null);

    // Then
    Assert.True(canRun);
    Assert.Single(launcher.Opened);
  }

  [Fact]
  public void OpenInEditor_SelectedBoxWithNoSpot_CannotRun()
  {
    // Given
    CodeLevelViewModel level = LevelWithOrderBox(null, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new ScriptedDialogService());

    // When
    bool canRun = level.OpenInEditorCommand.CanExecute(null);

    // Then
    Assert.False(canRun);
  }

  [Fact]
  public void OpenInEditor_NothingSelected_CannotRun()
  {
    // Given
    CodeLevelViewModel level = LevelWithOrderBox(OrderSpotAtLine(12), new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new ScriptedDialogService());
    level.Selection.Clear();

    // When
    bool canRun = level.OpenInEditorCommand.CanExecute(null);

    // Then
    Assert.False(canRun);
  }

  [Fact]
  public void BoxMenuItems_TypeWithASpot_IncludeOpenInEditorBeforeHideWithShortcutG()
  {
    // Given
    CodeLevelViewModel level = LevelWithOrderBox(OrderSpotAtLine(12), new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new ScriptedDialogService());

    // When
    IReadOnlyList<MapMenuItemViewModel> items = level.BoxMenuItems;

    // Then
    Assert.Equal(
      new[] { MapText.Open, MapText.OpenInNewTab, MapText.SplitToNewWindow, MapText.Expand, MapText.OpenInEditor, MapText.Hide, MapText.HideEverythingElse, MapText.ShowConnectionsTo, MapText.ShowConnectionsFrom, MapText.MoveToRegion },
      items.Select(item => item.Header));
    MapMenuItemViewModel openInEditor = items.Single(item => item.Header == MapText.OpenInEditor);
    Assert.Equal(MapText.OpenInEditorShortcutKey, openInEditor.ShortcutKey);
    Assert.Same(level.OpenInEditorCommand, openInEditor.Command);
  }

  [Fact]
  public void BoxMenuItems_NamespaceWithNoSpot_LeaveOutOpenInEditor()
  {
    // Given
    CodeLevelViewModel level = LevelWithOrderBox(null, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new ScriptedDialogService());

    // When
    IReadOnlyList<MapMenuItemViewModel> items = level.BoxMenuItems;

    // Then
    Assert.DoesNotContain(items, item => item.Header == MapText.OpenInEditor);
  }

  [Fact]
  public void BoxMenuItems_TypeWithAProblem_StillIncludeOpenInEditor()
  {
    // Given
    CodeSpotDto problem = new CodeSpotDto(null, null, null, "Refresh first.");
    CodeLevelViewModel level = LevelWithOrderBox(problem, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new ScriptedDialogService());

    // When
    IReadOnlyList<MapMenuItemViewModel> items = level.BoxMenuItems;

    // Then
    Assert.Contains(items, item => item.Header == MapText.OpenInEditor);
  }

  private static CodeSpotDto OrderSpotAtLine(int line)
  {
    string filePath = Path.GetFullPath("/code/shop/src/Order.cs");
    return new CodeSpotDto(filePath, CodePath.Parse("src/Order.cs"), line, null);
  }

  // A code level showing the Order type, with the given spot, selected, whose Open in Editor uses
  // a real CodeEditorOpener over these fakes.
  [Fact]
  public async Task BoxMenu_UnderAPlan_HasRemove()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type)));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.Selection.Replace(level.Boxes[0]);

    // When
    MapMenuItemViewModel remove = Assert.Single(level.BoxMenuItems, item => item.Header == MapText.RemoveCodeItem);
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Same(level.RemoveSelectedCommand, remove.Command);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RemoveCodeNode), write.Method);
    Assert.Equal(CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order")), write.Arguments[0]);
  }

  [Fact]
  public void Reload_UnderAPlan_CarriesDiffMarks()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, cart));
    openSystem.OutsideDiffs.Add(cart.Ref);
    openSystem.OutsideDiffsLessRemoved.Add(cart.Ref);

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    DiffMarksDto expected = new DiffMarksDto(true, false, true, false);
    Assert.Equal(default, level.Boxes.Single(box => box.Name == "Order").DiffMarks);
    Assert.Equal(expected, level.Boxes.Single(box => box.Name == "Cart").DiffMarks);
  }

  [Fact]
  public void Reload_WhileDiffsOnlyAndPrimarilyNodes_HidesBoxesMarkedOutsidePrimaryDiffs()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, cart));
    openSystem.OutsidePrimaryDiffs.Add(cart.Ref);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.IsDiffsOnly = true;
    List<string> namesBefore = level.Boxes.Select(box => box.Name).ToList();

    // When
    level.IsPrimarilyNodes = true;

    // Then
    Assert.Equal(new[] { "Cart", "Order" }, namesBefore.Order());
    Assert.Equal(new[] { "Order" }, level.Boxes.Select(box => box.Name));
  }

  [Fact]
  public void Reload_WhileShowRemovedOff_HidesRemovedBoxesWithoutShowOnlyDiffs()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type) with { PlanStatus = RemovedStatus };
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, cart));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.IsShowingRemoved = false;

    // Then
    Assert.False(level.IsDiffsOnly);
    Assert.Equal(new[] { "Order" }, level.Boxes.Select(box => box.Name));
  }

  [Fact]
  public void Reload_WhileShowRemovedOff_DropsWhollyRemovedLines()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    CodeLineDto calls = new CodeLineDto(order.Ref, cart.Ref, "calls", 1, null, PlanStatus: RemovedStatus);
    openSystem.ScriptCodeMap(ApiScope, MapWithLines(new[] { order, cart }, calls));
    openSystem.WhollyRemovedLines.Add((order.Ref, cart.Ref));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    int linesBefore = level.Lines.Count;

    // When
    level.IsShowingRemoved = false;

    // Then
    Assert.Equal(1, linesBefore);
    Assert.Empty(level.Lines);
    Assert.Equal(2, level.Boxes.Count);
  }

  [Fact]
  public void Reload_WhileShowRemovedOff_KeepsARemovedLineThatIsNotWhollyRemoved()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    CodeLineDto calls = new CodeLineDto(order.Ref, cart.Ref, "calls", 2, null, IsRollUp: true, PlanStatus: RemovedStatus);
    openSystem.ScriptCodeMap(ApiScope, MapWithLines(new[] { order, cart }, calls));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.IsShowingRemoved = false;

    // Then
    MapLineViewModel line = Assert.Single(level.Lines);
    Assert.False(line.IsWhollyRemoved);
  }

  [Fact]
  public void Reload_WhileDiffsOnlyAndShowRemovedOff_HidesBoxesMarkedOutsideLessRemoved()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, cart));
    openSystem.OutsideDiffsLessRemoved.Add(cart.Ref);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.IsDiffsOnly = true;
    List<string> namesBefore = level.Boxes.Select(box => box.Name).ToList();

    // When
    level.IsShowingRemoved = false;

    // Then
    Assert.Equal(new[] { "Cart", "Order" }, namesBefore.Order());
    Assert.Equal(new[] { "Order" }, level.Boxes.Select(box => box.Name));
  }

  [Fact]
  public void Reload_WhileDiffsOnlyPrimarilyNodesAndShowRemovedOff_HidesBoxesMarkedOutsidePrimaryLessRemoved()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, cart));
    openSystem.OutsidePrimaryDiffsLessRemoved.Add(cart.Ref);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.IsDiffsOnly = true;
    level.IsPrimarilyNodes = true;
    List<string> namesBefore = level.Boxes.Select(box => box.Name).ToList();

    // When
    level.IsShowingRemoved = false;

    // Then
    Assert.Equal(new[] { "Cart", "Order" }, namesBefore.Order());
    Assert.Equal(new[] { "Order" }, level.Boxes.Select(box => box.Name));
  }

  [Fact]
  public void Reload_WithNoPlanOpenAndShowRemovedOff_HidesNothing()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    CodeLineDto calls = new CodeLineDto(order.Ref, cart.Ref, "calls", 1, null);
    openSystem.ScriptCodeMap(ApiScope, MapWithLines(new[] { order, cart }, calls));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.IsShowingRemoved = false;

    // Then
    Assert.Equal(2, level.Boxes.Count);
    Assert.Single(level.Lines);
    Assert.All(level.Boxes, box => Assert.False(box.IsRemoved));
  }

  [Fact]
  public void Changed_WhileDiffsOnly_HidesAndShowsBoxesByTheNewMarks()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, cart));
    openSystem.OutsideDiffs.Add(order.Ref);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.IsDiffsOnly = true;
    List<string> namesBefore = level.Boxes.Select(box => box.Name).ToList();

    // When
    openSystem.OutsideDiffs.Clear();
    openSystem.OutsideDiffs.Add(cart.Ref);
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);

    // Then
    Assert.Equal(new[] { "Cart" }, namesBefore);
    Assert.Equal(new[] { "Order" }, level.Boxes.Select(box => box.Name));
  }

  [Fact]
  public void Changed_WhileDiffsOnly_KeepsBoxesShownByHand()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, cart));
    openSystem.OutsideDiffs.Add(cart.Ref);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.IsDiffsOnly = true;
    level.Show(level.HiddenBoxes.ToList());

    // When
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);

    // Then
    Assert.Equal(new[] { "Cart", "Order" }, level.Boxes.Select(box => box.Name).Order());
  }

  [Fact]
  public void BoxMenu_WithNoPlan_HasNoRemove()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type)));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.RemoveCodeItem);
    Assert.False(level.RemoveSelectedCommand.CanExecute(null));
  }

  [Fact]
  public async Task Link_FromATypeUnderAPlan_AddsALink()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto entity = Box("T:Shop.Entity", "Entity", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, entity));
    openSystem.CodeLinkTargets = new[] { entity.Ref };
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    SourcePointDto derived = openSystem.TypeSourcePoints[1];

    // When
    level.StartLinking(level.Boxes[0], derived);
    await level.FinishLinkingOn(level.Boxes[1]);

    // Then
    IntegrationRef link = Assert.Single(openSystem.Current.Integrations).Link;
    Assert.Equal(LinkEndRef.ForCode(ItemKind.Type, Api, order.Ref.Key!), link.Source);
    Assert.Equal(LinkEndRef.ForCode(ItemKind.Type, Api, entity.Ref.Key!), link.Target);
    Assert.Equal(derived.Id, link.SourcePointId);
  }

  [Fact]
  public void StartLinking_BeforeTargetsArrive_StartsLinkingWithNoVerdicts()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    CodeLevelViewModel level = LevelLinkingOrderToEntity(runner, out FakeOpenSystem openSystem);

    // When
    level.StartLinking(level.Boxes[0], openSystem.TypeSourcePoints[1]);

    // Then
    Assert.NotNull(level.Linking);
    Assert.Null(level.Linking.Targets);
    Assert.Null(level.Linking.VerdictFor(level.Boxes[1]));
  }

  [Fact]
  public void StartLinking_WhenTargetsArrive_FillsTheVerdicts()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    CodeLevelViewModel level = LevelLinkingOrderToEntity(runner, out FakeOpenSystem openSystem);
    level.StartLinking(level.Boxes[0], openSystem.TypeSourcePoints[1]);

    // When
    runner.FinishWork();

    // Then
    Assert.NotNull(level.Linking!.VerdictFor(level.Boxes[1])?.Pair);
  }

  [Fact]
  public void StartLinking_ChangedBeforeTargetsArrive_DropsThem()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    CodeLevelViewModel level = LevelLinkingOrderToEntity(runner, out FakeOpenSystem openSystem);
    level.StartLinking(level.Boxes[0], openSystem.TypeSourcePoints[1]);

    // When
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    runner.FinishWork();

    // Then
    Assert.Null(level.Linking);
  }

  [Fact]
  public async Task FinishLinkingOn_BeforeTargetsArrive_WaitsThenLinks()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    CodeLevelViewModel level = LevelLinkingOrderToEntity(runner, out FakeOpenSystem openSystem);
    level.StartLinking(level.Boxes[0], openSystem.TypeSourcePoints[1]);

    // When
    Task finishing = level.FinishLinkingOn(level.Boxes[1]);
    bool isFinishedBeforeTargets = finishing.IsCompleted;
    runner.FinishWork();
    await finishing;

    // Then
    Assert.False(isFinishedBeforeTargets);
    IntegrationRef link = Assert.Single(openSystem.Current.Integrations).Link;
    Assert.Equal(LinkEndRef.ForCode(ItemKind.Type, Api, CodeKey.Parse("T:Shop.Entity")), link.Target);
  }

  [Fact]
  public void Expand_ReloadsInTheBackground_AndShowsTheExpandedBox()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId));
    openSystem.AnswerCodeMap(request =>
    {
      bool isOpen = request.Expanded.Contains(orders);
      CodeBoxDto box = new CodeBoxDto(orders, "Orders", "«component»", null, CodeOwnership.OtherOwned, true, isOpen, false, Array.Empty<CodeBoxDto>(), null, null, false);
      return MapOf(box);
    });
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope, null, runner);
    runner.FinishWork();

    // When
    level.ExpandCommand.Execute(level.Boxes[0]);
    bool isOpenBeforeTheWorkEnds = level.Boxes[0].IsExpanded;
    runner.FinishWork();

    // Then
    Assert.False(isOpenBeforeTheWorkEnds);
    Assert.True(level.Boxes[0].IsExpanded);
  }

  [Fact]
  public void Changed_WhileHidden_StillEndsLinking()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    CodeLevelViewModel level = LevelLinkingOrderToEntity(runner, out FakeOpenSystem openSystem);
    level.StartLinking(level.Boxes[0], openSystem.TypeSourcePoints[1]);
    runner.FinishWork();
    level.IsShown = false;

    // When
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);

    // Then
    Assert.Null(level.Linking);
  }

  [Fact]
  public void Reload_OlderResultArrivingLast_IsDropped()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    Queue<CodeMapDto> answers = new Queue<CodeMapDto>(new[]
    {
      MapOf(Box("T:Shop.Start", "Start", "«class»", CodeNodeKind.Type)),
      MapOf(Box("T:Shop.RunFirst", "RunFirst", "«class»", CodeNodeKind.Type)),
      MapOf(Box("T:Shop.RunSecond", "RunSecond", "«class»", CodeNodeKind.Type)),
    });
    openSystem.AnswerCodeMap(request => answers.Dequeue());
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope, null, runner);
    runner.FinishWork();
    level.Refresh();
    level.Refresh();

    // When
    runner.FinishWorkAt(1);
    runner.FinishWorkAt(0);

    // Then
    Assert.Equal("RunFirst", Assert.Single(level.Boxes).Name);
  }

  // A code level under a plan showing Order and Entity, where Core lets a link go to Entity.
  private static CodeLevelViewModel LevelLinkingOrderToEntity(HeldBackgroundRunner runner, out FakeOpenSystem openSystem)
  {
    openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto entity = Box("T:Shop.Entity", "Entity", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, entity));
    openSystem.CodeLinkTargets = new[] { entity.Ref };
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope, null, runner);
    runner.FinishWork();
    return level;
  }

  [Fact]
  public void DropFromPalette_MakesADraftAtTheSpot()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("N:Shop", "Shop", "«namespace»", CodeNodeKind.Namespace)));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    PaletteItemViewModel classItem = new PaletteItemViewModel(PaletteItemKind.Code, "«class»", CodeNodeKind.Type);
    MapDropSpot spot = new MapDropSpot(40, 60);

    // When
    PlanDraftPlace intoShop = level.DropFromPalette(classItem, spot, level.Boxes[0]);
    PlanDraftPlace atTheTop = level.DropFromPalette(classItem, spot, null);

    // Then
    Assert.Equal(PlanDraftPlace.InCode(Api, CodeKey.Parse("N:Shop")), intoShop);
    Assert.Equal(PlanDraftPlace.InCode(Api, null), atTheTop);
    Assert.Equal(spot, level.PendingDropSpot);
  }

  private static CodeLevelViewModel LevelWithOrderBox(
    CodeSpotDto? spot,
    FakeMachineSettings settings,
    ScriptedCodeEditorLauncher launcher,
    ScriptedDialogService dialogs)
  {
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type) with { Spot = spot };
    openSystem.ScriptCodeMap(ApiScope, MapOf(order));
    CodeEditorPicker picker = new CodeEditorPicker(settings, dialogs);
    CodeEditorOpener opener = new CodeEditorOpener(settings, launcher, picker, dialogs);

    CodeLevelViewModel level = new CodeLevelViewModel(
      openSystem,
      ApiScope,
      dialogs,
      scope => { },
      NoGeneration,
      () => CodeShowOptions.Default,
      opener.Open,
      new MapActivity(new InlineBackgroundRunner()));

    level.Selection.Replace(level.Boxes[0]);
    return level;
  }

  [Fact]
  public void ExpandDiffs_UnderAPlan_AddsTheKeptBoxesToTheOpenBoxes()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringOrderOpened(saveStatus: null);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.ExpandDiffsCommand.Execute(null);
    level.Refresh();

    // Then
    Assert.Contains(OrderRef, openSystem.CodeMapRequests[^1].Expanded);
  }

  [Fact]
  public void ExpandDiffs_WhenAnOpenedBoxIsDropped_ReadsTheMapAgain_WithoutIt()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringOrderOpened(saveStatus: RemovedStatus);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.IsShowingRemoved = false;

    // When
    level.ExpandDiffsCommand.Execute(null);

    // Then
    CodeMapRequest last = openSystem.CodeMapRequests[^1];
    Assert.Null(last.OpenDiffs);
    Assert.DoesNotContain(OrderRef, last.Expanded);
  }

  [Fact]
  public void ExpandDiffs_WhenEveryOpenedBoxIsKept_ShowsTheMapItRead_WithoutReadingAgain()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringOrderOpened(saveStatus: null);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    int readsBefore = openSystem.CodeMapRequests.Count;

    // When
    level.ExpandDiffsCommand.Execute(null);

    // Then
    CodeMapRequest read = Assert.Single(openSystem.CodeMapRequests.Skip(readsBefore));
    Assert.NotNull(read.OpenDiffs);
    Assert.True(level.Boxes.Single(box => box.Node == OrderRef).IsExpanded);
  }

  [Fact]
  public void ExpandDiffs_AfterOpening_AsksTheMapToFitToView()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringOrderOpened(saveStatus: null);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    List<MapViewRequest> requests = new List<MapViewRequest>();
    level.ViewRequested += (sender, request) => requests.Add(request);

    // When
    level.ExpandDiffsCommand.Execute(null);

    // Then
    Assert.Equal(new[] { MapViewRequest.FitToView }, requests);
  }

  [Fact]
  public void ExpandDiffs_LeavesBoxesThatWereAlreadyOpenOpen()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringOrderOpened(saveStatus: null);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    MapBoxViewModel root = level.Boxes.Single(box => box.Node == RootRef);
    level.ExpandCommand.Execute(root);

    // When
    level.ExpandDiffsCommand.Execute(null);
    level.Refresh();

    // Then
    Assert.Contains(RootRef, openSystem.CodeMapRequests[^1].Expanded);
  }

  [Fact]
  public void ExpandDiffs_SendsNoStartingBoxes()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringOrderOpened(saveStatus: null);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.ExpandDiffsCommand.Execute(null);

    // Then
    DiffOpeningRequest openDiffs = openSystem.CodeMapRequests.Select(request => request.OpenDiffs).OfType<DiffOpeningRequest>().Single();
    Assert.Empty(openDiffs.StartingBoxes);
  }

  [Fact]
  public void ExpandDiffs_WithNoPlanOpen_CannotRun()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type)));

    // When
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // Then
    Assert.False(level.ExpandDiffsCommand.CanExecute(null));
  }

  [Fact]
  public void BoxMenu_OnATypeUnderAPlan_HasExpandDiffsFromHere_RightAfterExpand()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: true), ApiScope);

    // When
    level.Selection.Replace(BoxOf(level, RootRef));

    // Then
    List<string> headers = level.BoxMenuItems.Select(item => item.Header).ToList();
    Assert.Equal(headers.IndexOf(MapText.Expand) + 1, headers.IndexOf(MapText.ExpandDiffsFromHere));
  }

  [Fact]
  public void BoxMenu_OnATypeWithNoPlanOpen_HasNoExpandDiffsFromHere()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: false), ApiScope);

    // When
    level.Selection.Replace(BoxOf(level, RootRef));

    // Then
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.ExpandDiffsFromHere);
  }

  [Fact]
  public void BoxMenu_OnAPackage_HasNoExpandDiffsFromHere()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: true), ApiScope);

    // When
    level.Selection.Replace(BoxOf(level, JsonRef));

    // Then
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.ExpandDiffsFromHere);
  }

  [Fact]
  public void SelectionMenu_WithATypeAndAPackageSelected_HasExpandDiffsFromHere()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: true), ApiScope);

    // When
    level.Selection.Replace(KeysOf(RootRef, JsonRef), Array.Empty<MapLineViewModel>());

    // Then
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.ExpandDiffsFromHere);
  }

  [Fact]
  public void SelectionMenu_WithOnlyPackagesSelected_HasNoExpandDiffsFromHere()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: true), ApiScope);

    // When
    level.Selection.Replace(KeysOf(JsonRef, StripeRef), Array.Empty<MapLineViewModel>());

    // Then
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.ExpandDiffsFromHere);
  }

  [Fact]
  public void ExpandDiffsFromHere_SendsTheShownSelectedSystemCodeBoxesAsStartingBoxes()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithTypesAndAPackage(isPlanOpen: true);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.Selection.Replace(BoxOf(level, OtherRef));
    level.HideCommand.Execute(null);
    level.Selection.Replace(KeysOf(OrderRef, SaveRef, JsonRef, OtherRef), Array.Empty<MapLineViewModel>());

    // When
    level.ExpandDiffsFromHereCommand.Execute(null);

    // Then
    DiffOpeningRequest openDiffs = openSystem.CodeMapRequests.Select(request => request.OpenDiffs).OfType<DiffOpeningRequest>().Single();
    Assert.Equal(new[] { OrderRef, SaveRef }.ToHashSet(), openDiffs.StartingBoxes.ToHashSet());
  }

  [Fact]
  public void ExpandDiffsFromHere_AfterOpening_AsksTheMapToFitToView()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: true), ApiScope);
    level.Selection.Replace(BoxOf(level, RootRef));
    List<MapViewRequest> requests = new List<MapViewRequest>();
    level.ViewRequested += (sender, request) => requests.Add(request);

    // When
    level.ExpandDiffsFromHereCommand.Execute(null);

    // Then
    Assert.Equal(new[] { MapViewRequest.FitToView }, requests);
  }

  [Fact]
  public void HideEverythingElse_HidesEveryOtherBox_AndListsThemInHiddenBoxes()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: false), ApiScope);
    level.Selection.Replace(BoxOf(level, RootRef));

    // When
    level.HideEverythingElseCommand.Execute(null);

    // Then
    Assert.Equal(new[] { "Root" }, level.Boxes.Select(box => box.Name));
    Assert.Equal(new[] { "Json", "Order", "Other", "Stripe" }, level.HiddenBoxes.Select(box => box.Name).Order());
  }

  [Fact]
  public void HideEverythingElse_WithATypeAndAPackageSelected_HidesThePackageToo()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: false), ApiScope);
    level.Selection.Replace(KeysOf(RootRef, JsonRef), Array.Empty<MapLineViewModel>());

    // When
    level.HideEverythingElseCommand.Execute(null);

    // Then
    Assert.Equal(new[] { "Root" }, level.Boxes.Select(box => box.Name));
  }

  [Fact]
  public void HideEverythingElse_ABoxBroughtBackFromShowOnlyDiffs_IsHiddenAgain()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto cart = Box("T:Shop.Cart", "Cart", "«class»", CodeNodeKind.Type);
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, cart));
    openSystem.OutsideDiffs.Add(cart.Ref);
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.IsDiffsOnly = true;
    level.Show(level.HiddenBoxes.ToList());
    level.Selection.Replace(BoxOf(level, order.Ref));

    // When
    level.HideEverythingElseCommand.Execute(null);

    // Then
    Assert.Equal(new[] { "Order" }, level.Boxes.Select(box => box.Name));
    Assert.Contains(level.HiddenBoxes, box => box.Name == "Cart");
  }

  [Fact]
  public void HideEverythingElse_WithNoPlanOpen_CanRun()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: false), ApiScope);

    // When
    level.Selection.Replace(BoxOf(level, RootRef));

    // Then
    Assert.True(level.HideEverythingElseCommand.CanExecute(null));
  }

  [Fact]
  public void ShowAllHidden_AfterHideEverythingElse_BringsEveryBoxBack()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: false), ApiScope);
    level.Selection.Replace(BoxOf(level, RootRef));
    level.HideEverythingElseCommand.Execute(null);

    // When
    level.ShowAllHiddenCommand.Execute(null);

    // Then
    Assert.Equal(new[] { "Json", "Order", "Other", "Root", "Stripe" }, level.Boxes.Select(box => box.Name).Order());
  }

  [Fact]
  public void BoxMenu_OnAType_HasHideEverythingElse_AfterHide()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: false), ApiScope);

    // When
    level.Selection.Replace(BoxOf(level, RootRef));

    // Then
    List<string> headers = level.BoxMenuItems.Select(item => item.Header).ToList();
    Assert.Equal(headers.IndexOf(MapText.Hide) + 1, headers.IndexOf(MapText.HideEverythingElse));
  }

  [Fact]
  public void SelectionMenu_WithSeveralSelected_HasHideEverythingElse()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: false), ApiScope);

    // When
    level.Selection.Replace(KeysOf(RootRef, OtherRef), Array.Empty<MapLineViewModel>());

    // Then
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.HideEverythingElse);
  }

  [Fact]
  public void BoxMenu_OnAPackage_HasNoHideEverythingElse()
  {
    // Given
    CodeLevelViewModel level = NewLevel(OpenSystemWithTypesAndAPackage(isPlanOpen: false), ApiScope);

    // When
    level.Selection.Replace(BoxOf(level, JsonRef));

    // Then
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.HideEverythingElse);
  }

  private static readonly CodeBoxRef SaveRef = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Order.Save"));
  private static readonly CodeBoxRef OtherRef = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Other"));
  private static readonly CodeBoxRef JsonRef = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("json@1.0.0"));
  private static readonly CodeBoxRef StripeRef = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("stripe@45.0.0"));

  // The Api level shows the Order type open with its Save() member, the Root and Other types,
  // and the Json and Stripe packages, with or without a plan open.
  private static FakeOpenSystem OpenSystemWithTypesAndAPackage(bool isPlanOpen)
  {
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    if (isPlanOpen)
    {
      OpenAPlan(openSystem);
    }

    CodeBoxDto save = Box("M:Shop.Order.Save", "Save()", "«method»", CodeNodeKind.Member);
    CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type) with { IsExpanded = true, Children = new[] { save } };
    CodeBoxDto root = Box("T:Shop.Root", "Root", "«class»", CodeNodeKind.Type);
    CodeBoxDto other = Box("T:Shop.Other", "Other", "«class»", CodeNodeKind.Type);
    CodeBoxDto json = PackageBox(JsonRef, "Json");
    CodeBoxDto stripe = PackageBox(StripeRef, "Stripe");
    openSystem.ScriptCodeMap(ApiScope, MapOf(order, root, other, json, stripe));
    return openSystem;
  }

  private static CodeBoxDto PackageBox(CodeBoxRef package, string name)
  {
    return new CodeBoxDto(package, name, "«package»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  [Fact]
  public void ExpandDiffsFromHere_BringsBackAHiddenBoxOnTheCallStack_AndKeepsItOpen()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringOrderOpenedOnTheCallStack();
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.Selection.Replace(BoxOf(level, OrderRef));
    level.HideCommand.Execute(null);
    level.Selection.Replace(BoxOf(level, RootRef));

    // When
    level.ExpandDiffsFromHereCommand.Execute(null);
    level.Refresh();

    // Then
    Assert.DoesNotContain(level.HiddenBoxes, box => box.Key == MapBoxViewModel.KeyOf(OrderRef));
    Assert.True(BoxOf(level, OrderRef).IsExpanded);
    Assert.Contains(OrderRef, openSystem.CodeMapRequests[^1].Expanded);
  }

  [Fact]
  public void ExpandDiffsFromHere_HidesTheChildrenOffTheCallStack_OfABroughtBackBox()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringOrderOpenedOnTheCallStack();
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.Selection.Replace(BoxOf(level, OrderRef));
    level.HideCommand.Execute(null);
    level.Selection.Replace(BoxOf(level, RootRef));

    // When
    level.ExpandDiffsFromHereCommand.Execute(null);

    // Then
    Assert.Contains(level.HiddenBoxes, box => box.Key == MapBoxViewModel.KeyOf(LoadRef));
    Assert.Equal(new[] { "Save()" }, BoxOf(level, OrderRef).Children.Select(box => box.Name));
  }

  [Fact]
  public void ExpandDiffs_FromTheViewMenu_BringsNothingBack()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemAnsweringOrderOpenedOnTheCallStack();
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    level.Selection.Replace(BoxOf(level, OrderRef));
    level.HideCommand.Execute(null);

    // When
    level.ExpandDiffsCommand.Execute(null);

    // Then
    Assert.Contains(level.HiddenBoxes, box => box.Key == MapBoxViewModel.KeyOf(OrderRef));
  }

  private static readonly CodeBoxRef LoadRef = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Order.Load"));

  // Under a plan, the Api level shows the Order and Root types. Asked to open diffs, Core opens
  // Order, which holds Save() and Load(); from starting boxes it names Root, Order and Save() on
  // the call stack, and with none it names nothing.
  private static FakeOpenSystem OpenSystemAnsweringOrderOpenedOnTheCallStack()
  {
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto save = Box("M:Shop.Order.Save", "Save()", "«method»", CodeNodeKind.Member) with { PlanStatus = ModifiedStatus };
    CodeBoxDto load = Box("M:Shop.Order.Load", "Load()", "«method»", CodeNodeKind.Member);
    openSystem.AnswerCodeMap(request =>
    {
      bool isOrderOpen = request.OpenDiffs is not null || request.Expanded.Contains(OrderRef);
      CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type) with { PlanStatus = ModifiedStatus };
      CodeBoxDto root = Box("T:Shop.Root", "Root", "«class»", CodeNodeKind.Type);
      order = isOrderOpen ? order with { IsExpanded = true, Children = new[] { save, load } } : order;
      CodeBoxRef[]? opened = request.OpenDiffs is null ? null : new[] { OrderRef };
      CodeBoxRef[]? callStack = CallStackFor(request.OpenDiffs);
      return MapOf(order, root) with { OpenedDiffs = opened, CallStack = callStack };
    });
    return openSystem;
  }

  private static CodeBoxRef[]? CallStackFor(DiffOpeningRequest? openDiffs)
  {
    if (openDiffs is null)
    {
      return null;
    }

    if (openDiffs.StartingBoxes.Count == 0)
    {
      return Array.Empty<CodeBoxRef>();
    }

    return new[] { RootRef, OrderRef, SaveRef };
  }

  private static MapBoxViewModel BoxOf(CodeLevelViewModel level, CodeBoxRef node) => level.Boxes.Single(box => box.Node == node);

  private static string[] KeysOf(params CodeBoxRef[] nodes) => nodes.Select(MapBoxViewModel.KeyOf).ToArray();

  private static readonly CodeBoxRef OrderRef = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"));
  private static readonly CodeBoxRef RootRef = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Root"));

  // Under a plan, the Api level shows the Order and Root types, each closed unless it's expanded.
  // Asked to open diffs, Core opens Order, which holds Save() with the given status.
  private static FakeOpenSystem OpenSystemAnsweringOrderOpened(PlanStatusDto? saveStatus)
  {
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxDto save = Box("M:Shop.Order.Save", "Save()", "«method»", CodeNodeKind.Member) with { PlanStatus = saveStatus };
    openSystem.AnswerCodeMap(request =>
    {
      bool isOrderOpen = request.OpenDiffs is not null || request.Expanded.Contains(OrderRef);
      bool isRootOpen = request.Expanded.Contains(RootRef);
      CodeBoxDto order = Box("T:Shop.Order", "Order", "«class»", CodeNodeKind.Type);
      CodeBoxDto root = Box("T:Shop.Root", "Root", "«class»", CodeNodeKind.Type);
      order = isOrderOpen ? order with { IsExpanded = true, Children = new[] { save } } : order;
      root = isRootOpen ? root with { IsExpanded = true } : root;
      CodeBoxRef[]? opened = request.OpenDiffs is null ? null : new[] { OrderRef };
      return MapOf(order, root) with { OpenedDiffs = opened };
    });
    return openSystem;
  }

  private static void OpenAPlan(FakeOpenSystem openSystem)
  {
    ItemId planId = ItemId.Parse("add-payments");
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
  }

  internal static FakeOpenSystem OpenSystemWithApi(bool hasCode)
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null, null);
    if (hasCode)
    {
      openSystem.GenerateCode(new[] { new BuildUnitRef(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>()).GetAwaiter().GetResult();
    }

    return openSystem;
  }

  internal static CodeLevelViewModel NewLevel(FakeOpenSystem openSystem, CodeScopeRef scope, Action<CodeScopeRef>? openCode = null, IBackgroundRunner? runner = null)
  {
    Action<CodeScopeRef> open = openCode ?? (opened => { });
    MapActivity activity = new MapActivity(runner ?? new InlineBackgroundRunner());
    return new CodeLevelViewModel(openSystem, scope, new ScriptedDialogService(), open, NoGeneration, () => CodeShowOptions.Default, NoCodeEditor.Open, activity);
  }

  private static CodeMapDto MapWithLines(IReadOnlyList<CodeBoxDto> boxes, params CodeLineDto[] lines)
  {
    return new CodeMapDto(boxes, lines, new[] { new CodeCrumbDto("Orders API", ApiScope) });
  }

  internal static CodeMapDto MapOf(params CodeBoxDto[] boxes)
  {
    return new CodeMapDto(boxes, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) });
  }

  internal static CodeBoxDto Box(string key, string name, string kindLabel, CodeNodeKind kind, CodeOwnership ownership = CodeOwnership.Viewed)
  {
    CodeBoxRef box = CodeBoxRef.ForNode(Api, CodeKey.Parse(key));
    bool canExpand = kind != CodeNodeKind.Member;
    return new CodeBoxDto(box, name, kindLabel, kind, ownership, canExpand, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  [Fact]
  public void SelectionMenuItems_AllPackages_OffersGroupPackages()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(PackageBox("serilog@3.1.0", "Serilog"), PackageBox("nlog@5.2.0", "NLog")));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CodeLevelViewModel level = new CodeLevelViewModel(openSystem, ApiScope, dialogs, opened => { }, NoGeneration, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes.Select(box => box.Key).ToList(), Array.Empty<MapLineViewModel>());
    PackageGroupDialogViewModel? shown = null;
    dialogs.AnswerDialog(dialog =>
    {
      shown = (PackageGroupDialogViewModel)dialog;
      return false;
    });

    // When
    MapMenuItemViewModel item = Assert.Single(level.SelectionMenuItems, candidate => candidate.Header == MapText.GroupPackages);
    item.Command.Execute(null);

    // Then
    Assert.NotNull(shown);
    Assert.Equal(DialogText.AddPackageGroupTitle, shown.Title);
  }

  [Fact]
  public void BoxMenuItems_OnePackage_OffersGroupPackages()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.ScriptCodeMap(ApiScope, MapOf(PackageBox("serilog@3.1.0", "Serilog")));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.GroupPackages);
  }

  [Fact]
  public async Task DropPackages_OntoAClosedGroup_MovesThemAndOpensIt()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.StartWithExternalPackages(new ExternalPackageDto("nlog@5.2.0", "NLog", "5.2.0", false));
    openSystem.StartWithPackageGroups(new PackageGroupDto(LoggingId, "Logging", null, Array.Empty<string>()));
    openSystem.ScriptCodeMap(ApiScope, MapOf(PackageBox("nlog@5.2.0", "NLog"), LoggingBox()));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    MapBoxViewModel nlog = level.Boxes[0];
    MapBoxViewModel logging = level.Boxes[1];

    // When
    await level.DropPackages(new[] { nlog.Key }, logging.Key);

    // Then
    Assert.Equal(new[] { "NLog" }, Assert.Single(openSystem.Current.PackageGroups).PackageNames);
    Assert.Equal(ApiScope, openSystem.LastGroupHome);
    Assert.Contains(logging.Node!.Value, openSystem.CodeMapRequests[^1].Expanded);
  }

  [Fact]
  public async Task DropPackages_OutOfTheirGroup_CallsMoveWithNoGroupAndTheLevelsScope()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.StartWithExternalPackages(new ExternalPackageDto("serilog@3.1.0", "Serilog", "3.1.0", false, null, LoggingId));
    openSystem.StartWithPackageGroups(new PackageGroupDto(LoggingId, "Logging", null, new[] { "Serilog" }));
    openSystem.ScriptCodeMap(ApiScope, MapOf(LoggingBox(PackageBox("serilog@3.1.0", "Serilog"))));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);
    MapBoxViewModel serilog = level.Boxes[0].Children[0];

    // When
    await level.DropPackages(new[] { serilog.Key }, null);

    // Then
    Assert.Empty(Assert.Single(openSystem.Current.PackageGroups).PackageNames);
    Assert.Null(Assert.Single(openSystem.Current.ExternalPackages).GroupId);
    Assert.Equal(ApiScope, openSystem.LastGroupHome);
  }

  [Fact]
  public void BoxMenuItems_OnAGroup_OffersEditRenameAndUngroup()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.StartWithExternalPackages(new ExternalPackageDto("serilog@3.1.0", "Serilog", "3.1.0", false, null, LoggingId));
    openSystem.StartWithPackageGroups(new PackageGroupDto(LoggingId, "Logging", null, new[] { "Serilog" }));
    openSystem.ScriptCodeMap(ApiScope, MapOf(LoggingBox()));
    CodeLevelViewModel level = NewLevel(openSystem, ApiScope);

    // When
    level.Selection.Replace(level.Boxes[0]);

    // Then
    List<string> headers = level.BoxMenuItems.Select(item => item.Header).ToList();
    Assert.Contains(MapText.EditPackageGroup, headers);
    Assert.Contains(MapText.RenamePackageGroup, headers);
    Assert.Contains(MapText.Ungroup, headers);
    Assert.DoesNotContain(MapText.GroupPackages, headers);
  }

  [Fact]
  public void Ungroup_CallsRemovePackageGroupWithoutAsking()
  {
    // Given
    FakeOpenSystem openSystem = OpenSystemWithApi(hasCode: true);
    openSystem.StartWithExternalPackages(new ExternalPackageDto("serilog@3.1.0", "Serilog", "3.1.0", false, null, LoggingId));
    openSystem.StartWithPackageGroups(new PackageGroupDto(LoggingId, "Logging", null, new[] { "Serilog" }));
    openSystem.ScriptCodeMap(ApiScope, MapOf(LoggingBox()));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CodeLevelViewModel level = new CodeLevelViewModel(openSystem, ApiScope, dialogs, opened => { }, NoGeneration, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);

    // When
    MapMenuItemViewModel ungroup = Assert.Single(level.BoxMenuItems, item => item.Header == MapText.Ungroup);
    ungroup.Command.Execute(null);

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Contains(nameof(IOpenSystem.RemovePackageGroup), openSystem.Calls);
    Assert.Empty(openSystem.Current.PackageGroups);
    Assert.Null(Assert.Single(openSystem.Current.ExternalPackages).GroupId);
  }

  private static CodeBoxDto LoggingBox(params CodeBoxDto[] children)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(LoggingId));
    return new CodeBoxDto(box, "Logging", "«package group»", null, CodeOwnership.External, true, children.Length > 0, true, children, null, null, false);
  }

  private static CodeBoxDto PackageBox(string key, string name)
  {
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage(key));
    return new CodeBoxDto(box, name, "«external package»", null, CodeOwnership.External, true, false, true, Array.Empty<CodeBoxDto>(), null, null, false);
  }
}
