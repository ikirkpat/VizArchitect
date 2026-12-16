using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using static VizArchitect.Core.Tests.Planning.OverlayMergeTests;

namespace VizArchitect.Core.Tests.Planning;

public class ChangeFollowersTests
{
  [Fact]
  public void HoldingPlaces_LinkIntoARemovedType_HoldsItsSource()
  {
    // Given
    PlanEntry removesStore = PlanEntry.For(FollowPlans.Store, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(removesStore));
    ChangeFollowers followers = new ChangeFollowers(planned, SignatureRule.NamesOnly);

    // When
    IReadOnlyCollection<PlanItemRef> holding = followers.HoldingPlaces();

    // Then
    Assert.Contains(FollowPlans.RunPlace, holding);
  }

  [Fact]
  public void HoldingPlaces_MemberUseOfARemovedMember_HoldsItsMember()
  {
    // Given
    PlanEntry removesLoad = PlanEntry.For(FollowPlans.LoadPlace, PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(FollowPlans.Shop(), PlanWith(removesLoad));
    ChangeFollowers followers = new ChangeFollowers(planned, SignatureRule.NamesOnly);

    // When
    IReadOnlyCollection<PlanItemRef> holding = followers.HoldingPlaces();

    // Then
    Assert.Contains(FollowPlans.RunPlace, holding);
  }
}
