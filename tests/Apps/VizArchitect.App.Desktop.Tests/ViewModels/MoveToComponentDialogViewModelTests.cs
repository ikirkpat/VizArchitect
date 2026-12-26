using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MoveToComponentDialogViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly BuildUnitRef Api = new BuildUnitRef(OrdersId, ItemId.Parse("api"));

  [Fact]
  public void SearchText_AsksFindForComponentsOnly()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    MoveToComponentDialogViewModel dialog = new MoveToComponentDialogViewModel(openSystem, new[] { Api });

    // When
    dialog.SearchText = "bill";

    // Then
    FindRequest request = openSystem.FindRequests[^1];
    Assert.Equal("bill", request.Search);
    Assert.Null(request.Scope);
    Assert.True(request.SearchesEntireSystem);
    Assert.Equal(new[] { ItemKind.Component }, request.Kinds);
  }

  [Fact]
  public void SearchText_SelectsTheFirstResult()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.ScriptFind(Component("Billing", BillingId), Component("Bills", ItemId.Parse("bills")));
    MoveToComponentDialogViewModel dialog = new MoveToComponentDialogViewModel(openSystem, new[] { Api });

    // When
    dialog.SearchText = "bill";

    // Then
    Assert.Equal(new[] { "Billing", "Bills" }, dialog.Results.Select(result => result.Name));
    Assert.Same(dialog.Results[0], dialog.SelectedResult);
  }

  [Fact]
  public async Task Accept_MovesTheBuildUnitsToThePickedComponent()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.ScriptFind(Component("Billing", BillingId));
    BuildUnitRef web = new BuildUnitRef(ItemId.Parse("sales"), ItemId.Parse("web"));
    MoveToComponentDialogViewModel dialog = new MoveToComponentDialogViewModel(openSystem, new[] { Api, web });
    dialog.SearchText = "bill";

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    BuildUnitMove move = Assert.Single(openSystem.BuildUnitMoves);
    Assert.Equal(new[] { Api, web }, move.BuildUnits);
    Assert.Equal(BillingId, move.ToComponentId);
  }

  [Fact]
  public async Task Confirm_ThatWouldTakeABuildUnitOutOfItsRegion_AsksAndCancelStaysOpen()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.ScriptFind(Component("Billing", BillingId));
    CodeBoxRef api = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(Api.ComponentId, Api.Id));
    openSystem.PlacementsDropped = new[] { new PlacementDto(api, "Api", "", ItemId.Parse("domain"), "Domain", true) };
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    RegionMoves regionMoves = new RegionMoves(openSystem, dialogs, new MapActivity(new InlineBackgroundRunner()));
    MoveToComponentDialogViewModel dialog = new MoveToComponentDialogViewModel(openSystem, new[] { Api }, regionMoves);
    dialog.SearchText = "bill";

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(openSystem.BuildUnitMoves);
  }

  [Fact]
  public async Task Accept_Refused_ShowsTheReasonAndStaysOpen()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.ScriptFind(Component("Billing", BillingId));
    MoveToComponentDialogViewModel dialog = new MoveToComponentDialogViewModel(openSystem, new[] { Api });
    dialog.SearchText = "bill";
    openSystem.FailNextWith("Another build unit in \"Billing\" is already named \"Orders API\".");

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.Equal("Another build unit in \"Billing\" is already named \"Orders API\".", dialog.ErrorMessage);
  }

  [Fact]
  public async Task Accept_NothingPicked_AsksToPickAComponent()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    MoveToComponentDialogViewModel dialog = new MoveToComponentDialogViewModel(openSystem, new[] { Api });

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.Equal(DialogText.PickAComponentReason, dialog.ErrorMessage);
    Assert.Empty(openSystem.BuildUnitMoves);
  }

  private static FoundItemDto Component(string name, ItemId id)
  {
    return new FoundItemDto(name, "«component»", Array.Empty<string>(), FoundPlace.CurrentLevel, null, id, null);
  }
}
