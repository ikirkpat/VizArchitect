using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class FlowStepTests
{
  [Fact]
  public void New_MemberUseWithoutUses_ThrowsDomainRuleException()
  {
    // Given
    LinkEnd? uses = null;

    // When
    DomainRuleException error = Assert.Throws<DomainRuleException>(
      () => new FlowStep("0", FlowNodeKind.MemberUse, uses, null, null, 3));

    // Then
    Assert.Equal(FlowStep.MemberUseNeedsMemberReason, error.Message);
  }

  [Fact]
  public void New_DecisionWithoutText_ThrowsDomainRuleException()
  {
    // Given
    string? condition = null;

    // When
    DomainRuleException error = Assert.Throws<DomainRuleException>(
      () => new FlowStep("0", FlowNodeKind.Decision, null, condition, null, 3));

    // Then
    Assert.Equal(FlowStep.DecisionNeedsTextReason, error.Message);
  }
}
