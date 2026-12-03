using VizArchitect.Core.Flows;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Flows;

public class FlowUsesTests
{
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
  private static readonly LinkEnd Load = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Orders.Store.Load"));
  private static readonly LinkEnd Save = LinkEnd.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Orders.Store.Save"));

  [Fact]
  public void Count_FlowWithHelperAndInnerFunctionUses_CountsEveryUse()
  {
    // Given
    MethodFlow flow = FlowUsingLoadThreeTimes();

    // When
    int count = FlowUses.Count(flow, Load);

    // Then
    Assert.Equal(3, count);
  }

  [Fact]
  public void Count_SkippedStep_LeavesOutItAndTheStepsInsideIt()
  {
    // Given
    MethodFlow flow = FlowUsingLoadThreeTimes();

    // When
    int count = FlowUses.Count(flow, Load, step => step.Key == "1");

    // Then
    Assert.Equal(2, count);
  }

  // Load used first, in the decision's branch, and in an inner function; Save once.
  private static MethodFlow FlowUsingLoadThreeTimes()
  {
    FlowStep inDecision = FlowStep.ForMemberUse("1.0", Load, 12);
    FlowStep decision = new FlowStep("1", FlowNodeKind.Decision, null, "paid", null, 11, new[] { new FlowBranch("paid", new[] { inDecision }) });
    FlowStep inLambda = FlowStep.ForMemberUse("2.0", Load, 14);
    FlowStep lambda = new FlowStep("2", FlowNodeKind.InnerFunction, null, null, "line => …", 13, new[] { new FlowBranch(null, new[] { inLambda }) });
    return new MethodFlow(new[] { FlowStep.ForMemberUse("0", Load, 10), decision, lambda, FlowStep.ForMemberUse("3", Save, 15) });
  }
}
