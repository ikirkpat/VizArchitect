using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class CodeOwnerTests
{
  [Fact]
  public void ForPackageGroup_IsAPackageGroupAndNothingElse()
  {
    // Given
    ItemId loggingId = ItemId.Parse("logging");

    // When
    CodeOwner owner = CodeOwner.ForPackageGroup(loggingId);

    // Then
    Assert.True(owner.IsPackageGroup);
    Assert.Equal(loggingId, owner.PackageGroupId);
    Assert.False(owner.IsComponent);
    Assert.False(owner.IsBuildUnit);
    Assert.Null(owner.PackageKey);
  }
}
