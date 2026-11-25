using Avalonia;
using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Tests.Map;

public class BoxLayoutTests
{
  [Fact]
  public void Layout_GivesEveryBoxAPositionWithNoOverlaps()
  {
    // Given
    Size boxSize = new Size(160, 60);
    List<LayoutBox> boxes = new List<LayoutBox>();
    for (int number = 1; number <= 7; number++)
    {
      boxes.Add(new LayoutBox("box-" + number, boxSize));
    }

    BoxLayout layout = new BoxLayout();

    // When
    IReadOnlyDictionary<string, Rect> positions = layout.Layout(boxes);

    // Then
    Assert.Equal(boxes.Select(box => box.Key).Order(), positions.Keys.Order());
    Assert.All(positions.Values, position => Assert.Equal(boxSize, position.Size));
    Assert.All(positions.Values, position => Assert.True(position.X >= 0 && position.Y >= 0));
    foreach (Rect first in positions.Values)
    {
      foreach (Rect second in positions.Values.Where(other => other != first))
      {
        Assert.False(first.Intersects(second), $"{first} overlaps {second}");
      }
    }
  }

  [Fact]
  public void Layout_LinkedBoxes_PutsEachSourceAboveItsTarget()
  {
    // Given
    Size boxSize = new Size(160, 60);
    List<LayoutBox> boxes = new List<LayoutBox>
    {
      new LayoutBox("web", boxSize),
      new LayoutBox("domain", boxSize),
      new LayoutBox("data", boxSize),
    };
    List<LayoutEdge> edges = new List<LayoutEdge>
    {
      new LayoutEdge("web", "domain"),
      new LayoutEdge("domain", "data"),
    };

    // When
    IReadOnlyDictionary<string, Rect> positions = new BoxLayout().Layout(boxes, edges);

    // Then
    Assert.True(positions["web"].Bottom < positions["domain"].Top);
    Assert.True(positions["domain"].Bottom < positions["data"].Top);
  }

  [Fact]
  public void Layout_LinkedBoxes_LeavesRoomForALabelBetweenLayers()
  {
    // Given
    Size boxSize = new Size(160, 60);
    List<LayoutBox> boxes = new List<LayoutBox> { new LayoutBox("web", boxSize), new LayoutBox("domain", boxSize) };
    List<LayoutEdge> edges = new List<LayoutEdge> { new LayoutEdge("web", "domain") };

    // When
    IReadOnlyDictionary<string, Rect> positions = new BoxLayout().Layout(boxes, edges);

    // Then
    double gap = positions["domain"].Top - positions["web"].Bottom;
    Assert.True(gap >= BoxLayout.LayerSpacing, $"The layers are only {gap} apart.");
  }
}
