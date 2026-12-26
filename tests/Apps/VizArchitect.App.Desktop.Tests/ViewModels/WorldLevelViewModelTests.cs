using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class WorldLevelViewModelTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId PaymentsId = ItemId.Parse("payments");
  private static readonly ItemId EmailId = ItemId.Parse("email");

  [Fact]
  public void Reload_ShowsTheOpenSystemAndEachExternalSystem_MarkingOnlyExternalBoxes()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();

    // When
    WorldLevelViewModel level = NewLevel(openSystem);

    // Then
    Assert.Equal(new[] { "Shop", "Payments", "Email" }, level.Boxes.Select(box => box.Name));
    Assert.Equal(new[] { BoxOwnership.Owned, BoxOwnership.External, BoxOwnership.External }, level.Boxes.Select(box => box.Ownership));
    Assert.Equal(0, level.Depth);
  }

  [Fact]
  public void OpenBox_OnTheOpenSystem_ShowsTheSystemLevel()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    int shownCount = 0;
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, new ScriptedDialogService(), () => shownCount++, new MapActivity(new InlineBackgroundRunner()));
    MapBoxViewModel systemBox = level.Boxes[0];

    // When
    level.OpenBoxCommand.Execute(new BoxOpenRequest(systemBox, OpenWay.InPlace));

    // Then
    Assert.Equal(1, shownCount);
  }

  [Fact]
  public void OpenBox_NewWindow_AsksNavigatorWithPlace()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    int shownCount = 0;
    List<(MapPlace Place, OpenWay Way)> openedElsewhere = new List<(MapPlace Place, OpenWay Way)>();
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, new ScriptedDialogService(), () => shownCount++, new MapActivity(new InlineBackgroundRunner()));
    level.OpenElsewhere = (place, way) => openedElsewhere.Add((place, way));

    // When
    level.OpenBoxCommand.Execute(new BoxOpenRequest(level.Boxes[0], OpenWay.NewWindow));

    // Then
    Assert.Equal((MapPlace.SystemLevel, OpenWay.NewWindow), Assert.Single(openedElsewhere));
    Assert.Equal(0, shownCount);
  }

  [Fact]
  public void OpenBox_OnAnExternalSystem_CannotExecute()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    WorldLevelViewModel level = NewLevel(openSystem);
    MapBoxViewModel paymentsBox = level.Boxes[1];

    // When
    bool canOpen = level.OpenBoxCommand.CanExecute(new BoxOpenRequest(paymentsBox, OpenWay.InPlace));

    // Then
    Assert.False(canOpen);
  }

  [Fact]
  public void BoxMenuItems_WithTheOpenSystemSelected_AreOpenHide()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    WorldLevelViewModel level = NewLevel(openSystem);

    // When
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.Equal(new[] { MapText.Open, MapText.OpenInNewTab, MapText.SplitToNewWindow, MapText.Hide, MapText.ShowConnectionsTo, MapText.ShowConnectionsFrom }, level.BoxMenuItems.Select(item => item.Header));
    Assert.True(level.BoxMenuItems[0].Command.CanExecute(null));
  }

  [Fact]
  public void Hide_TakesTheBoxAndItsLinesOff()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    IntegrationDto link = CallsOutToLink(LinkEndRef.ForSystem(ShopId), LinkEndRef.ForExternalSystem(PaymentsId));
    openSystem.StartWithIntegrations(link);
    WorldLevelViewModel level = NewLevel(openSystem);
    level.Selection.Replace(level.Boxes.Single(box => box.Id == PaymentsId));

    // When
    level.HideCommand.Execute(null);

    // Then
    Assert.DoesNotContain(level.Boxes, box => box.Id == PaymentsId);
    Assert.Empty(level.Lines);
    Assert.Null(level.Selection.SingleBox);
    HiddenBoxViewModel hidden = Assert.Single(level.HiddenBoxes);
    Assert.Equal("Payments", hidden.Name);
  }

  [Fact]
  public void Show_BringsTheBoxAndItsLinesBack()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    IntegrationDto link = CallsOutToLink(LinkEndRef.ForSystem(ShopId), LinkEndRef.ForExternalSystem(PaymentsId));
    openSystem.StartWithIntegrations(link);
    WorldLevelViewModel level = NewLevel(openSystem);
    level.Selection.Replace(level.Boxes.Single(box => box.Id == PaymentsId));
    level.HideCommand.Execute(null);

    // When
    level.Show(level.HiddenBoxes.ToList());

    // Then
    Assert.Contains(level.Boxes, box => box.Id == PaymentsId);
    Assert.Single(level.Lines);
    Assert.Empty(level.HiddenBoxes);
  }

  [Fact]
  public void RemoveSelected_WithTheOpenSystemSelected_CannotExecute()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    WorldLevelViewModel level = NewLevel(openSystem);

    // When
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.False(level.RemoveSelectedCommand.CanExecute(null));
  }

  [Fact]
  public void MapMenuItems_AreAddExternalSystemAndAddRegion()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();

    // When
    WorldLevelViewModel level = NewLevel(openSystem);

    // Then
    Assert.Equal(new[] { MapText.AddExternalSystem, MapText.AddRegion }, level.MapMenuItems.Select(item => item.Header));
  }

  [Fact]
  public async Task AddExternalSystem_OpensTheAddDialog()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, dialogs, ShowNothing, new MapActivity(new InlineBackgroundRunner()));
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ExternalSystemDialogViewModel dialog = (ExternalSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "payments";
      dialog.Name = "Payments";
      return dialog.Confirm();
    });

    // When
    await level.AddExternalSystemCommand.ExecuteAsync(null);

    // Then
    MapBoxViewModel added = level.Boxes[1];
    Assert.Equal("Payments", added.Name);
    Assert.Equal(BoxOwnership.External, added.Ownership);
  }

  [Fact]
  public void SourcePointsOf_TheOpenSystem_AsksForKindSystem()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    WorldLevelViewModel level = NewLevel(openSystem);

    // When
    IReadOnlyList<SourcePointDto> points = level.SourcePointsOf(level.Boxes[0]);

    // Then
    Assert.Equal(openSystem.SystemSourcePoints, points);
    Assert.Equal(new[] { ItemKind.System }, openSystem.SourcePointKindsAsked);
  }

  [Fact]
  public void SourcePointsOf_AnExternalSystem_AsksForKindExternalSystem()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    WorldLevelViewModel level = NewLevel(openSystem);

    // When
    IReadOnlyList<SourcePointDto> points = level.SourcePointsOf(level.Boxes[1]);

    // Then
    Assert.Equal(openSystem.SystemSourcePoints, points);
    Assert.Equal(new[] { ItemKind.ExternalSystem }, openSystem.SourcePointKindsAsked);
  }

  [Fact]
  public async Task FinishLinkingOn_AnotherSystem_AddsACallsOutToLink()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    WorldLevelViewModel level = NewLevel(openSystem);
    MapBoxViewModel shopBox = level.Boxes[0];
    level.StartLinking(shopBox, level.SourcePointsOf(shopBox)[0]);
    MapBoxViewModel paymentsBox = level.Boxes[1];

    // When
    await level.FinishLinkingOn(paymentsBox);

    // Then
    IntegrationDto integration = Assert.Single(openSystem.Current.Integrations);
    Assert.Equal(LinkEndRef.ForSystem(openSystem.Current.Id), integration.Link.Source);
    Assert.Equal(LinkEndRef.ForExternalSystem(PaymentsId), integration.Link.Target);
    Assert.Equal(ItemId.Parse("calls-out-to"), integration.Link.PatternId);
  }

  [Fact]
  public async Task FinishLinkingInEmptySpace_AddsAnExternalSystemThenLinksToIt()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, dialogs, ShowNothing, new MapActivity(new InlineBackgroundRunner()));
    MapBoxViewModel paymentsBox = level.Boxes[1];
    level.StartLinking(paymentsBox, level.SourcePointsOf(paymentsBox)[0]);
    ItemId bankId = ItemId.Parse("bank");
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ExternalSystemDialogViewModel dialog = (ExternalSystemDialogViewModel)dialogViewModel;
      dialog.IdText = bankId.Value;
      dialog.Name = "Bank";
      return dialog.Confirm();
    });

    // When
    await level.FinishLinkingInEmptySpace();

    // Then
    Assert.Equal(bankId, openSystem.Current.ExternalSystems[^1].Id);
    IntegrationDto integration = Assert.Single(openSystem.Current.Integrations);
    Assert.Equal(LinkEndRef.ForExternalSystem(PaymentsId), integration.Link.Source);
    Assert.Equal(LinkEndRef.ForExternalSystem(bankId), integration.Link.Target);
  }

  [Fact]
  public async Task FinishLinkingInEmptySpace_WhenTheDialogIsCancelled_AddsNoLink()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, dialogs, ShowNothing, new MapActivity(new InlineBackgroundRunner()));
    MapBoxViewModel shopBox = level.Boxes[0];
    level.StartLinking(shopBox, level.SourcePointsOf(shopBox)[0]);
    dialogs.AnswerDialog(dialogViewModel => false);

    // When
    await level.FinishLinkingInEmptySpace();

    // Then
    Assert.Empty(openSystem.Current.Integrations);
    Assert.Equal(2, openSystem.Current.ExternalSystems.Count);
    Assert.Null(level.Linking);
  }

  [Fact]
  public void Reload_DrawsALinePerLinkBetweenSystems_LabeledWithItsPattern()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    IntegrationDto link = CallsOutToLink(LinkEndRef.ForSystem(ShopId), LinkEndRef.ForExternalSystem(PaymentsId));
    openSystem.StartWithIntegrations(link);

    // When
    WorldLevelViewModel level = NewLevel(openSystem);

    // Then
    MapLineViewModel line = Assert.Single(level.Lines);
    Assert.Equal(link.Link, line.Link);
    Assert.Equal(ShopId.Value, line.SourceKey);
    Assert.Equal(PaymentsId.Value, line.TargetKey);
    Assert.Equal("calls out to", line.Label);
  }

  [Fact]
  public void Reload_LeavesOutBuildUnitLinks()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    ItemId ordersId = ItemId.Parse("orders");
    LinkEndRef web = LinkEndRef.ForBuildUnit(ordersId, ItemId.Parse("web"));
    LinkEndRef domain = LinkEndRef.ForBuildUnit(ordersId, ItemId.Parse("domain"));

    IntegrationRef buildUnitLink = new IntegrationRef(
      web,
      ItemId.Parse("package-manager"),
      domain,
      ItemId.Parse("package"),
      ItemId.Parse("package-reference"));

    openSystem.StartWithIntegrations(new IntegrationDto(buildUnitLink, "package reference", false));

    // When
    WorldLevelViewModel level = NewLevel(openSystem);

    // Then
    Assert.Empty(level.Lines);
  }

  [Fact]
  public async Task RemoveSelected_WithALineSelected_RemovesTheLinkWithoutAsking()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    openSystem.StartWithIntegrations(CallsOutToLink(LinkEndRef.ForSystem(ShopId), LinkEndRef.ForExternalSystem(PaymentsId)));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, dialogs, ShowNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Lines[0]);

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(openSystem.Current.Integrations);
    Assert.Empty(level.Lines);
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    MapMenuItemViewModel lineItem = Assert.Single(level.LineMenuItems);
    Assert.Equal(MapText.RemoveIntegration, lineItem.Header);
  }

  [Fact]
  public void BoxMenuItems_WithAnExternalSystemSelected_AreEditRenameRemove()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    WorldLevelViewModel level = NewLevel(openSystem);

    // When
    level.Selection.Replace(level.Boxes[1]);

    // Then
    string[] expected = { MapText.EditExternalSystem, MapText.RenameExternalSystem, MapText.Hide, MapText.ShowConnectionsTo, MapText.ShowConnectionsFrom, MapText.RemoveExternalSystem, MapText.MoveToRegion };
    Assert.Equal(expected, level.BoxMenuItems.Select(item => item.Header));
  }

  [Fact]
  public void Reload_AfterAnExternalSystemsIdChanges_SetsPreviousKey()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    WorldLevelViewModel level = NewLevel(openSystem);
    ItemId cardsId = ItemId.Parse("cards");

    // When
    openSystem.EditExternalSystem(PaymentsId, cardsId, "Cards", null);

    // Then
    MapBoxViewModel cards = level.Boxes.Single(box => box.Id == cardsId);
    Assert.Equal(PaymentsId.Value, cards.PreviousKey);
    Assert.Equal(BoxOwnership.External, cards.Ownership);
    Assert.Null(level.Boxes.Single(box => box.Id == EmailId).PreviousKey);
  }

  [Fact]
  public async Task EditExternalSystem_OpensTheEditDialogForTheSelectedOne()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, dialogs, ShowNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[1]);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ExternalSystemDialogViewModel dialog = (ExternalSystemDialogViewModel)dialogViewModel;
      dialog.Name = "Card payments";
      return dialog.Confirm();
    });

    // When
    await level.EditExternalSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("Card payments", level.Boxes[1].Name);
  }

  [Fact]
  public async Task RenameExternalSystem_OpensTheRenameDialogForTheSelectedOne()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, dialogs, ShowNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[2]);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RenameExternalSystemDialogViewModel dialog = (RenameExternalSystemDialogViewModel)dialogViewModel;
      dialog.Name = "Mail";
      return dialog.Confirm();
    });

    // When
    await level.RenameExternalSystemCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("Mail", level.Boxes[2].Name);
  }

  [Fact]
  public async Task RemoveSelected_OnAnExternalSystemWithLinks_AsksListingLinksByPattern()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    openSystem.StartWithIntegrations(
      CallsOutToLink(LinkEndRef.ForSystem(ShopId), LinkEndRef.ForExternalSystem(PaymentsId)),
      CallsOutToLink(LinkEndRef.ForExternalSystem(PaymentsId), LinkEndRef.ForExternalSystem(EmailId)));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, dialogs, ShowNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[1]);

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Contains("Remove \"Payments\"? Its integrations will be removed too.", question);
    Assert.Contains("calls out to: 2", question);
  }

  [Fact]
  public async Task RemoveSelected_WhenConfirmed_RemovesIt()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    openSystem.StartWithIntegrations(CallsOutToLink(LinkEndRef.ForSystem(ShopId), LinkEndRef.ForExternalSystem(PaymentsId)));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, dialogs, ShowNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[1]);

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { "Shop", "Email" }, level.Boxes.Select(box => box.Name));
    Assert.Empty(level.Lines);
    Assert.Equal(nameof(IOpenSystem.RemoveExternalSystem), openSystem.Calls[^1]);
  }

  [Fact]
  public async Task RemoveSelected_WhenCancelled_KeepsIt()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, dialogs, ShowNothing, new MapActivity(new InlineBackgroundRunner()));
    level.Selection.Replace(level.Boxes[2]);

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Equal("Remove \"Email\"?", question);
    Assert.Equal(3, level.Boxes.Count);
    Assert.Empty(openSystem.Calls);
  }

  [Fact]
  public void Reload_AfterTheOpenSystemsIdChanges_SetsPreviousKeyOnItsBox()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    WorldLevelViewModel level = NewLevel(openSystem);
    ItemId webShopId = ItemId.Parse("web-shop");

    // When
    openSystem.EditSystemDetails(webShopId, "Shop", null);

    // Then
    MapBoxViewModel systemBox = level.Boxes[0];
    Assert.Equal(webShopId, systemBox.Id);
    Assert.Equal(ShopId.Value, systemBox.PreviousKey);
    Assert.Null(level.Boxes[1].PreviousKey);
  }

  [Fact]
  public void WhileReadOnly_AddEditRemoveAndLinkingAreOff_OpenAndHideStayOn()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    WorldLevelViewModel level = NewLevel(openSystem);

    // When
    openSystem.LockBy(EditLockHolder.Desktop, new DateTimeOffset(2026, 11, 30, 10, 42, 0, TimeSpan.Zero));
    MapBoxViewModel payments = level.Boxes.Single(box => box.Key == "payments");
    MapBoxViewModel shop = level.Boxes.Single(box => box.Key == "shop");
    level.Selection.Replace(payments);

    // Then
    Assert.True(level.IsReadOnly);
    Assert.False(level.AddExternalSystemCommand.CanExecute(null));
    Assert.False(level.EditExternalSystemCommand.CanExecute(null));
    Assert.False(level.RenameExternalSystemCommand.CanExecute(null));
    Assert.False(level.RemoveSelectedCommand.CanExecute(null));
    Assert.Empty(level.SourcePointsOf(shop));
    Assert.True(level.OpenBoxCommand.CanExecute(new BoxOpenRequest(shop, OpenWay.InPlace)));
    Assert.True(level.HideCommand.CanExecute(null));
  }

  [Fact]
  public void Reload_WhileShowRemovedOff_HidesARemovedExternalSystemAndARemovedLink()
  {
    // Given
    PlanStatusDto removed = new PlanStatusDto(new[] { PlanStatus.Removed }, null);
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.StartWithExternalSystems(
      new ExternalSystemDto(PaymentsId, "Payments", null),
      new ExternalSystemDto(EmailId, "Email", null, removed));
    IntegrationDto link = CallsOutToLink(LinkEndRef.ForSystem(ShopId), LinkEndRef.ForExternalSystem(PaymentsId)) with { PlanStatus = removed };
    openSystem.StartWithIntegrations(link);
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    WorldLevelViewModel level = NewLevel(openSystem);
    int linesBefore = level.Lines.Count;

    // When
    level.IsShowingRemoved = false;

    // Then
    Assert.Equal(1, linesBefore);
    Assert.Empty(level.Lines);
    Assert.DoesNotContain(level.Boxes, box => box.Id == EmailId);
    Assert.Contains(level.Boxes, box => box.Id == PaymentsId);
  }

  [Fact]
  public void Reload_UnderAPlan_CarriesDiffMarks()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    openSystem.OutsidePrimaryDiffsSystems.Add(EmailId);
    openSystem.OutsideDiffsLessRemovedSystems.Add(EmailId);
    openSystem.OutsidePrimaryDiffsLessRemovedSystems.Add(openSystem.Current.Id);

    // When
    WorldLevelViewModel level = NewLevel(openSystem);

    // Then
    DiffMarksDto emailMarks = new DiffMarksDto(false, true, true, false);
    DiffMarksDto systemMarks = new DiffMarksDto(false, false, false, true);
    Assert.Equal(emailMarks, level.Boxes.Single(box => box.Id == EmailId).DiffMarks);
    Assert.Equal(default, level.Boxes.Single(box => box.Id == PaymentsId).DiffMarks);
    Assert.Equal(systemMarks, level.Boxes.Single(box => box.Id == openSystem.Current.Id).DiffMarks);
  }

  [Fact]
  public async Task CommentOnEmptySpace_StartsAThreadInsideTheWorld()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerComment("About everything");
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, dialogs, ShowNothing, new MapActivity(new InlineBackgroundRunner()));

    // When
    await ((IAsyncRelayCommand)CommentMenuTests.CommentItem(level.MapMenuItems).Command).ExecuteAsync(null);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(ThreadPlaceDto.InsideWorld(), write.Arguments[0]);
  }

  internal static WorldLevelViewModel NewLevel(FakeOpenSystem openSystem)
  {
    return new WorldLevelViewModel(openSystem, new ScriptedDialogService(), ShowNothing, new MapActivity(new InlineBackgroundRunner()));
  }

  private static FakeOpenSystem NewOpenSystemWithExternalSystems()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.StartWithExternalSystems(
      new ExternalSystemDto(PaymentsId, "Payments", null),
      new ExternalSystemDto(EmailId, "Email", null));
    return openSystem;
  }

  private static void ShowNothing()
  {
  }

  private static IntegrationDto CallsOutToLink(LinkEndRef source, LinkEndRef target)
  {
    IntegrationRef link = new IntegrationRef(
      source,
      ItemId.Parse("system-dependency"),
      target,
      ItemId.Parse("system-dependency-target"),
      ItemId.Parse("calls-out-to"));

    return new IntegrationDto(link, "calls out to", false);
  }

  [Fact]
  public void ExternalSystemBox_OwnershipIsExternal()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();

    // When
    WorldLevelViewModel level = NewLevel(openSystem);

    // Then
    Assert.Equal(BoxOwnership.Owned, level.Boxes.Single(box => box.Name == "Shop").Ownership);
    Assert.Equal(BoxOwnership.External, level.Boxes.Single(box => box.Name == "Payments").Ownership);
  }

  [Fact]
  public void ExpandDiffs_OnTheWorldView_CannotRun()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    ItemId planId = ItemId.Parse("tidy");
    openSystem.StartWithPlans(new PlanDto(planId, "Tidy", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));

    // When
    WorldLevelViewModel level = NewLevel(openSystem);

    // Then
    Assert.False(level.ExpandDiffsCommand.CanExecute(null));
  }

  [Fact]
  public void Boxes_WithRegions_ComeFromTheCodeMap()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    CodeBoxDto shop = RegionBoxes.Box(CodeOwnerRef.ForSystem(ShopId), "Shop");
    CodeBoxDto payments = RegionBoxes.Box(CodeOwnerRef.ForExternalSystem(PaymentsId), "Payments");
    CodeBoxDto email = RegionBoxes.Box(CodeOwnerRef.ForExternalSystem(EmailId), "Email");
    openSystem.ScriptCodeMap(CodeScopeRef.ForWorld(), RegionBoxes.Map(RegionBoxes.Circle("partners", payments), shop, email));

    // When
    WorldLevelViewModel level = NewLevel(openSystem);

    // Then
    Assert.Equal(new[] { RegionBoxes.KeyOf("partners"), "shop", "email" }, level.Boxes.Select(box => box.Key));
    MapBoxViewModel inside = Assert.Single(level.Boxes[0].Children);
    Assert.Equal(PaymentsId, inside.Id);
    Assert.Equal(BoxOwnership.External, inside.Ownership);
  }

  [Fact]
  public void SelectingARegion_TurnsOffTheSystemCommands()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithExternalSystems();
    openSystem.ScriptCodeMap(CodeScopeRef.ForWorld(), RegionBoxes.Map(RegionBoxes.Circle("partners")));
    WorldLevelViewModel level = NewLevel(openSystem);

    // When
    level.Selection.Replace(level.Boxes[0]);

    // Then
    Assert.False(level.OpenSelectedSystemCommand.CanExecute(null));
    Assert.False(level.EditExternalSystemCommand.CanExecute(null));
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Command == level.OpenSelectedSystemCommand);
  }

  [Fact]
  public void Lines_WithConnectedRegions_JoinTheirBoxes()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    IntegrationRef connection = new IntegrationRef(
      LinkEndRef.ForRegion(ItemId.Parse("partners")),
      ItemId.Parse("calling-region"),
      LinkEndRef.ForRegion(ItemId.Parse("banks")),
      ItemId.Parse("called-region"),
      ItemId.Parse("results-in-calls-to"));
    openSystem.StartWithIntegrations(new IntegrationDto(connection, "results in calls to", false));
    openSystem.AnswerCodeMap(request => RegionBoxes.ConnectedMap(openSystem, RegionBoxes.Circle("partners"), RegionBoxes.Circle("banks")));

    // When
    WorldLevelViewModel level = new WorldLevelViewModel(openSystem, new ScriptedDialogService(), () => { }, new MapActivity(new InlineBackgroundRunner()));

    // Then
    MapLineViewModel line = Assert.Single(level.Lines);
    Assert.Equal((RegionBoxes.KeyOf("partners"), RegionBoxes.KeyOf("banks")), (line.SourceKey, line.TargetKey));
    Assert.Equal(connection, line.Link);
  }
}
