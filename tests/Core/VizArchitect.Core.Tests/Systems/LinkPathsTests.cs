using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Tests.Systems;

public class LinkPathsTests
{
  private static readonly Dictionary<string, string[]> Graph = new Dictionary<string, string[]>
  {
    ["web"] = new[] { "domain", "shared" },
    ["domain"] = new[] { "shared" },
    ["shared"] = new[] { "data" },
    ["data"] = Array.Empty<string>(),
  };

  [Fact]
  public void Find_WhenTargetIsReachable_ReturnsTheShortestPath()
  {
    // Given
    Func<string, IEnumerable<string>> next = NextIn(Graph);

    // When
    IReadOnlyList<string>? path = LinkPaths.Find("web", "data", next);

    // Then
    Assert.Equal(new[] { "web", "shared", "data" }, path);
  }

  [Fact]
  public void Find_WhenTargetIsNotReachable_ReturnsNull()
  {
    // Given
    Func<string, IEnumerable<string>> next = NextIn(Graph);

    // When
    IReadOnlyList<string>? path = LinkPaths.Find("data", "web", next);

    // Then
    Assert.Null(path);
  }

  [Fact]
  public void Find_FromAnItemToItself_IsThatItemAlone()
  {
    // Given
    Func<string, IEnumerable<string>> next = NextIn(Graph);

    // When
    IReadOnlyList<string>? path = LinkPaths.Find("domain", "domain", next);

    // Then
    Assert.Equal(new[] { "domain" }, path);
  }

  private static Func<string, IEnumerable<string>> NextIn(Dictionary<string, string[]> graph)
  {
    return item => graph[item];
  }
}
