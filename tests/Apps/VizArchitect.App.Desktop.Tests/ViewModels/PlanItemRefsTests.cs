using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanItemRefsTests
{
  [Fact]
  public void OfCodeBox_APackageGroupBox_GivesTheGroup()
  {
    // Given
    ItemId loggingId = ItemId.Parse("logging");
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(loggingId));

    // When
    PlanItemRef item = PlanItemRefs.OfCodeBox(box, null);

    // Then
    Assert.Equal(PlanItemRef.ForPackageGroup(loggingId), item);
  }
}
