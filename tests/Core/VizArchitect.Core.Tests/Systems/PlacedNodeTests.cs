using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class PlacedNodeTests
{
  [Fact]
  public void ForPackage_IsTheSameForEveryVersion()
  {
    // Given
    ExternalPackage older = new ExternalPackage("Serilog", "3.0.0", false, Array.Empty<CodeNode>());
    ExternalPackage newer = new ExternalPackage("serilog", "4.0.0", false, Array.Empty<CodeNode>());

    // When
    PlacedNode first = PlacedNode.ForPackage(older.Name);
    PlacedNode second = PlacedNode.ForPackage(newer.Name);

    // Then
    Assert.Equal(first, second);
    Assert.Equal(first.GetHashCode(), second.GetHashCode());
    Assert.NotEqual(first, PlacedNode.ForPackage("NLog"));
  }
}
