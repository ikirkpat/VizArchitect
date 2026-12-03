using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemFlowTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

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
}
