using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.CodeMaps.CodeMapBuilderTests;
using static VizArchitect.Core.Tests.Systems.CodeMoveSystems;

namespace VizArchitect.Core.Tests.Systems;

public class CodeMoveLinksTests
{
  [Fact]
  public void Of_ReturnsEveryCodeLinkIntoOrOutOfTheItemAndAnythingInsideIt()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    CodeMoveLinks moved = CodeMoveLinks.Of(system, WebOwner, WebNamespace);

    // Then
    Assert.Equal(
      new[] { SendCallsFormat(), ShowCallsPlace() },
      moved.Links.Select(link => link.Link).OrderBy(link => link.Source.CodeKey!.Value));
  }

  [Fact]
  public void Of_MarksWhichEndsAreInsideTheSubtree()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    CodeMoveLinks moved = CodeMoveLinks.Of(system, WebOwner, Helper);

    // Then
    CodeMoveLink link = Assert.Single(moved.Links);
    Assert.Equal(new CodeMoveLink(SendCallsFormat(), false, true), link);
  }

  [Fact]
  public void Of_ALinkWithBothEndsInside_HasBothEndsInside()
  {
    // Given
    Integration showCallsFormat = Calls(WebOwner, Show.Value, WebOwner, Format.Value, ItemKind.Member);
    SoftwareSystem system = Shop();
    BuildUnitCode code = system.Components[0].BuildUnits[0].Code!;
    List<Integration> links = code.Links.Append(showCallsFormat).ToList();
    system.SetBuildUnitCode(OrdersId, WebId, new BuildUnitCode(code.LastGeneratedAt, null, code.Nodes, links, true));

    // When
    CodeMoveLinks moved = CodeMoveLinks.Of(system, WebOwner, WebNamespace);

    // Then
    Assert.Contains(new CodeMoveLink(showCallsFormat, true, true), moved.Links);
  }

  [Fact]
  public void Of_GivesTheKeysOfTheItemAndEverythingInsideIt()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    CodeMoveLinks moved = CodeMoveLinks.Of(system, WebOwner, Helper);

    // Then
    Assert.Equal(new[] { Helper, Format }.ToHashSet(), moved.Subtree.ToHashSet());
  }
}
