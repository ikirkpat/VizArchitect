using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Tests.Map;

public class GroupLayoutTests
{
  private static readonly Size BoxSize = new Size(100, 50);

  [Fact]
  public void Layout_LeftToRight_StacksAGroupInColumnsOfAboutItsSquareRoot()
  {
    // Given
    LayoutGroup group = Group("b", 9, 0);

    // When
    IReadOnlyDictionary<string, Rect> spots = new GroupLayout().Layout(new[] { group }, LayoutOrientation.LeftToRight);

    // Then
    double step = BoxSize.Height + GroupLayout.BoxSpacing;
    double columnStep = BoxSize.Width + GroupLayout.BoxSpacing;
    Assert.Equal(new Point(0, 0), spots["b0"].TopLeft);
    Assert.Equal(new Point(0, step), spots["b1"].TopLeft);
    Assert.Equal(new Point(0, 2 * step), spots["b2"].TopLeft);
    Assert.Equal(new Point(columnStep, 0), spots["b3"].TopLeft);
    Assert.Equal(new Point(2 * columnStep, 2 * step), spots["b8"].TopLeft);
  }

  [Fact]
  public void Layout_LeftToRight_PutsEachGroupRightOfTheOneBefore_PastItsGap()
  {
    // Given
    LayoutGroup first = Group("a", 2, 0);
    LayoutGroup second = Group("b", 1, 270);

    // When
    IReadOnlyDictionary<string, Rect> spots = new GroupLayout().Layout(new[] { first, second }, LayoutOrientation.LeftToRight);

    // Then
    double firstRight = Math.Max(spots["a0"].Right, spots["a1"].Right);
    Assert.Equal(firstRight + 270, spots["b0"].Left);
    Assert.Equal(0, spots["b0"].Top);
  }

  [Fact]
  public void Layout_TopToBottom_SpreadsAGroupInRows_AndPutsEachGroupBelowTheOneBefore()
  {
    // Given
    LayoutGroup first = Group("a", 4, 0);
    LayoutGroup second = Group("b", 1, 90);

    // When
    IReadOnlyDictionary<string, Rect> spots = new GroupLayout().Layout(new[] { first, second }, LayoutOrientation.TopToBottom);

    // Then
    double rowStep = BoxSize.Height + GroupLayout.BoxSpacing;
    double step = BoxSize.Width + GroupLayout.BoxSpacing;
    Assert.Equal(new Point(0, 0), spots["a0"].TopLeft);
    Assert.Equal(new Point(step, 0), spots["a1"].TopLeft);
    Assert.Equal(new Point(0, rowStep), spots["a2"].TopLeft);
    Assert.Equal(spots["a3"].Bottom + 90, spots["b0"].Top);
    Assert.Equal(0, spots["b0"].Left);
  }

  [Fact]
  public void Layout_BoxesOfDifferentSizes_NeverOverlap()
  {
    // Given
    LayoutBox[] boxes =
    {
      new LayoutBox("wide", new Size(400, 50)),
      new LayoutBox("tall", new Size(100, 300)),
      new LayoutBox("small", new Size(60, 40)),
      new LayoutBox("plain", new Size(180, 64)),
      new LayoutBox("other", new Size(250, 120)),
    };

    // When
    IReadOnlyDictionary<string, Rect> spots = new GroupLayout().Layout(new[] { new LayoutGroup(boxes, 0) }, LayoutOrientation.LeftToRight);

    // Then
    List<Rect> placed = spots.Values.ToList();
    for (int first = 0; first < placed.Count; first++)
    {
      for (int second = first + 1; second < placed.Count; second++)
      {
        Assert.False(placed[first].Intersects(placed[second]));
      }
    }
  }

  private static LayoutGroup Group(string prefix, int count, double gapBefore)
  {
    LayoutBox[] boxes = Enumerable.Range(0, count).Select(index => new LayoutBox(prefix + index, BoxSize)).ToArray();
    return new LayoutGroup(boxes, gapBefore);
  }
}
