using System.Globalization;
using VizArchitect.App.Desktop.Launching;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class ComponentLevelViewModelTests
{
  private static readonly Func<IReadOnlyList<BuildUnitRef>, Task> NoGeneration = refs => Task.CompletedTask;
  private static readonly Action<CodeScopeRef> NoCode = scope => { };
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [Fact]
  public void Boxes_AreItsComponentsBuildUnits()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    openSystem.AddBuildUnit(ItemId.Parse("billing"), ItemId.Parse("worker"), "Billing worker", null, null, null);

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    MapBoxViewModel box = Assert.Single(level.Boxes);
    Assert.Equal("api", box.Key);
    Assert.Equal("Orders API", box.Name);
  }

  [Fact]
  public void Boxes_ReloadWhenABuildUnitIsAdded()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);

    // Then
    Assert.Equal("api", Assert.Single(level.Boxes).Key);
  }

  [Fact]
  public void Depth_IsOne()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.Equal(2, level.Depth);
  }

  [Fact]
  public void FoldsBoxes_IsTrue()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.True(level.FoldsBoxes);
  }

  [Fact]
  public void EmptyHint_IsTheAddBuildUnitHint()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.Equal(MapText.EmptyComponentHint, level.EmptyHint);
    Assert.True(level.IsEmpty);
  }

  [Fact]
  public void IsEmpty_IsFalseOnceABuildUnitIsAdded()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);

    // Then
    Assert.False(level.IsEmpty);
  }

  [Fact]
  public void MapMenuItems_AreAddBuildUnitAndAddRegion()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.Equal(new[] { MapText.AddBuildUnit, MapText.AddRegion }, level.MapMenuItems.Select(item => item.Header));
  }

  [Fact]
  public async Task AddBuildUnitCommand_ShowsTheAddBuildUnitDialog()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    string? titleShown = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      BuildUnitDialogViewModel dialog = (BuildUnitDialogViewModel)dialogViewModel;
      titleShown = dialog.Title;
      dialog.IdText = "api";
      dialog.Name = "Orders API";
      return dialog.Confirm();
    });

    // When
    await level.AddBuildUnitCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(DialogText.AddBuildUnitTitle, titleShown);
    Assert.Equal("api", Assert.Single(level.Boxes).Key);
    Assert.True(openSystem.HasUnsavedChanges);
  }

  [Fact]
  public void BoxMenuItems_AreOpenEditRenameEditCodeGenerateExpandHideRemove()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    List<string> headers = level.BoxMenuItems.Select(item => item.Header).ToList();
    Assert.Equal(new[] { MapText.Open, MapText.OpenInNewTab, MapText.SplitToNewWindow, MapText.EditBuildUnit, MapText.RenameBuildUnit, MapText.EditCode, MapText.GenerateCode, MapText.Expand, MapText.Hide, MapText.ShowConnectionsTo, MapText.ShowConnectionsFrom, MapText.RemoveBuildUnit }, headers);
  }

  [Fact]
  public async Task RemoveBuildUnit_AsksFirstThenRemovesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Equal(string.Format(CultureInfo.CurrentCulture, DialogText.RemoveBuildUnitQuestionFormat, "Orders API"), question);
    Assert.Empty(level.Boxes);
    Assert.Empty(openSystem.Current.Components[0].BuildUnits);
  }

  [Fact]
  public async Task RemoveBuildUnit_Cancelled_KeepsIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Single(level.Boxes);
  }

  [Fact]
  public void Reload_GivesARenamedBuildUnitItsPreviousKey()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId oldId = ItemId.Parse("api");
    ItemId newId = ItemId.Parse("web-api");
    openSystem.AddBuildUnit(OrdersId, oldId, "Orders API", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("worker"), "Worker", null, null, null);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    openSystem.EditBuildUnit(OrdersId, oldId, newId, "Web API", null, null, null);

    // Then
    Assert.Equal(oldId.Value, level.Boxes.Single(box => box.Key == newId.Value).PreviousKey);
    Assert.Null(level.Boxes.Single(box => box.Key == "worker").PreviousKey);
  }

  [Fact]
  public void Changed_WhileHidden_DoesNotAskForTheCodeMap()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.IsShown = false;
    int requestsBefore = openSystem.CodeMapRequests.Count;

    // When
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);

    // Then
    Assert.Equal(requestsBefore, openSystem.CodeMapRequests.Count);
    Assert.Empty(level.Boxes);
  }

  [Fact]
  public void IsShown_AfterAChangeWhileHidden_ShowsTheChange()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.IsShown = false;
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);

    // When
    level.IsShown = true;

    // Then
    Assert.Equal("api", Assert.Single(level.Boxes).Key);
  }

  [Fact]
  public void IsShown_AfterAnIdChangeWhileHidden_KeepsTheBoxsSpot()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId firstId = ItemId.Parse("api");
    ItemId secondId = ItemId.Parse("web-api");
    ItemId lastId = ItemId.Parse("orders-api");
    openSystem.AddBuildUnit(OrdersId, firstId, "Orders API", null, null, null);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.IsShown = false;
    openSystem.EditBuildUnit(OrdersId, firstId, secondId, "Web API", null, null, null);
    openSystem.EditBuildUnit(OrdersId, secondId, lastId, "Orders API", null, null, null);

    // When
    level.IsShown = true;

    // Then
    MapBoxViewModel box = Assert.Single(level.Boxes);
    Assert.Equal(lastId.Value, box.Key);
    Assert.Equal(firstId.Value, box.PreviousKey);
  }

  [Fact]
  public void Reload_TakesEveryLineFromTheCodeMap()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    IntegrationDto ordersLink = PackageLink(OrdersId, "web", "domain");
    openSystem.StartWithIntegrations(ordersLink);
    CodeBoxRef web = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("web")));
    CodeBoxRef domain = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("domain")));
    CodeLineDto shared = new CodeLineDto(web, domain, "package reference", 3, null, IsRollUp: true, Link: ordersLink.Link);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(Array.Empty<CodeBoxDto>(), new[] { shared }, Array.Empty<CodeCrumbDto>()));

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    MapLineViewModel line = Assert.Single(level.Lines);
    Assert.Equal(ordersLink.Link, line.Link);
    Assert.Equal("web", line.SourceKey);
    Assert.Equal("domain", line.TargetKey);
    Assert.Equal("package reference", line.Label);
    Assert.Equal(3, line.Count);
    Assert.True(line.IsRollUp);
  }

  [Fact]
  public async Task ShowBreakdown_SavedLineWithRollUp_ListsTheSavedLinkThenNestedCounts()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    IntegrationDto saved = PackageLink(OrdersId, "web", "domain");
    CodeBoxRef web = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("web")));
    CodeBoxRef domain = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("domain")));
    PatternCountDto[] found = { new PatternCountDto("calls", 2004), new PatternCountDto("inherits", 3) };
    PatternCountDto[] breakdown = { new PatternCountDto("references", 2007, found) };
    LinkPointNamesDto points = new LinkPointNamesDto("source reference", "source code");
    CodeLineDto shared = new CodeLineDto(web, domain, "package reference", 2007, null, ArrowHeadStyle.Open, breakdown, IsRollUp: true, Link: saved.Link, LinkPoints: points);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(Array.Empty<CodeBoxDto>(), new[] { shared }, Array.Empty<CodeCrumbDto>()));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(Assert.Single(level.Lines));

    // When
    await level.ShowBreakdownCommand.ExecuteAsync(null);

    // Then
    string expected = string.Join(
      Environment.NewLine,
      "2007 links from \"Web\" to \"Domain\":",
      "source reference → source code (saved)",
      "references: 2007 (calls: 2004, inherits: 3)");

    Assert.Equal(expected, Assert.Single(dialogs.InfoShown).Message);
  }

  [Fact]
  public void LineMenu_SharedLine_HasRemoveAndShowBreakdown()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    IntegrationDto saved = PackageLink(OrdersId, "web", "domain");
    openSystem.StartWithIntegrations(saved);
    CodeBoxRef web = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("web")));
    CodeBoxRef domain = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("domain")));
    CodeLineDto shared = new CodeLineDto(web, domain, "package reference", 2, null, IsRollUp: true, Link: saved.Link);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(Array.Empty<CodeBoxDto>(), new[] { shared }, Array.Empty<CodeCrumbDto>()));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(Assert.Single(level.Lines));

    // Then
    Assert.Equal(new[] { MapText.RemoveIntegration, MapText.ShowBreakdown }, level.LineMenuItems.Select(item => item.Header));
  }

  [Fact]
  public void LineMenu_RollUpOnlyLine_HasShowBreakdownOnly()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    CodeBoxRef web = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("web")));
    CodeBoxRef domain = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("domain")));
    CodeLineDto missing = new CodeLineDto(web, domain, "package reference", 2, null, IsRollUp: true, IsMissingReference: true);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(Array.Empty<CodeBoxDto>(), new[] { missing }, Array.Empty<CodeCrumbDto>()));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(Assert.Single(level.Lines));

    // Then
    Assert.Equal(new[] { MapText.ShowBreakdown }, level.LineMenuItems.Select(item => item.Header));
  }

  [Fact]
  public void SelectedMissingReferenceLine_ShowsTheMissingReferenceText()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    CodeBoxRef web = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("web")));
    CodeBoxRef domain = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("domain")));
    CodeLineDto missing = new CodeLineDto(web, domain, "package reference", 2, null, IsRollUp: true, IsMissingReference: true);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(Array.Empty<CodeBoxDto>(), new[] { missing }, Array.Empty<CodeCrumbDto>()));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(Assert.Single(level.Lines));

    // Then
    string expected = string.Format(CultureInfo.CurrentCulture, MapText.MissingReferenceFormat, "Web", "Domain");
    Assert.Equal(expected, level.MismatchText);
  }

  [Fact]
  public void SourcePointsOf_ABuildUnit_IsTheBuiltInSourcePoints()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    IReadOnlyList<SourcePointDto> points = level.SourcePointsOf(level.Boxes[0]);

    // Then
    Assert.Equal(new[] { "package manager", "source reference" }, points.Select(point => point.Name));
  }

  [Fact]
  public void StartLinking_SelectsTheSourceAndHoldsItsLinkTargets()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    MapBoxViewModel web = level.Boxes.Single(box => box.Key == "web");
    SourcePointDto packageManager = level.SourcePointsOf(web)[0];

    // When
    level.StartLinking(web, packageManager);

    // Then
    Assert.Same(web, level.Selection.SingleBox);
    LinkingViewModel linking = Assert.IsType<LinkingViewModel>(level.Linking);
    Assert.Same(web, linking.Source);
    Assert.Equal(packageManager, linking.SourcePoint);
    Assert.Equal(new[] { ItemId.Parse("domain") }, linking.Targets!.Targets.Keys);
  }

  [Fact]
  public async Task FinishLinkingOn_ValidTarget_AddsTheLinkAndEndsLinking()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = LevelLinkingFromWeb(openSystem, new ScriptedDialogService());
    MapBoxViewModel domain = level.Boxes.Single(box => box.Key == "domain");

    // When
    await level.FinishLinkingOn(domain);

    // Then
    IntegrationDto added = Assert.Single(openSystem.Current.Integrations);
    Assert.Equal(PackageLink(OrdersId, "web", "domain").Link, added.Link);
    Assert.Null(level.Linking);
    Assert.Single(level.Lines);
  }

  [Fact]
  public async Task FinishLinkingOn_RefusedTarget_CancelsWithoutAdding()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.RefuseAsTarget(ItemId.Parse("domain"), "This would make a loop.");
    ComponentLevelViewModel level = LevelLinkingFromWeb(openSystem, new ScriptedDialogService());
    MapBoxViewModel domain = level.Boxes.Single(box => box.Key == "domain");

    // When
    await level.FinishLinkingOn(domain);

    // Then
    Assert.Empty(openSystem.Current.Integrations);
    Assert.Null(level.Linking);
  }

  [Fact]
  public async Task FinishLinkingOn_TheSource_KeepsLinking()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = LevelLinkingFromWeb(openSystem, new ScriptedDialogService());
    MapBoxViewModel web = level.Boxes.Single(box => box.Key == "web");

    // When
    await level.FinishLinkingOn(web);

    // Then
    Assert.NotNull(level.Linking);
    Assert.Empty(openSystem.Current.Integrations);
  }

  [Fact]
  public async Task FinishLinkingOn_CoreRefuses_ShowsTheErrorAndEndsLinking()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ComponentLevelViewModel level = LevelLinkingFromWeb(openSystem, dialogs);
    MapBoxViewModel domain = level.Boxes.Single(box => box.Key == "domain");
    openSystem.FailNextWith("Already linked.");

    // When
    await level.FinishLinkingOn(domain);

    // Then
    Assert.Equal(new[] { "Already linked." }, dialogs.ErrorsShown);
    Assert.Null(level.Linking);
  }

  [Fact]
  public async Task FinishLinkingInEmptySpace_Ok_AddsTheBuildUnitAndLinksItThroughTheFirstPair()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ComponentLevelViewModel level = LevelLinkingFromWeb(openSystem, dialogs);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      BuildUnitDialogViewModel dialog = (BuildUnitDialogViewModel)dialogViewModel;
      dialog.IdText = "data";
      dialog.Name = "Data";
      return dialog.Confirm();
    });

    // When
    await level.FinishLinkingInEmptySpace();

    // Then
    Assert.Contains(level.Boxes, box => box.Key == "data");
    IntegrationDto added = Assert.Single(openSystem.Current.Integrations);
    Assert.Equal(PackageLink(OrdersId, "web", "data").Link, added.Link);
    Assert.Null(level.Linking);
  }

  [Fact]
  public async Task FinishLinkingInEmptySpace_Cancel_AddsNothingAndEndsLinking()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ComponentLevelViewModel level = LevelLinkingFromWeb(openSystem, dialogs);
    dialogs.AnswerDialog(dialogViewModel => false);

    // When
    await level.FinishLinkingInEmptySpace();

    // Then
    Assert.Equal(2, level.Boxes.Count);
    Assert.Empty(openSystem.Current.Integrations);
    Assert.Null(level.Linking);
  }

  [Fact]
  public void CancelLinking_EndsLinkingAndKeepsTheSourceSelected()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = LevelLinkingFromWeb(openSystem, new ScriptedDialogService());

    // When
    level.CancelLinking();

    // Then
    Assert.Null(level.Linking);
    Assert.Equal("web", level.Selection.SingleBox?.Key);
  }

  [Fact]
  public async Task OpenSystemChanged_WhileLinking_EndsLinking()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = LevelLinkingFromWeb(openSystem, new ScriptedDialogService());

    // When
    await openSystem.Save("/systems/shop");

    // Then
    Assert.Null(level.Linking);
  }

  [Fact]
  public void RemoveSelected_WhileLinking_CannotExecute()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = LevelLinkingFromWeb(openSystem, new ScriptedDialogService());

    // When
    bool canRemoveWhileLinking = level.RemoveSelectedCommand.CanExecute(null);
    level.CancelLinking();
    bool canRemoveAfter = level.RemoveSelectedCommand.CanExecute(null);

    // Then
    Assert.False(canRemoveWhileLinking);
    Assert.True(canRemoveAfter);
  }

  [Fact]
  public void SelectionReplace_WithALineThenABox_KeepsOnlyTheLast()
  {
    // Given
    ComponentLevelViewModel level = LevelWithWebToDomainLink(NewOpenSystemWithOrders(), new ScriptedDialogService());
    level.Selection.Replace(level.Boxes[0]);

    // When
    level.Selection.Replace(level.Lines[0]);
    MapBoxViewModel? boxAfterSelectingLine = level.Selection.SingleBox;
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.Null(boxAfterSelectingLine);
    Assert.Null(level.Selection.SingleLine);
  }

  [Fact]
  public void Reload_LeavesOutLinksBetweenSystems()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    LinkEndRef shop = LinkEndRef.ForSystem(openSystem.Current.Id);
    LinkEndRef payments = LinkEndRef.ForExternalSystem(ItemId.Parse("payments"));

    IntegrationRef systemLink = new IntegrationRef(
      shop,
      ItemId.Parse("system-dependency"),
      payments,
      ItemId.Parse("system-dependency-target"),
      ItemId.Parse("calls-out-to"));

    openSystem.StartWithIntegrations(new IntegrationDto(systemLink, "calls out to", false));

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.Empty(level.Lines);
  }

  [Fact]
  public async Task RemoveSelected_WithALineSelected_RemovesItWithoutAsking()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ComponentLevelViewModel level = LevelWithWebToDomainLink(openSystem, dialogs);
    level.Selection.Replace(level.Lines[0]);

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(openSystem.Current.Integrations);
    Assert.Empty(level.Lines);
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Equal(2, level.Boxes.Count);
  }

  [Fact]
  public void LineMenu_Remove_RemovesTheLine()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = LevelWithWebToDomainLink(openSystem, new ScriptedDialogService());
    level.Selection.Replace(level.Lines[0]);

    // When
    MapMenuItemViewModel item = Assert.Single(level.LineMenuItems);
    item.Command.Execute(null);

    // Then
    Assert.Equal(MapText.RemoveIntegration, item.Header);
    Assert.Empty(openSystem.Current.Integrations);
  }

  [Fact]
  public async Task RemoveBuildUnit_WithLinks_AsksWithTheLinksListedByPattern()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("data"), "Data", null, null, null);
    openSystem.StartWithIntegrations(PackageLink(OrdersId, "web", "domain"), PackageLink(OrdersId, "domain", "data"));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "domain"));

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    string expected = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveWithLinksQuestionFormat, "Domain")
      + Environment.NewLine
      + string.Format(CultureInfo.CurrentCulture, DialogText.LinkCountLineFormat, "package reference", 2);
    Assert.Equal(expected, Assert.Single(dialogs.ConfirmQuestionsAsked));
  }

  [Fact]
  public async Task RemoveBuildUnit_WithoutLinks_AsksTheUsualQuestion()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    ComponentLevelViewModel level = LevelWithWebToDomainLink(openSystem, dialogs);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("data"), "Data", null, null, null);
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "data"));

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    string expected = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveBuildUnitQuestionFormat, "Data");
    Assert.Equal(expected, Assert.Single(dialogs.ConfirmQuestionsAsked));
  }

  private static ComponentLevelViewModel LevelWithWebToDomainLink(FakeOpenSystem openSystem, ScriptedDialogService dialogs)
  {
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    openSystem.StartWithIntegrations(PackageLink(OrdersId, "web", "domain"));
    return new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
  }

  private static ComponentLevelViewModel LevelLinkingFromWeb(FakeOpenSystem openSystem, ScriptedDialogService dialogs)
  {
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    MapBoxViewModel web = level.Boxes.Single(box => box.Key == "web");
    level.StartLinking(web, level.SourcePointsOf(web)[0]);
    return level;
  }

  private static IntegrationDto PackageLink(ItemId componentId, string sourceId, string targetId)
  {
    LinkEndRef source = LinkEndRef.ForBuildUnit(componentId, ItemId.Parse(sourceId));
    LinkEndRef target = LinkEndRef.ForBuildUnit(componentId, ItemId.Parse(targetId));
    IntegrationRef link = new IntegrationRef(
      source,
      ItemId.Parse("package-manager"),
      target,
      ItemId.Parse("package"),
      ItemId.Parse("package-reference"));

    return new IntegrationDto(link, "package reference", false);
  }

  [Fact]
  public void WhileReadOnly_AddEditRemoveAndLinkingAreOff_OpenExpandAndHideStayOn()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);
    bool couldExpand = level.ExpandCommand.CanExecute(null);

    // When
    openSystem.LockBy(EditLockHolder.CliSession, new DateTimeOffset(2026, 11, 30, 10, 42, 0, TimeSpan.Zero));
    level.Selection.Replace(level.Boxes[0]);
    MapBoxViewModel box = level.Boxes[0];

    // Then
    Assert.True(level.IsReadOnly);
    Assert.False(level.AddBuildUnitCommand.CanExecute(null));
    Assert.False(level.EditBuildUnitCommand.CanExecute(null));
    Assert.False(level.RenameBuildUnitCommand.CanExecute(null));
    Assert.False(level.EditCodeCommand.CanExecute(null));
    Assert.False(level.GenerateCodeCommand.CanExecute(null));
    Assert.False(level.RemoveSelectedCommand.CanExecute(null));
    Assert.Empty(level.SourcePointsOf(box));
    Assert.True(level.OpenBoxCommand.CanExecute(new BoxOpenRequest(box, OpenWay.InPlace)));
    Assert.Equal(couldExpand, level.ExpandCommand.CanExecute(null));
    Assert.True(level.HideCommand.CanExecute(null));
  }

  [Fact]
  public async Task OpenInEditor_BuildUnitWithAProjectFile_OpensThatFile()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    string projectPath = Path.GetFullPath("/code/shop/src/Orders.Api/Orders.Api.csproj");
    CodeSpotDto spot = new CodeSpotDto(projectPath, CodePath.Parse("src/Orders.Api/Orders.Api.csproj"), null, null);
    CodeBoxRef apiRef = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, apiId));
    CodeBoxDto apiBox = new CodeBoxDto(apiRef, "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false, Spot: spot);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { apiBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.Editor = new CodeEditorDto(KnownCodeEditors.RiderId, null);
    ScriptedCodeEditorLauncher launcher = new ScriptedCodeEditorLauncher();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CodeEditorOpener opener = new CodeEditorOpener(settings, launcher, new CodeEditorPicker(settings, dialogs), dialogs);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, opener.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes.Single(box => box.Id == apiId));

    // When
    await level.OpenInEditorCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(spot, Assert.Single(launcher.Opened).Spot);
  }

  [Fact]
  public void BoxMenuItems_BuildUnitWithAFileCodePath_IncludeOpenInEditor()
  {
    // Given
    CodeSpotDto spot = new CodeSpotDto(Path.GetFullPath("/code/shop/src/Api/Api.csproj"), CodePath.Parse("src/Api/Api.csproj"), null, null);
    ComponentLevelViewModel level = LevelWithApiBox(spot);

    // When
    IReadOnlyList<MapMenuItemViewModel> items = level.BoxMenuItems;

    // Then
    Assert.Contains(items, item => item.Header == MapText.OpenInEditor);
  }

  [Fact]
  public void BoxMenuItems_BuildUnitWithAFolderCodePath_LeaveOutOpenInEditor()
  {
    // Given
    ComponentLevelViewModel level = LevelWithApiBox(null);

    // When
    IReadOnlyList<MapMenuItemViewModel> items = level.BoxMenuItems;

    // Then
    Assert.DoesNotContain(items, item => item.Header == MapText.OpenInEditor);
  }

  // The Orders component's level with its Orders API build unit selected, whose code box Core
  // gives this spot (null for a build unit whose code path is a folder).
  private static ComponentLevelViewModel LevelWithApiBox(CodeSpotDto? spot)
  {
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    CodeBoxRef apiRef = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, apiId));
    CodeBoxDto apiBox = new CodeBoxDto(apiRef, "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false, Spot: spot);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { apiBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes.Single(box => box.Id == apiId));
    return level;
  }

  [Fact]
  public void Reload_UnderAPlan_CarriesDiffMarks()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    ItemId webId = ItemId.Parse("web");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    openSystem.AddBuildUnit(OrdersId, webId, "Orders Web", null, null, null);
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, apiId));
    CodeBoxRef web = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, webId));
    CodeBoxDto apiBox = new CodeBoxDto(api, "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto webBox = new CodeBoxDto(web, "Orders Web", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { apiBox, webBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    openSystem.OutsideDiffs.Add(web);
    openSystem.OutsidePrimaryDiffsLessRemoved.Add(web);

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    DiffMarksDto expected = new DiffMarksDto(true, false, false, true);
    Assert.Equal(expected, level.Boxes.Single(box => box.Id == webId).DiffMarks);
    Assert.Equal(default, level.Boxes.Single(box => box.Id == apiId).DiffMarks);
  }

  [Fact]
  public async Task MoveToComponent_OwnAndVisitingBuildUnitsSelected_OpensTheDialogWithBoth()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    List<object> shown = new List<object>();
    dialogs.AnswerDialog(dialog =>
    {
      shown.Add(dialog);
      return false;
    });
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);
    level.Selection.Toggle(level.Boxes[1].Key);

    // When
    bool canMove = level.MoveToComponentCommand.CanExecute(null);
    await level.MoveToComponentCommand.ExecuteAsync(null);

    // Then
    Assert.True(canMove);
    MoveToComponentDialogViewModel dialog = Assert.IsType<MoveToComponentDialogViewModel>(Assert.Single(shown));
    Assert.Equal(new[] { new BuildUnitRef(OrdersId, ItemId.Parse("api")), SharedRef }, dialog.BuildUnits);
  }

  [Fact]
  public void MoveToComponent_SelectionWithAPackage_IsOff()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    CodeOwnerRef json = CodeOwnerRef.ForPackage("newtonsoft.json@13.0.3");
    CodeBoxDto jsonBox = new CodeBoxDto(CodeBoxRef.ForOwner(json), "Newtonsoft.Json", "«package»", null, CodeOwnership.External, true, false, true, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { jsonBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    ComponentLevelViewModel level = NewLevel(openSystem);
    level.Selection.Replace(level.Boxes[0]);
    level.Selection.Toggle(level.Boxes[1].Key);

    // When
    bool canMove = level.MoveToComponentCommand.CanExecute(null);

    // Then
    Assert.False(canMove);
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.MoveToComponent);
  }

  [Fact]
  public void MoveToComponent_SelectedLinesAreIgnored()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    ComponentLevelViewModel level = NewLevel(openSystem);
    level.Selection.Replace(level.Boxes[0]);
    level.Selection.Toggle(level.Boxes[1].Key);
    level.Selection.Toggle(level.Lines[0]);

    // When
    bool canMove = level.MoveToComponentCommand.CanExecute(null);

    // Then
    Assert.True(canMove);
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.MoveToComponent);
  }

  [Fact]
  public void MoveToComponent_ReadOnly_IsOff()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    ComponentLevelViewModel level = NewLevel(openSystem);
    openSystem.LockBy(EditLockHolder.CliSession, new DateTimeOffset(2026, 11, 30, 10, 42, 0, TimeSpan.Zero));

    // When
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.False(level.MoveToComponentCommand.CanExecute(null));
  }

  [Fact]
  public void BoxMenu_VisitingBuildUnit_HasMoveToComponentWithItsShortcut()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    ComponentLevelViewModel level = NewLevel(openSystem);

    // When
    level.Selection.Replace(level.Boxes[1]);

    // Then
    MapMenuItemViewModel item = level.BoxMenuItems.Single(candidate => candidate.Header == MapText.MoveToComponent);
    Assert.Equal(MapText.MoveToComponentShortcutKey, item.ShortcutKey);
    Assert.True(item.Command.CanExecute(null));
  }

  [Fact]
  public async Task StartBuildUnitDrag_ReadsTargets_MoveVerdictForGivesRefusedOrAllowed()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    openSystem.AddComponent(ItemId.Parse("payments"), "Payments", null);
    openSystem.MoveRefusedReasons = new Dictionary<ItemId, string?> { [ItemId.Parse("payments")] = "Name taken." };
    ComponentLevelViewModel level = NewLevel(openSystem);
    string sharedKey = level.Boxes[1].Key;

    // When
    await level.StartBuildUnitDrag(new[] { sharedKey });

    // Then
    Assert.Equal(new[] { SharedRef }, Assert.Single(openSystem.MoveTargetRequests));
    Assert.Equal(BuildUnitMoveVerdict.Allowed, level.MoveVerdictFor(OrdersId));
    Assert.Equal(BuildUnitMoveVerdict.Refused, level.MoveVerdictFor(ItemId.Parse("payments")));
  }

  [Fact]
  public void MoveVerdictFor_BeforeTargetsArrive_IsUnknown()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    ComponentLevelViewModel level = NewLevel(openSystem);

    // When
    BuildUnitMoveVerdict verdict = level.MoveVerdictFor(OrdersId);

    // Then
    Assert.Equal(BuildUnitMoveVerdict.Unknown, verdict);
  }

  [Fact]
  public async Task DropBuildUnits_MovesThemToTheComponent()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    ComponentLevelViewModel level = NewLevel(openSystem);
    string sharedKey = level.Boxes[1].Key;

    // When
    await level.DropBuildUnits(new[] { sharedKey }, OrdersId);

    // Then
    BuildUnitMove move = Assert.Single(openSystem.BuildUnitMoves);
    Assert.Equal(new[] { SharedRef }, move.BuildUnits);
    Assert.Equal(OrdersId, move.ToComponentId);
  }

  [Fact]
  public async Task DropBuildUnits_Refused_ShowsTheError()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    string sharedKey = level.Boxes[1].Key;
    openSystem.FailNextWith("Another build unit in \"Orders\" is already named \"Shared\".");

    // When
    await level.DropBuildUnits(new[] { sharedKey }, OrdersId);

    // Then
    Assert.Equal("Another build unit in \"Orders\" is already named \"Shared\".", Assert.Single(dialogs.ErrorsShown));
  }

  [Fact]
  public async Task DropBuildUnits_ThatWouldTakeOneOutOfItsRegion_AsksFirstAndCancelMovesNothing()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    CodeBoxRef shared = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(SharedRef.ComponentId, SharedRef.Id));
    openSystem.PlacementsDropped = new[] { new PlacementDto(shared, "Shared", "", ItemId.Parse("domain"), "Domain", true) };
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    await level.DropBuildUnits(new[] { level.Boxes[1].Key }, OrdersId);

    // Then
    Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(openSystem.BuildUnitMoves);
  }

  [Fact]
  public async Task DropBuildUnits_ReadOnly_DoesNothing()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    ComponentLevelViewModel level = NewLevel(openSystem);
    string sharedKey = level.Boxes[1].Key;
    openSystem.LockBy(EditLockHolder.CliSession, new DateTimeOffset(2026, 11, 30, 10, 42, 0, TimeSpan.Zero));

    // When
    await level.DropBuildUnits(new[] { sharedKey }, OrdersId);

    // Then
    Assert.Empty(openSystem.BuildUnitMoves);
  }

  [Fact]
  public async Task RemoveBuildUnit_VisitingBuildUnit_RemovesItFromItsOwnComponent()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs, NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[1]);

    // When
    bool canRemove = level.RemoveBuildUnitCommand.CanExecute(null);
    await level.RemoveBuildUnitCommand.ExecuteAsync(null);

    // Then
    Assert.True(canRemove);
    Assert.Contains("Shared", Assert.Single(dialogs.ConfirmQuestionsAsked));
    Assert.Empty(openSystem.Current.Components.Single(component => component.Id == SharedRef.ComponentId).BuildUnits);
  }

  [Fact]
  public async Task RemoveSelected_SeveralWithAVisitingBuildUnit_RemovesThemAll()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    ComponentLevelViewModel level = NewLevel(openSystem);
    level.Selection.Replace(level.Boxes[0]);
    level.Selection.Toggle(level.Boxes[1].Key);

    // When
    bool canRemove = level.RemoveSelectedCommand.CanExecute(null);
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.True(canRemove);
    Assert.All(openSystem.Current.Components, component => Assert.Empty(component.BuildUnits));
  }

  [Fact]
  public void EditBuildUnit_VisitingBuildUnit_StaysOff()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAndVisitingShared();
    ComponentLevelViewModel level = NewLevel(openSystem);

    // When
    level.Selection.Replace(level.Boxes[1]);

    // Then
    Assert.False(level.EditBuildUnitCommand.CanExecute(null));
    Assert.False(level.RenameBuildUnitCommand.CanExecute(null));
    Assert.False(level.EditCodeCommand.CanExecute(null));
    Assert.False(level.GenerateCodeCommand.CanExecute(null));
  }

  private static readonly BuildUnitRef SharedRef = new BuildUnitRef(ItemId.Parse("billing"), ItemId.Parse("shared"));

  // Orders holds the Orders API; Billing's Shared build unit is shown on Orders' level, with a
  // line from the Orders API to it.
  private static FakeOpenSystem OrdersWithApiAndVisitingShared()
  {
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId billingId = ItemId.Parse("billing");
    openSystem.AddComponent(billingId, "Billing", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.AddBuildUnit(billingId, SharedRef.Id, "Shared", null, null, null);
    CodeOwnerRef shared = CodeOwnerRef.ForBuildUnit(billingId, SharedRef.Id);
    CodeBoxDto sharedBox = new CodeBoxDto(CodeBoxRef.ForOwner(shared), "Shared", "«build unit»", null, CodeOwnership.OtherOwned, true, false, true, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxRef apiBox = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api")));
    CodeLineDto line = new CodeLineDto(apiBox, CodeBoxRef.ForOwner(shared), "package reference", 1, null);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { sharedBox }, new[] { line }, Array.Empty<CodeCrumbDto>()));
    return openSystem;
  }

  private static FakeOpenSystem NewOpenSystemWithOrders()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddComponent(OrdersId, "Orders", null);
    return openSystem;
  }

  [Fact]
  public void BoxMenu_NeverGenerated_HasGenerateCode()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.GenerateCode);
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.RefreshCode);
  }

  [Fact]
  public async Task BoxMenu_Generated_HasRefreshCode()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    await openSystem.GenerateCode(new[] { new BuildUnitRef(OrdersId, apiId) }, new RecordingProgress<GenerationProgressDto>());
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.RefreshCode);
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.GenerateCode);
  }

  [Fact]
  public async Task GenerateCodeCommand_GeneratesTheSelectedBuildUnit()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    List<IReadOnlyList<BuildUnitRef>> requests = new List<IReadOnlyList<BuildUnitRef>>();
    ComponentLevelViewModel level = new ComponentLevelViewModel(
      openSystem,
      OrdersId,
      new ScriptedDialogService(),
      refs =>
      {
        requests.Add(refs);
        return Task.CompletedTask;
      },
      NoCode,
      () => CodeShowOptions.Default,
      NoCodeEditor.Open,
      new MapActivity(new InlineBackgroundRunner()));

    level.Selection.Replace(level.Boxes[0]);

    // When
    await level.GenerateCodeCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { new BuildUnitRef(OrdersId, apiId) }, Assert.Single(requests));
  }

  [Fact]
  public void OpenBox_BuildUnit_OpensItsCode()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    List<CodeScopeRef> opened = new List<CodeScopeRef>();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, opened.Add, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    bool canOpen = level.OpenBoxCommand.CanExecute(new BoxOpenRequest(level.Boxes[0], OpenWay.InPlace));
    level.OpenBoxCommand.Execute(new BoxOpenRequest(level.Boxes[0], OpenWay.InPlace));

    // Then
    Assert.True(canOpen);
    CodeScopeRef expected = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, apiId)));
    Assert.Equal(expected, Assert.Single(opened));
  }

  [Fact]
  public void OpenBox_BuildUnitOfAnotherComponent_OpensItsCode()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId billingId = ItemId.Parse("billing");
    CodeOwnerRef shared = CodeOwnerRef.ForBuildUnit(billingId, ItemId.Parse("shared"));
    CodeBoxDto sharedBox = new CodeBoxDto(CodeBoxRef.ForOwner(shared), "Shared", "«build unit»", null, CodeOwnership.OtherOwned, true, false, true, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { sharedBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    List<CodeScopeRef> opened = new List<CodeScopeRef>();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, opened.Add, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    MapBoxViewModel box = Assert.Single(level.Boxes);

    // When
    bool canOpen = level.OpenBoxCommand.CanExecute(new BoxOpenRequest(box, OpenWay.InPlace));
    level.OpenBoxCommand.Execute(new BoxOpenRequest(box, OpenWay.InPlace));

    // Then
    Assert.True(canOpen);
    Assert.Equal(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(shared)), Assert.Single(opened));
  }

  [Fact]
  public void OpenBox_NewTabInFront_AsksNavigatorWithPlace()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    List<CodeScopeRef> openedInPlace = new List<CodeScopeRef>();
    List<(MapPlace Place, OpenWay Way)> openedElsewhere = new List<(MapPlace Place, OpenWay Way)>();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, openedInPlace.Add, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.OpenElsewhere = (place, way) => openedElsewhere.Add((place, way));

    // When
    level.OpenBoxCommand.Execute(new BoxOpenRequest(level.Boxes[0], OpenWay.NewTabBehind));

    // Then
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(OrdersId, apiId);
    CodeBoxRef apiBox = CodeBoxRef.ForOwner(api);
    CodeScopeRef apiScope = CodeScopeRef.ForBox(apiBox);
    MapPlace expected = MapPlace.ForCode(apiScope);
    (MapPlace Place, OpenWay Way) opened = Assert.Single(openedElsewhere);
    Assert.Equal((expected, OpenWay.NewTabBehind), opened);
    Assert.Empty(openedInPlace);
  }

  [Fact]
  public void BoxMenu_OnABuildUnitOfAnotherComponent_CanOpenExpandMoveAndRemoveButNotEdit()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    openSystem.AddBuildUnit(ItemId.Parse("billing"), ItemId.Parse("shared"), "Shared", null, null, null);
    CodeOwnerRef shared = CodeOwnerRef.ForBuildUnit(ItemId.Parse("billing"), ItemId.Parse("shared"));
    CodeBoxDto sharedBox = new CodeBoxDto(CodeBoxRef.ForOwner(shared), "Shared", "«build unit»", null, CodeOwnership.OtherOwned, true, false, true, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { sharedBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(Assert.Single(level.Boxes));

    // Then
    IEnumerable<string> enabled = level.BoxMenuItems.Where(item => item.Command.CanExecute(null)).Select(item => item.Header);
    Assert.Equal(new[] { MapText.Open, MapText.OpenInNewTab, MapText.SplitToNewWindow, MapText.Expand, MapText.Hide, MapText.HideEverythingElse, MapText.MoveToComponent, MapText.RemoveBuildUnit, MapText.MoveToRegion }, enabled);
  }

  [Fact]
  public void IsConnectedToSelection_LinesToFromAndInsideTheSelectedBox()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    ItemId coreId = ItemId.Parse("core");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    openSystem.AddBuildUnit(OrdersId, coreId, "Orders Core", null, null, null);
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, apiId));
    CodeBoxRef shop = CodeBoxRef.ForNode(CodeOwnerRef.ForBuildUnit(OrdersId, apiId), CodeKey.Parse("N:Shop"));
    CodeBoxRef core = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, coreId));
    CodeBoxRef json = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("json@1.0.0"));
    CodeBoxDto shopBox = new CodeBoxDto(shop, "Shop", "«namespace»", CodeNodeKind.Namespace, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto[] boxes =
    {
      new CodeBoxDto(api, "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, true, false, new[] { shopBox }, null, null, false),
      new CodeBoxDto(core, "Orders Core", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
      new CodeBoxDto(json, "Json", "«external package»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
    };
    CodeLineDto[] lines =
    {
      new CodeLineDto(shop, json, "calls", 1, null),
      new CodeLineDto(core, api, "calls", 1, null),
      new CodeLineDto(core, json, "calls", 1, null),
    };
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(boxes, lines, Array.Empty<CodeCrumbDto>()));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "api"));

    // Then
    IEnumerable<bool> connected = level.Lines.Select(level.IsConnectedToSelection);
    Assert.Equal(new[] { true, true, false }, connected);
  }

  [Fact]
  public void IsConnectedToSelection_NothingSelected_IsFalse()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    ItemId coreId = ItemId.Parse("core");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    openSystem.AddBuildUnit(OrdersId, coreId, "Orders Core", null, null, null);
    openSystem.StartWithIntegrations(PackageLink(OrdersId, "api", "core"));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    bool isConnected = level.IsConnectedToSelection(Assert.Single(level.Lines));

    // Then
    Assert.False(isConnected);
  }

  [Fact]
  public void Reload_ShowsPackagesAndCodeLines()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    ItemId coreId = ItemId.Parse("core");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    openSystem.AddBuildUnit(OrdersId, coreId, "Orders Core", null, null, null);
    openSystem.StartWithIntegrations(PackageLink(OrdersId, "api", "core"));
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, apiId));
    CodeBoxRef core = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, coreId));
    CodeBoxRef json = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("json@1.0.0"));
    CodeBoxDto[] boxes =
    {
      new CodeBoxDto(api, "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
      new CodeBoxDto(core, "Orders Core", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
      new CodeBoxDto(json, "Json", "«external package»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
    };
    CodeLineDto[] lines = { new CodeLineDto(api, core, "calls", 2, null), new CodeLineDto(api, json, "calls", 1, null) };
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(boxes, lines, Array.Empty<CodeCrumbDto>()));

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.Equal(new[] { "api", "core", MapBoxViewModel.KeyOf(json) }, level.Boxes.Select(box => box.Key));
    Assert.Equal(BoxOwnership.External, level.Boxes[2].Ownership);
    Assert.Equal(2, level.Lines.Count);
    MapLineViewModel toCore = Assert.Single(level.Lines, line => line.TargetKey == "core");
    Assert.Equal("api", toCore.SourceKey);
    Assert.Equal(2, toCore.Count);
    Assert.Single(level.Lines, line => line.TargetKey == MapBoxViewModel.KeyOf(json));
  }

  [Fact]
  public void LineMenu_OnARolledUpCodeLine_IsShowBreakdown()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    ItemId coreId = ItemId.Parse("core");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    openSystem.AddBuildUnit(OrdersId, coreId, "Orders Core", null, null, null);
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, apiId));
    CodeBoxRef core = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, coreId));
    CodeBoxDto[] boxes =
    {
      new CodeBoxDto(api, "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
      new CodeBoxDto(core, "Orders Core", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
    };
    CodeLineDto[] lines = { new CodeLineDto(api, core, "package reference", 2, null, IsRollUp: true) };
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(boxes, lines, Array.Empty<CodeCrumbDto>()));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(Assert.Single(level.Lines));

    // Then
    MapMenuItemViewModel item = Assert.Single(level.LineMenuItems);
    Assert.Equal(MapText.ShowBreakdown, item.Header);
    Assert.True(item.Command.CanExecute(null));
  }

  [Fact]
  public void Expand_BuildUnit_ReloadsWithIt()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, apiId));
    CodeBoxRef shop = CodeBoxRef.ForNode(CodeOwnerRef.ForBuildUnit(OrdersId, apiId), CodeKey.Parse("N:Shop"));
    CodeBoxDto shopBox = new CodeBoxDto(shop, "Shop", "«namespace»", CodeNodeKind.Namespace, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto apiBox = new CodeBoxDto(api, "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, true, false, new[] { shopBox }, null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { apiBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[0]);

    // When
    level.ExpandCommand.Execute(null);

    // Then
    Assert.Equal(new[] { api }, openSystem.CodeMapRequests[^1].Expanded);
    MapBoxViewModel box = Assert.Single(level.Boxes);
    Assert.Equal("api", box.Key);
    Assert.True(box.IsExpanded);
    Assert.Equal(MapBoxViewModel.KeyOf(shop), Assert.Single(box.Children).Key);
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.Collapse);
  }

  [Fact]
  public void Box_NeverGenerated_SaysSo()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.Equal(MapText.NeverGenerated, level.Boxes[0].StatusText);
    Assert.False(level.Boxes[0].IsCodeNotFound);
    Assert.False(level.Boxes[0].IsMarkedNew);
  }

  [Fact]
  public async Task Box_Generated_ShowsLocalTime()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    await openSystem.GenerateCode(new[] { new BuildUnitRef(OrdersId, apiId) }, new RecordingProgress<GenerationProgressDto>());
    DateTimeOffset generatedAt = openSystem.Current.Components[0].BuildUnits[0].LastGeneratedAt!.Value;

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    string expected = string.Format(CultureInfo.CurrentCulture, MapText.GeneratedFormat, generatedAt.ToLocalTime());
    Assert.Equal(expected, level.Boxes[0].StatusText);
  }

  [Fact]
  public async Task Box_CodeProblem_IsCodeNotFound()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    BuildUnitRef apiRef = new BuildUnitRef(OrdersId, apiId);
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    openSystem.FailGenerateWith(apiRef, "Not restored.");
    await openSystem.GenerateCode(new[] { apiRef }, new RecordingProgress<GenerationProgressDto>());

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.True(level.Boxes[0].IsCodeNotFound);
    Assert.Equal("Not restored.", level.Boxes[0].CodeProblem);
  }

  [Fact]
  public void Box_MarkedNew_IsMarkedNew()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.MarkNew(new BuildUnitRef(OrdersId, ItemId.Parse("api")));

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // Then
    Assert.True(level.Boxes[0].IsMarkedNew);
  }

  [Fact]
  public async Task AddBuildUnit_WithAdapterAndPath_AsksThenGenerates()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.StartWithCodeLocations(Path.GetFullPath("/code/shop"), null, null);
    List<IReadOnlyList<BuildUnitRef>> generated = new List<IReadOnlyList<BuildUnitRef>>();
    ComponentLevelViewModel level = LevelRecording(openSystem, dialogs, generated);
    AnswerBuildUnitDialog(dialogs, "src/Api/Api.csproj");
    dialogs.AnswerConfirm(true);

    // When
    await level.AddBuildUnitCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { DialogText.GenerateNowQuestion }, dialogs.ConfirmQuestionsAsked);
    Assert.Equal(new[] { new BuildUnitRef(OrdersId, ItemId.Parse("api")) }, Assert.Single(generated));
  }

  [Fact]
  public async Task AddBuildUnit_Declined_DoesNotGenerate()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.StartWithCodeLocations(Path.GetFullPath("/code/shop"), null, null);
    List<IReadOnlyList<BuildUnitRef>> generated = new List<IReadOnlyList<BuildUnitRef>>();
    ComponentLevelViewModel level = LevelRecording(openSystem, dialogs, generated);
    AnswerBuildUnitDialog(dialogs, "src/Api/Api.csproj");
    dialogs.AnswerConfirm(false);

    // When
    await level.AddBuildUnitCommand.ExecuteAsync(null);

    // Then
    Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(generated);
  }

  [Fact]
  public async Task AddBuildUnit_NoCodePath_DoesNotAsk()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    List<IReadOnlyList<BuildUnitRef>> generated = new List<IReadOnlyList<BuildUnitRef>>();
    ComponentLevelViewModel level = LevelRecording(openSystem, dialogs, generated);
    AnswerBuildUnitDialog(dialogs, "");

    // When
    await level.AddBuildUnitCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(generated);
  }

  [Fact]
  public async Task EditCode_PathChanged_Asks()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.StartWithCodeLocations(Path.GetFullPath("/code/shop"), null, null);
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, CodePath.Parse("src/Old/Old.csproj"), ItemId.Parse("csharp"));
    List<IReadOnlyList<BuildUnitRef>> generated = new List<IReadOnlyList<BuildUnitRef>>();
    ComponentLevelViewModel level = LevelRecording(openSystem, dialogs, generated);
    level.Selection.Replace(level.Boxes[0]);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodePathDialogViewModel dialog = (CodePathDialogViewModel)dialogViewModel;
      dialog.CodePath.Text = "src/New/New.csproj";
      return dialog.Confirm();
    });
    dialogs.AnswerConfirm(true);

    // When
    await level.EditCodeCommand.ExecuteAsync(null);

    // Then
    Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Single(generated);
  }

  [Fact]
  public async Task EditCode_PathUnchanged_DoesNotAsk()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.StartWithCodeLocations(Path.GetFullPath("/code/shop"), null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, CodePath.Parse("src/Api/Api.csproj"), ItemId.Parse("csharp"));
    List<IReadOnlyList<BuildUnitRef>> generated = new List<IReadOnlyList<BuildUnitRef>>();
    ComponentLevelViewModel level = LevelRecording(openSystem, dialogs, generated);
    level.Selection.Replace(level.Boxes[0]);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodePathDialogViewModel dialog = (CodePathDialogViewModel)dialogViewModel;
      dialog.CodePath.Text = "src/Api/Api.csproj";
      return dialog.Confirm();
    });

    // When
    await level.EditCodeCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(generated);
  }

  private static ComponentLevelViewModel LevelRecording(
    FakeOpenSystem openSystem,
    ScriptedDialogService dialogs,
    List<IReadOnlyList<BuildUnitRef>> generated)
  {
    return new ComponentLevelViewModel(
      openSystem,
      OrdersId,
      dialogs,
      refs =>
      {
        generated.Add(refs);
        return Task.CompletedTask;
      },
      NoCode,
      () => CodeShowOptions.Default,
      NoCodeEditor.Open,
      new MapActivity(new InlineBackgroundRunner()));
  }

  private static void AnswerBuildUnitDialog(ScriptedDialogService dialogs, string codePath)
  {
    dialogs.AnswerDialog(dialogViewModel =>
    {
      BuildUnitDialogViewModel dialog = (BuildUnitDialogViewModel)dialogViewModel;
      dialog.IdText = "api";
      dialog.Name = "Orders API";
      dialog.CodePath.Text = codePath;
      return dialog.Confirm();
    });
  }

  [Fact]
  public void SelectionMenuItems_EveryItemRemovable_OffersRemove()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("data"), "Orders Data", null, null, null);
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.Selection.Replace(level.Boxes.Select(box => box.Key).ToList(), Array.Empty<MapLineViewModel>());

    // Then
    MapMenuItemViewModel remove = Assert.Single(level.SelectionMenuItems, item => item.Header == MapText.RemoveSelected);
    remove.Command.Execute(null);
    IReadOnlyList<PlanItemRef> removed = Assert.Single(openSystem.RemovedItemLists);
    Assert.Equal(2, removed.Count);
    Assert.All(removed, item => Assert.Equal(ItemKind.BuildUnit, item.Kind));
  }

  [Fact]
  public void SelectionMenuItems_PackagesAndABuildUnit_OffersNoGroupPackages()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId apiId = ItemId.Parse("api");
    openSystem.AddBuildUnit(OrdersId, apiId, "Orders API", null, null, null);
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, apiId));
    CodeBoxRef serilog = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("serilog@3.1.0"));
    CodeBoxRef nlog = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("nlog@5.2.0"));
    CodeBoxDto[] boxes =
    {
      new CodeBoxDto(api, "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
      new CodeBoxDto(serilog, "Serilog", "«external package»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
      new CodeBoxDto(nlog, "NLog", "«external package»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false),
    };
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(boxes, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    List<string> packageKeys = level.Boxes.Where(box => box.Name != "Orders API").Select(box => box.Key).ToList();

    // When
    level.Selection.Replace(level.Boxes.Select(box => box.Key).ToList(), Array.Empty<MapLineViewModel>());
    bool offeredWithBuildUnit = level.SelectionMenuItems.Any(item => item.Header == MapText.GroupPackages);
    level.Selection.Replace(packageKeys, Array.Empty<MapLineViewModel>());
    bool offeredForPackages = level.SelectionMenuItems.Any(item => item.Header == MapText.GroupPackages);

    // Then
    Assert.False(offeredWithBuildUnit);
    Assert.True(offeredForPackages);
  }

  [Fact]
  public void ExpandDiffs_OnAComponentLevel_OpensTheBuildUnitsDiffs()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithApiAnsweringItsDiffsOpened();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));

    // When
    level.ExpandDiffsCommand.Execute(null);
    level.Refresh();

    // Then
    Assert.Contains(ApiRef, openSystem.CodeMapRequests[^1].Expanded);
  }

  [Fact]
  public void ExpandDiffsFromHere_OnABuildUnitWithNoCodeYet_StartsFromTheBuildUnit()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithTwoBuildUnitsUnderAPlan();
    ComponentLevelViewModel level = NewLevel(openSystem);
    level.Selection.Replace(level.Boxes.Single(box => box.Id == ItemId.Parse("api")));

    // When
    level.ExpandDiffsFromHereCommand.Execute(null);

    // Then
    DiffOpeningRequest openDiffs = openSystem.CodeMapRequests.Select(request => request.OpenDiffs).OfType<DiffOpeningRequest>().Single();
    Assert.Equal(new[] { ApiRef }, openDiffs.StartingBoxes);
  }

  [Fact]
  public void ExpandDiffsFromHere_BringsBackAHiddenBuildUnitOnTheCallStack()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithTwoBuildUnitsUnderAPlan();
    CodeBoxRef[] callStack = { ApiRef, WebRef };
    openSystem.AnswerCodeMap(request =>
    {
      CodeBoxRef[]? onCallStack = request.OpenDiffs is null ? null : callStack;
      return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>(), null, onCallStack);
    });
    ComponentLevelViewModel level = NewLevel(openSystem);
    level.Selection.Replace(level.Boxes.Single(box => box.Id == ItemId.Parse("api")));
    level.HideCommand.Execute(null);
    level.Selection.Replace(level.Boxes.Single(box => box.Id == ItemId.Parse("web")));

    // When
    level.ExpandDiffsFromHereCommand.Execute(null);

    // Then
    Assert.Empty(level.HiddenBoxes);
    Assert.Contains(level.Boxes, box => box.Id == ItemId.Parse("api"));
  }

  [Fact]
  public void BoxMenu_OnABuildUnitUnderAPlan_HasExpandDiffsFromHere()
  {
    // Given
    ComponentLevelViewModel level = NewLevel(OrdersWithTwoBuildUnitsUnderAPlan());

    // When
    level.Selection.Replace(level.Boxes.Single(box => box.Id == ItemId.Parse("api")));

    // Then
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.ExpandDiffsFromHere);
  }

  [Fact]
  public void SelectionMenu_WithTwoBuildUnits_HasExpandDiffsFromHere()
  {
    // Given
    ComponentLevelViewModel level = NewLevel(OrdersWithTwoBuildUnitsUnderAPlan());

    // When
    level.Selection.Replace(new[] { "api", "web" }, Array.Empty<MapLineViewModel>());

    // Then
    Assert.Contains(level.BoxMenuItems, item => item.Header == MapText.ExpandDiffsFromHere);
  }

  [Fact]
  public void HideEverythingElse_OnABuildUnit_HidesTheOtherBuildUnitsAndPackages()
  {
    // Given
    FakeOpenSystem openSystem = OrdersWithTwoBuildUnitsUnderAPlan();
    CodeBoxRef json = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("json@1.0.0"));
    CodeBoxDto jsonBox = new CodeBoxDto(json, "Json", "«package»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { jsonBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    ComponentLevelViewModel level = NewLevel(openSystem);
    level.Selection.Replace(level.Boxes.Single(box => box.Id == ItemId.Parse("api")));

    // When
    level.HideEverythingElseCommand.Execute(null);

    // Then
    Assert.Equal(new[] { "Orders API" }, level.Boxes.Select(box => box.Name));
  }

  private static ComponentLevelViewModel NewLevel(FakeOpenSystem openSystem)
  {
    return new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), NoGeneration, NoCode, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
  }

  // Under a plan, the Orders component holds the Orders API and Orders Web build units, with no
  // code generated yet.
  private static FakeOpenSystem OrdersWithTwoBuildUnitsUnderAPlan()
  {
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Orders Web", null, null, null);
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    return openSystem;
  }

  private static readonly CodeBoxRef ApiRef = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api")));
  private static readonly CodeBoxRef WebRef = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("web")));

  // Under a plan, the Orders component holds the Orders API build unit, closed unless it's
  // expanded. Asked to open diffs, Core opens it, showing its Shop namespace.
  private static FakeOpenSystem OrdersWithApiAnsweringItsDiffsOpened()
  {
    FakeOpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    CodeBoxRef shopRef = CodeBoxRef.ForNode(ApiRef.Owner, CodeKey.Parse("N:Shop"));
    CodeBoxDto shop = new CodeBoxDto(shopRef, "Shop", "«namespace»", CodeNodeKind.Namespace, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.AnswerCodeMap(request =>
    {
      bool isOpen = request.OpenDiffs is not null || request.Expanded.Contains(ApiRef);
      CodeBoxDto[] children = isOpen ? new[] { shop } : Array.Empty<CodeBoxDto>();
      CodeBoxDto api = new CodeBoxDto(ApiRef, "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, isOpen, false, children, null, null, false);
      CodeBoxRef[]? opened = request.OpenDiffs is null ? null : new[] { ApiRef };
      return new CodeMapDto(new[] { api }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>(), opened);
    });
    return openSystem;
  }
}
