using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class BuildUnitCodeTests
{
  [Fact]
  public void NodeOf_AKeyItHolds_ReturnsThatNode()
  {
    // Given
    CodeNode service = TypeNode("T:Orders.Service", "Service");
    CodeNode store = TypeNode("T:Orders.Store", "Store");
    CodeNode[] nodes = new[] { service, store };
    BuildUnitCode owner = new BuildUnitCode(null, null, nodes, Array.Empty<Integration>());

    // When
    CodeNode? found = owner.NodeOf(store.Key);

    // Then
    Assert.Same(store, found);
  }

  [Fact]
  public void NodeOf_AKeyItDoesNotHold_ReturnsNull()
  {
    // Given
    CodeNode service = TypeNode("T:Orders.Service", "Service");
    CodeNode[] nodes = new[] { service };
    BuildUnitCode owner = new BuildUnitCode(null, null, nodes, Array.Empty<Integration>());
    CodeKey missing = CodeKey.Parse("T:Orders.Missing");

    // When
    CodeNode? found = owner.NodeOf(missing);

    // Then
    Assert.Null(found);
  }

  [Fact]
  public void NodeOf_TwoNodesWithTheSameKey_ReturnsTheFirst()
  {
    // Given
    CodeNode first = TypeNode("T:Orders.Service", "First");
    CodeNode second = TypeNode("T:Orders.Service", "Second");
    CodeNode[] nodes = new[] { first, second };
    BuildUnitCode owner = new BuildUnitCode(null, null, nodes, Array.Empty<Integration>());

    // When
    CodeNode? found = owner.NodeOf(first.Key);

    // Then
    Assert.Same(first, found);
  }

  private static CodeNode TypeNode(string key, string name)
  {
    return new CodeNode(CodeKey.Parse(key), CodeNodeKind.Type, "«class»", name, null, null);
  }
}
