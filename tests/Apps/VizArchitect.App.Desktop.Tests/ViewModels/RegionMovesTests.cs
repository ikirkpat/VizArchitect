using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RegionMovesTests
{
  private static readonly ItemId UiId = ItemId.Parse("ui");
  private static readonly ItemId DomainId = ItemId.Parse("domain");
  private static readonly CodeBoxRef Orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("orders")));
  private static readonly CodeBoxRef Billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("billing")));
  private static readonly RegionPlaceDto[] NoPlaces = Array.Empty<RegionPlaceDto>();

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task Move_ThatDropsSomething_AsksFirstAndCancelChangesNothing(bool isConfirmed)
  {
    // Given
    FakeOpenSystem openSystem = SystemWithRegions();
    PlacementDto page = new PlacementDto(Billing, "Billing", "«component»", UiId, "Ui", true);
    IntegrationRef link = new IntegrationRef(
      LinkEndRef.ForRegion(UiId),
      ItemId.Parse("dependent-region"),
      LinkEndRef.ForRegion(DomainId),
      ItemId.Parse("needed-region"),
      ItemId.Parse("depends-on"));
    openSystem.MoveToRegionCheck = new MoveToRegionCheckDto(null, new[] { page }, new[] { new IntegrationDto(link, "depends on", false) });
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(isConfirmed);
    RegionMoves moves = NewMoves(openSystem, dialogs);

    // When
    bool isMoved = await moves.Move(new[] { Orders }, DomainId, CodeScopeRef.ForSystem(), NoPlaces);

    // Then
    Assert.Equal(isConfirmed, isMoved);
    Assert.Equal(isConfirmed ? 1 : 0, openSystem.Current.Regions.Single(region => region.Id == DomainId).Placements.Count);
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Contains("Billing", question);
    Assert.Contains("Ui depends on Domain", question);
  }

  [Fact]
  public async Task Move_ThatDropsNothing_MovesWithoutAsking()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithRegions();
    ScriptedDialogService dialogs = new ScriptedDialogService();

    // When
    bool isMoved = await NewMoves(openSystem, dialogs).Move(new[] { Orders }, DomainId, CodeScopeRef.ForSystem(), NoPlaces);

    // Then
    Assert.True(isMoved);
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Single(openSystem.Current.Regions.Single(region => region.Id == DomainId).Placements);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task ConfirmDrops_AsksOnlyWhenTheMoveTakesNodesOutOfTheirRegions(bool isConfirmed)
  {
    // Given
    FakeOpenSystem openSystem = SystemWithRegions();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(isConfirmed);
    RegionMoves moves = NewMoves(openSystem, dialogs);

    // When
    bool withNothingDropped = await moves.ConfirmDrops(new[] { Orders }, Billing);
    openSystem.PlacementsDropped = new[] { new PlacementDto(Orders, "Orders", "«component»", UiId, "Ui", true) };
    bool withADrop = await moves.ConfirmDrops(new[] { Orders }, Billing);

    // Then
    Assert.True(withNothingDropped);
    Assert.Equal(isConfirmed, withADrop);
    Assert.Contains("Orders", Assert.Single(dialogs.ConfirmQuestionsAsked));
  }

  private static RegionMoves NewMoves(FakeOpenSystem openSystem, ScriptedDialogService dialogs)
  {
    return new RegionMoves(openSystem, dialogs, new MapActivity(new InlineBackgroundRunner()));
  }

  private static FakeOpenSystem SystemWithRegions()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddRegion(UiId, "Ui", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    openSystem.AddRegion(DomainId, "Domain", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    return openSystem;
  }
}
