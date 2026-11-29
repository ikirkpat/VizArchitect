using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class SetCodeGroupingChangeTests
{
  [Fact]
  public void ApplyTo_SetsGrouping_WritesSystemFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    SetCodeGroupingChange change = new SetCodeGroupingChange(CodeGrouping.Folder);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(CodeGrouping.Folder, system.CodeGrouping);
    Assert.Equal(new[] { ItemRef.TheSystem }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
  }
}
