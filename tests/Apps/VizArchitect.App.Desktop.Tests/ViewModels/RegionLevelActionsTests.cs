using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RegionLevelActionsTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId DomainId = ItemId.Parse("domain");
  private static readonly string DomainKey = RegionBoxes.KeyOf("domain");

  [Fact]
  public async Task DropInRegion_WhenRefused_ShowsTheReason()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemLevelViewModel level = LevelWithRegion(dialogs, out FakeOpenSystem openSystem);
    openSystem.MoveToRegionCheck = openSystem.MoveToRegionCheck with { RefusedReason = "Take it out first." };

    // When
    bool isMoved = await level.DropInRegion(new[] { OrdersId.Value }, DomainKey);

    // Then
    Assert.False(isMoved);
    Assert.Equal(new[] { "Take it out first." }, dialogs.ErrorsShown);
    Assert.Empty(openSystem.Current.Regions.Single().Placements);
  }

  [Fact]
  public async Task DropInRegion_PlacesTheComponent_AndWithNoRegionTakesItOut()
  {
    // Given
    SystemLevelViewModel level = LevelWithRegion(new ScriptedDialogService(), out FakeOpenSystem openSystem);

    // When
    bool isPlaced = await level.DropInRegion(new[] { OrdersId.Value }, DomainKey);
    IReadOnlyList<PlacementDto> placed = openSystem.Current.Regions.Single().Placements;
    await level.DropInRegion(new[] { OrdersId.Value }, null);

    // Then
    Assert.True(isPlaced);
    Assert.Equal(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId)), Assert.Single(placed).Node);
    Assert.Empty(openSystem.Current.Regions.Single().Placements);
  }

  [Fact]
  public async Task StartRegionDrag_LearnsWhichRegionsRefuseTheBoxes()
  {
    // Given
    SystemLevelViewModel level = LevelWithRegion(new ScriptedDialogService(), out FakeOpenSystem openSystem);
    openSystem.RefusedRegions[DomainId] = "Not there.";
    bool isRefusedBefore = level.IsRegionRefused(DomainKey);

    // When
    await level.StartRegionDrag(new[] { OrdersId.Value });
    bool isRefusedDuring = level.IsRegionRefused(DomainKey);
    level.EndRegionDrag();

    // Then
    Assert.False(isRefusedBefore);
    Assert.True(isRefusedDuring);
    Assert.False(level.IsRegionRefused(DomainKey));
  }

  [Fact]
  public async Task ArrangeRegions_WhenRefused_ShowsTheReasonAndPutsTheRegionBack()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemLevelViewModel level = LevelWithRegion(dialogs, out FakeOpenSystem openSystem);
    RegionPlaceDto[] places = { new RegionPlaceDto(DomainId, new RegionArrangementDto(X: 10, Y: 20)) };
    openSystem.FailNextWith("Not there.");

    // When
    bool isRefusedArranged = await level.ArrangeRegions(places);
    bool isArranged = await level.ArrangeRegions(places);

    // Then
    Assert.False(isRefusedArranged);
    Assert.Equal(new[] { "Not there." }, dialogs.ErrorsShown);
    Assert.True(isArranged);
    Assert.Equal(places, Assert.Single(openSystem.Arrangements));
  }

  [Fact]
  public async Task DropInMiddle_ThatDropsAConnection_AsksFirst()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemLevelViewModel level = LevelWithRegion(dialogs, out FakeOpenSystem openSystem);
    ItemId ringId = ItemId.Parse("ring");
    openSystem.AddRegion(ringId, "Ring", null, RegionShape.Circle, true, null, null, null, CodeScopeRef.ForSystem(), null);
    RegionLookDto hollow = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, new RegionArrangementDto(), null, null);
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), RegionBoxes.Map(RegionBoxes.Circle("domain"), RegionBoxes.WithLook("ring", hollow)));
    level.Refresh();
    IntegrationRef link = new IntegrationRef(LinkEndRef.ForRegion(DomainId), ItemId.Parse("depends-on"), LinkEndRef.ForRegion(ringId), ItemId.Parse("depends-on"), ItemId.Parse("depends-on"));
    IntegrationDto connection = new IntegrationDto(link, "Depends on", false);
    openSystem.SurroundCheck = openSystem.SurroundCheck with { ConnectionsDropped = new[] { connection } };
    dialogs.AnswerConfirm(false);
    dialogs.AnswerConfirm(true);

    // When
    bool isCanceledMoved = await level.DropInMiddle(DomainKey, RegionBoxes.KeyOf("ring"));
    ItemId? afterCancel = openSystem.Current.Regions.Single(region => region.Id == ringId).MiddleRegionId;
    bool isMoved = await level.DropInMiddle(DomainKey, RegionBoxes.KeyOf("ring"));

    // Then
    Assert.False(isCanceledMoved);
    Assert.Null(afterCancel);
    Assert.True(isMoved);
    Assert.Equal(DomainId, openSystem.Current.Regions.Single(region => region.Id == ringId).MiddleRegionId);
  }

  private static SystemLevelViewModel LevelWithRegion(ScriptedDialogService dialogs, out FakeOpenSystem openSystem)
  {
    openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddRegion(DomainId, "Domain", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), RegionBoxes.Map(RegionBoxes.Circle("domain")));
    return new SystemLevelViewModel(openSystem, dialogs, componentId => { }, new MapActivity(new InlineBackgroundRunner()));
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task RemoveSelected_WithNestedRegions_AsksWithAList(bool isWithAComponent)
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemLevelViewModel level = LevelWithRegion(dialogs, out FakeOpenSystem openSystem);
    openSystem.AddRegion(ItemId.Parse("rules"), "Rules", null, RegionShape.Circle, false, null, DomainId, null, CodeScopeRef.ForSystem(), null);
    Select(level, isWithAComponent ? new[] { DomainKey, OrdersId.Value } : new[] { DomainKey });
    dialogs.AnswerConfirm(false);
    dialogs.AnswerConfirm(true);

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);
    int regionsAfterNo = openSystem.Current.Regions.Count;
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(2, regionsAfterNo);
    Assert.All(dialogs.ConfirmQuestionsAsked, question => Assert.Contains("Rules", question));
    Assert.Equal(2, dialogs.ConfirmQuestionsAsked.Count);
    Assert.Empty(openSystem.Current.Regions);
    Assert.Equal(isWithAComponent ? 0 : 1, openSystem.Current.Components.Count);
  }

  [Fact]
  public async Task RemoveSelected_WithNoneNested_DoesntAsk()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemLevelViewModel level = LevelWithRegion(dialogs, out FakeOpenSystem openSystem);
    Select(level, DomainKey);

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(openSystem.Current.Regions);
    Assert.Single(openSystem.Current.Components);
  }

  private static void Select(SystemLevelViewModel level, params string[] keys)
  {
    level.Refresh();
    level.Selection.Replace(keys, Array.Empty<MapLineViewModel>());
  }
}
