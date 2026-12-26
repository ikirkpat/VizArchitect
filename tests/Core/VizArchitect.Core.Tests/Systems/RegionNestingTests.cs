using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class RegionNestingTests
{
  private static readonly ItemId OuterId = ItemId.Parse("outer");
  private static readonly ItemId MiddleId = ItemId.Parse("middle");
  private static readonly ItemId InnerId = ItemId.Parse("inner");
  private static readonly ItemId HolderId = ItemId.Parse("holder");

  [Fact]
  public void IsInside_ThroughSeveralRegions_IsTrue()
  {
    // Given
    Region outer = NewRegion(OuterId);
    Region middle = NewRegion(MiddleId) with { ParentId = OuterId };
    Region inner = NewRegion(InnerId) with { ParentId = MiddleId };
    RegionNesting nesting = new RegionNesting(new[] { inner, outer, middle });

    // When
    bool isInnerInOuter = nesting.IsInside(InnerId, OuterId);
    bool isOuterInInner = nesting.IsInside(OuterId, InnerId);

    // Then
    Assert.True(isInnerInOuter);
    Assert.False(isOuterInInner);
  }

  [Fact]
  public void ParentOf_ASurroundedRegion_IsTheOuterOnesParent()
  {
    // Given
    Region holder = NewRegion(HolderId);
    Region outer = NewRegion(OuterId) with { ParentId = HolderId, IsHollow = true, MiddleRegionId = MiddleId };
    Region middle = NewRegion(MiddleId) with { IsHollow = true, MiddleRegionId = InnerId };
    Region inner = NewRegion(InnerId);
    RegionNesting nesting = new RegionNesting(new[] { inner, outer, middle, holder });

    // When
    ItemId? parent = nesting.ParentOf(InnerId);

    // Then
    Assert.Equal(HolderId, parent);
  }

  [Fact]
  public void ConnectionsBrokenBy_AMove_IncludesThoseOfRegionsNestedFurther()
  {
    // Given
    Region holder = NewRegion(HolderId);
    Region outer = NewRegion(OuterId);
    Region middle = NewRegion(MiddleId) with { ParentId = OuterId };
    Region inner = NewRegion(InnerId) with { ParentId = MiddleId };
    Integration toHolder = CallsFrom(InnerId, HolderId);
    Integration fromHolder = CallsFrom(HolderId, OuterId);
    Integration between = CallsFrom(InnerId, ItemId.Parse("beside"));
    Region beside = NewRegion(ItemId.Parse("beside"));

    // When
    RegionNesting afterMove = new RegionNesting(new[] { holder, outer with { ParentId = HolderId }, middle, inner, beside });
    IReadOnlyList<Integration> broken = afterMove.ConnectionsBrokenBy(new[] { toHolder, fromHolder, between });

    // Then
    Assert.Equal(new[] { toHolder, fromHolder }, broken);
  }

  private static Integration CallsFrom(ItemId sourceId, ItemId targetId)
  {
    return new Integration(
      LinkEnd.ForRegion(sourceId),
      IntegrationCatalog.CallingRegionId,
      LinkEnd.ForRegion(targetId),
      IntegrationCatalog.CalledRegionId,
      IntegrationCatalog.ResultsInCallsToId);
  }

  private static Region NewRegion(ItemId id)
  {
    return new Region(id, id.Value, RegionColor.Parse("#F8BBD0"), MapLevelKey.ForSystem()) { Shape = RegionShape.Circle };
  }
}
