using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemFlowTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeKey Place = CodeKey.Parse("M:Orders.Service.Place");

  [Fact]
  public void FlowOf_MemberWithFlow_ReturnsItsStepsInOrder()
  {
    // Given
    SoftwareSystem system = SoftwareSystemCodeTests.SystemWithApiAndCore();
    CodeNode service = SoftwareSystemCodeTests.TypeNode("T:Orders.Service");
    CodeNode load = SoftwareSystemCodeTests.MemberNode("M:Orders.Service.Load", service);
    LinkEnd loadEnd = SoftwareSystemCodeTests.CodeEnd(ApiId, load);
    FlowStep first = FlowStep.ForMemberUse("0", loadEnd, 10);
    FlowStep second = FlowStep.ForExit("1", "return", 11);
    MethodFlow flow = new MethodFlow(new[] { first, second });
    CodeNode place = new CodeNode(
      CodeKey.Parse("M:Orders.Service.Place"),
      CodeNodeKind.Member,
      "«method»",
      "Place",
      service.Key,
      service.Key,
      flow: flow);

    BuildUnitCode code = new BuildUnitCode(GeneratedAt, null, new[] { service, load, place }, Array.Empty<Integration>(), true);
    system.SetBuildUnitCode(OrdersId, ApiId, code);

    // When
    MethodFlow? found = system.FlowOf(CodeOwner.ForBuildUnit(OrdersId, ApiId), place.Key);

    // Then
    Assert.NotNull(found);
    Assert.Equal(new[] { "0", "1" }, found.Steps.Select(step => step.Key));
    Assert.Equal(loadEnd, found.Steps[0].Uses);
    Assert.Equal(FlowNodeKind.Exit, found.Steps[1].Kind);
  }

  [Fact]
  public void AddPlannedFlowStep_AfterAStep_PlacesItNext()
  {
    // Given
    SoftwareSystem system = SystemWithPlaceFlow();

    // When
    system.AddPlannedFlowStep(Api, Place, "p1", FlowNodeKind.Exit, null, "throw", null, new FlowStepPlace(null, 0, "0"));

    // Then
    MethodFlow flow = system.FlowOf(Api, Place)!;
    Assert.Equal(new[] { "0", "p1", "1", "2" }, flow.Steps.Select(step => step.Key));
    Assert.Equal("throw", flow.Steps[1].Text);
    Assert.Equal(0, flow.Steps[1].Line);
  }

  [Fact]
  public void AddPlannedFlowStep_FirstInABranch()
  {
    // Given
    SoftwareSystem system = SystemWithPlaceFlow();

    // When
    system.AddPlannedFlowStep(Api, Place, "p1", FlowNodeKind.Decision, null, "order.IsPaid", null, new FlowStepPlace("1", 0, null));

    // Then
    FlowStep loop = system.FlowOf(Api, Place)!.Steps[1];
    Assert.Equal(new[] { "p1", "1.0" }, loop.Branches[0].Steps.Select(step => step.Key));
    Assert.Equal(new[] { "order.IsPaid", "else" }, loop.Branches[0].Steps[0].Branches.Select(branch => branch.Label));
  }

  [Fact]
  public void MovePlannedFlowStep_ToAnotherBranch()
  {
    // Given
    SoftwareSystem system = SystemWithPlaceFlow();

    // When
    system.MovePlannedFlowStep(Api, Place, "2", new FlowStepPlace("1", 0, "1.0"));

    // Then
    MethodFlow flow = system.FlowOf(Api, Place)!;
    Assert.Equal(new[] { "0", "1" }, flow.Steps.Select(step => step.Key));
    Assert.Equal(new[] { "1.0", "2" }, flow.Steps[1].Branches[0].Steps.Select(step => step.Key));
  }

  [Fact]
  public void EditPlannedFlowStep_ChangesItsText()
  {
    // Given
    SoftwareSystem system = SystemWithPlaceFlow();

    // When
    system.EditPlannedFlowStep(Api, Place, "1", FlowNodeKind.Loop, null, "order.Lines", null);

    // Then
    FlowStep loop = system.FlowOf(Api, Place)!.Steps[1];
    Assert.Equal("order.Lines", loop.Text);
    Assert.Equal(new[] { "1.0" }, loop.Branches[0].Steps.Select(step => step.Key));
  }

  [Fact]
  public void RemovePlannedFlowStep_MarksItRemoved()
  {
    // Given
    SoftwareSystem system = SystemWithPlaceFlow();

    // When
    system.RemovePlannedFlowStep(Api, Place, "2");

    // Then
    Assert.True(system.IsRemoved(PlanItemRef.ForFlowStep(Api, Place, "2")));
    Assert.Equal(new[] { "0", "1", "2" }, system.FlowOf(Api, Place)!.Steps.Select(step => step.Key));
  }

  [Fact]
  public void AddPlannedFlowStep_PlaceGone_ThrowsDomainRuleException()
  {
    // Given
    SoftwareSystem system = SystemWithPlaceFlow();

    // When
    DomainRuleException error = Assert.Throws<DomainRuleException>(
      () => system.AddPlannedFlowStep(Api, Place, "p1", FlowNodeKind.Exit, null, "return", null, new FlowStepPlace(null, 0, "9")));

    // Then
    Assert.Equal(string.Format(SoftwareSystem.NoSuchFlowStepReasonFormat, "9"), error.Message);
  }

  // Place's flow: a use of Load, a loop over the lines holding a use of Load, then a return.
  private static SoftwareSystem SystemWithPlaceFlow()
  {
    SoftwareSystem system = SoftwareSystemCodeTests.SystemWithApiAndCore();
    CodeNode service = SoftwareSystemCodeTests.TypeNode("T:Orders.Service");
    CodeNode load = SoftwareSystemCodeTests.MemberNode("M:Orders.Service.Load", service);
    LinkEnd loadEnd = SoftwareSystemCodeTests.CodeEnd(ApiId, load);
    FlowStep inner = FlowStep.ForMemberUse("1.0", loadEnd, 12);
    FlowStep loop = new FlowStep("1", FlowNodeKind.Loop, null, "lines", null, 11, new[] { new FlowBranch(null, new[] { inner }) });
    MethodFlow flow = new MethodFlow(new[] { FlowStep.ForMemberUse("0", loadEnd, 10), loop, FlowStep.ForExit("2", "return", 13) });
    CodeNode place = new CodeNode(Place, CodeNodeKind.Member, "«method»", "Place", service.Key, service.Key, flow: flow);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, new[] { service, load, place }, Array.Empty<Integration>(), true));
    return system;
  }
}
