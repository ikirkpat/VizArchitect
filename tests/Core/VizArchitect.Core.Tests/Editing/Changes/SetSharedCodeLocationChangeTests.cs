using VizArchitect.Core.Storage;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class SetSharedCodeLocationChangeTests
{
  [Fact]
  public void WritesOnlyTheSystemFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(ItemId.Parse("orders"), "Orders", null);
    string relativePath = "../shop-code";
    SetSharedCodeLocationChange change = new SetSharedCodeLocationChange(relativePath);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(relativePath, system.SharedCodeLocation);
    Assert.Equal(new[] { ItemRef.TheSystem }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }
}
