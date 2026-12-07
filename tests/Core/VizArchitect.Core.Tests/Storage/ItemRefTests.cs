using VizArchitect.Core.Planning;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Tests.Storage;

public class ItemRefTests
{
  [Fact]
  public void ForPlan_NamesThePlansFile()
  {
    // Given
    PlanPlace place = PlanPlace.InPlansFolder("add-payments.vap");

    // When
    ItemRef item = ItemRef.ForPlan(place);

    // Then
    Assert.True(item.IsPlan);
    Assert.Equal(place, item.PlanPlace);
    Assert.False(item.IsSystem);
    Assert.NotEqual(ItemRef.ForPlan(PlanPlace.InPlansFolder("other.vap")), item);
  }
}
