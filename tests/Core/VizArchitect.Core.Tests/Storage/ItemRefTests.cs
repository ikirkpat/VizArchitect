using VizArchitect.Core.Storage;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Storage;

public class ItemRefTests
{
  [Fact]
  public void ForPlan_NamesThePlansFile()
  {
    // Given
    ItemId planId = ItemId.Parse("add-payments");

    // When
    ItemRef item = ItemRef.ForPlan(planId);

    // Then
    Assert.True(item.IsPlan);
    Assert.Equal(planId, item.PlanId);
    Assert.False(item.IsSystem);
    Assert.NotEqual(ItemRef.ForPlan(ItemId.Parse("other")), item);
  }
}
