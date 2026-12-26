using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanItemDetailsViewModelTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly CodeKey CartKey = CodeKey.Parse("T:Shop.Cart");
  private static readonly CodeBoxRef Cart = CodeBoxRef.ForNode(Api, CartKey);
  private static readonly CodeBoxRef PlaceMember = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Cart.Place"));
  private static readonly PaletteItemViewModel ClassItem = new PaletteItemViewModel(PaletteItemKind.Code, "«class»", CodeNodeKind.Type);

  private static readonly PlanningHelpDto TypeHelp = new PlanningHelpDto(new[]
  {
    new PlanningKindDto(
      CodeNodeKind.Type,
      new[] { "«class»", "«interface»" },
      new[] { new PlanningDetailDto("baseTypes", "Base types", true) }),
  });

  [Fact]
  public async Task Draft_Apply_AddsTheItemInTheBackground()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    PlanItemDetailsViewModel details = new PlanItemDetailsViewModel(openSystem, new MapActivity(runner));
    details.StartDraft(ClassItem, PlanDraftPlace.InCode(Api, null));
    details.Name = "Cart";

    // When
    Task apply = details.ApplyCommand.ExecuteAsync(null);
    bool isAddedOnTheUiThread = openSystem.PlanWrites.Count > 0;
    runner.FinishWork();
    await apply;

    // Then
    Assert.False(isAddedOnTheUiThread);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.AddCodeNode), write.Method);
    Assert.False(details.IsShown);
  }

  [Fact]
  public void Draft_Apply_AddsTheItem()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanItemDetailsViewModel details = new PlanItemDetailsViewModel(openSystem, new MapActivity(new InlineBackgroundRunner()));
    details.StartDraft(ClassItem, PlanDraftPlace.InCode(Api, null));
    details.Name = "Cart";
    details.Description = "Holds items";
    details.Details[0].Value = "Entity";

    // When
    details.ApplyCommand.Execute(null);

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.AddCodeNode), write.Method);
    Assert.Equal(new object?[] { Api, null, CodeNodeKind.Type, "«class»", "Cart", "Holds items" }, write.Arguments.Take(6));
    Assert.Equal("Entity", ((IReadOnlyDictionary<string, string>)write.Arguments[6]!)["baseTypes"]);
    Assert.False(details.IsShown);
    Assert.Null(details.Error);
  }

  [Fact]
  public void Draft_Apply_WhenCoreRefuses_ShowsTheReason()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.PlanningHelp = TypeHelp;
    PlanItemDetailsViewModel details = new PlanItemDetailsViewModel(openSystem, new MapActivity(new InlineBackgroundRunner()));
    details.StartDraft(ClassItem, PlanDraftPlace.InCode(Api, null));
    details.Name = "Cart";

    // When
    details.ApplyCommand.Execute(null);

    // Then
    Assert.Equal(FakeOpenSystem.NoPlanOpenReason, details.Error);
    Assert.True(details.IsShown);
    Assert.True(details.IsDraft);
  }

  [Fact]
  public void Selected_PlannedType_ShowsItsFieldsFromTheHelp()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    ScriptCartUnder(openSystem, ApiScope);
    PlanItemDetailsViewModel details = new PlanItemDetailsViewModel(openSystem, new MapActivity(new InlineBackgroundRunner()));

    // When
    details.Select(CartBox());

    // Then
    Assert.True(details.IsShown);
    Assert.False(details.IsDraft);
    Assert.Equal("Cart", details.Name);
    Assert.Equal("Holds items", details.Description);
    Assert.Equal("«class»", details.KindLabel);
    Assert.Equal(new[] { "«class»", "«interface»" }, details.KindLabels);
    PlanDetailFieldViewModel baseTypes = Assert.Single(details.Details);
    Assert.Equal("Base types", baseTypes.Label);
    Assert.True(baseTypes.IsList);
    Assert.Equal("Entity", baseTypes.Value);
    Assert.Equal(string.Empty, details.ParentText);
  }

  [Fact]
  public void Selected_ChangeParent_Apply_MovesIt()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    ScriptCartUnder(openSystem, ApiScope);
    PlanItemDetailsViewModel details = new PlanItemDetailsViewModel(openSystem, new MapActivity(new InlineBackgroundRunner()));
    details.Select(CartBox());
    details.ParentText = "N:Shop.Sales";

    // When
    details.ApplyCommand.Execute(null);

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.MoveCodeNode), write.Method);
    CodeBoxRef sales = CodeBoxRef.ForNode(Cart.Owner, CodeKey.Parse("N:Shop.Sales"));
    Assert.Equal(new object?[] { Cart, sales, false }, write.Arguments);
  }

  [Fact]
  public void Escape_DropsTheDraft()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanItemDetailsViewModel details = new PlanItemDetailsViewModel(openSystem, new MapActivity(new InlineBackgroundRunner()));
    details.StartDraft(ClassItem, PlanDraftPlace.InCode(Api, null));
    details.Name = "Cart";

    // When
    details.EscapeCommand.Execute(null);

    // Then
    Assert.False(details.IsShown);
    Assert.False(details.IsDraft);
    Assert.Empty(openSystem.PlanWrites);
  }

  [Fact]
  public void Step_Apply_CallsEditFlowStep()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanItemDetailsViewModel details = new PlanItemDetailsViewModel(openSystem, new MapActivity(new InlineBackgroundRunner()));
    details.Select(DecisionStepBox());
    details.StepText = "order.IsPaid";

    // When
    details.ApplyCommand.Execute(null);

    // Then
    Assert.True(details.IsStep);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.EditFlowStep), write.Method);
    Assert.Equal(new FlowStepRef(PlaceMember, "1"), write.Arguments[0]);
    Assert.Equal(new FlowStepDraft(PlaceMember, FlowNodeKind.Decision, null, "order.IsPaid", null, new FlowPlace(null, 0, null)), write.Arguments[1]);
  }

  [Fact]
  public void Step_InterfaceUseDrawnAsADecision_EditsItAsAMemberUse()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanItemDetailsViewModel details = new PlanItemDetailsViewModel(openSystem, new MapActivity(new InlineBackgroundRunner()));
    CodeBoxRef send = CodeBoxRef.ForNode(PlaceMember.Owner, CodeKey.Parse("M:Shop.INotifier.Send"));
    FlowNodeDto notify = new FlowNodeDto("0.0.0", "member:send", FlowNodeKind.Decision, "Send()", null, send, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, new FlowStepRef(PlaceMember, "0"), FlowNodeKind.MemberUse);
    details.Select(MapBoxViewModel.ForFlowNode(notify));

    // When
    details.ApplyCommand.Execute(null);

    // Then
    Assert.True(details.HasUses);
    Assert.False(details.HasStepText);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new FlowStepDraft(PlaceMember, FlowNodeKind.MemberUse, send, null, null, new FlowPlace(null, 0, null)), write.Arguments[1]);
  }

  [Fact]
  public void Step_Refused_ShowsReasonUnderFields()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanItemDetailsViewModel details = new PlanItemDetailsViewModel(openSystem, new MapActivity(new InlineBackgroundRunner()));
    details.Select(DecisionStepBox());
    openSystem.ClosePlan();
    details.StepText = "order.IsPaid";

    // When
    details.ApplyCommand.Execute(null);

    // Then
    Assert.Equal(FakeOpenSystem.NoPlanOpenReason, details.Error);
    Assert.True(details.IsShown);
  }

  [Fact]
  public void ARegionDraft_AsksForShapeHollowAndColor()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    PlanItemDetailsViewModel details = new PlanItemDetailsViewModel(openSystem, new MapActivity(new InlineBackgroundRunner()));
    ItemId outerId = ItemId.Parse("outer");
    PaletteItemViewModel regionItem = new PaletteItemViewModel(PaletteItemKind.Region, "Region");
    details.StartDraft(regionItem, PlanDraftPlace.ForRegion(CodeScopeRef.ForSystem(), new MapDropSpot(40, 50, outerId)));
    RegionDraftFieldsViewModel fields = details.Region!;
    RegionColor suggested = fields.Color.Color;
    details.IdText = "domain";
    details.Name = "Domain";
    fields.SelectedShape = fields.Shapes.Single(choice => choice.Shape == RegionShape.Hexagon);
    fields.IsHollow = true;
    fields.Color.Color = openSystem.RegionPastels[0];

    // When
    details.ApplyCommand.Execute(null);

    // Then
    Assert.Equal(openSystem.SuggestedRegionColor, suggested);
    RegionDto region = Assert.Single(openSystem.Current.Regions);
    Assert.Equal((RegionShape.Hexagon, true, openSystem.RegionPastels[0], outerId), (region.Shape, region.IsHollow, region.Color, region.ParentId));
    Assert.Equal(new RegionArrangementDto(X: 40, Y: 50), Assert.Single(region.Levels).Arrangement);
    Assert.False(details.IsShown);
    Assert.Null(details.Region);
  }

  private static MapBoxViewModel DecisionStepBox()
  {
    FlowNodeDto decision = new FlowNodeDto(
      "0.1",
      "step:0.1",
      FlowNodeKind.Decision,
      "paid",
      "paid",
      null,
      null,
      Array.Empty<FlowBranchDto>(),
      null,
      false,
      false,
      null,
      null,
      new FlowStepRef(PlaceMember, "1"));
    return MapBoxViewModel.ForFlowNode(decision);
  }

  private static FakeOpenSystem SystemWithPlanOpen()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    openSystem.PlanningHelp = TypeHelp;
    return openSystem;
  }

  private static CodeBoxDto CartDto()
  {
    Dictionary<string, string> boxDetails = new Dictionary<string, string> { ["baseTypes"] = "Entity" };
    return new CodeBoxDto(Cart, "Cart", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false)
    {
      Description = "Holds items",
      Details = boxDetails,
    };
  }

  private static MapBoxViewModel CartBox() => MapBoxViewModel.ForCode(CartDto());

  // The map path down to Cart, with the level it's a box on just before it.
  private static void ScriptCartUnder(FakeOpenSystem openSystem, CodeScopeRef parentLevel)
  {
    CodeCrumbDto[] path = { new CodeCrumbDto("Orders API", parentLevel), new CodeCrumbDto("Cart", CodeScopeRef.ForBox(Cart)) };
    openSystem.ScriptCodeMap(CodeScopeRef.ForBox(Cart), new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), path));
  }
}
