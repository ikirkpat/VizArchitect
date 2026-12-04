using Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Tests.Map;

public class FlowTreeLayoutTests
{
  private static readonly Size BoxSize = new Size(100, 50);

  [Fact]
  public void Lay_ChildrenSitLeftToRightUnderTheirParent()
  {
    // Given
    LayoutBox[] nodes = { Node("0"), Node("0.0.0"), Node("0.0.1"), Node("0.1.0") };

    // When
    IReadOnlyDictionary<string, Rect> spots = new FlowTreeLayout().Lay(nodes, LayoutOrientation.TopToBottom);

    // Then
    double childTop = spots["0"].Bottom + FlowTreeLayout.LevelGap;
    Assert.All(new[] { "0.0.0", "0.0.1", "0.1.0" }, path => Assert.Equal(childTop, spots[path].Top));
    Assert.True(spots["0.0.0"].Right + FlowTreeLayout.SiblingGap <= spots["0.0.1"].Left);
    Assert.True(spots["0.0.1"].Right + FlowTreeLayout.SiblingGap <= spots["0.1.0"].Left);
    double childrenMiddle = (spots["0.0.0"].Left + spots["0.1.0"].Right) / 2;
    Assert.Equal(childrenMiddle, spots["0"].Center.X);
  }

  [Fact]
  public void Lay_LeftToRight_ChildrenSitTopToBottomRightOfTheirParent()
  {
    // Given
    LayoutBox[] nodes = { Node("0"), Node("0.0.0"), Node("0.0.0.0.0"), Node("0.0.0.0.1"), Node("0.0.1") };

    // When
    IReadOnlyDictionary<string, Rect> spots = new FlowTreeLayout().Lay(nodes, LayoutOrientation.LeftToRight);

    // Then
    Assert.Equal(spots["0"].Right + FlowTreeLayout.LevelGap, spots["0.0.0"].Left);
    Assert.Equal(spots["0.0.0"].Left, spots["0.0.1"].Left);
    Assert.Equal(spots["0.0.0"].Right + FlowTreeLayout.LevelGap, spots["0.0.0.0.0"].Left);
    Assert.True(spots["0.0.0.0.0"].Bottom + FlowTreeLayout.SiblingGap <= spots["0.0.0.0.1"].Top);
    Assert.True(spots["0.0.0.0.1"].Bottom + FlowTreeLayout.SiblingGap <= spots["0.0.1"].Top);
  }

  [Fact]
  public void Lay_ClassFrame_WrapsItsMembers()
  {
    // Given
    Rect save = new Rect(new Point(100, 200), BoxSize);
    Rect load = new Rect(new Point(240, 200), BoxSize);

    // When
    Rect frame = FlowTreeLayout.FrameAround(new[] { save, load });

    // Then
    Assert.True(frame.Contains(save) && frame.Contains(load));
    Assert.Equal(save.Left - FlowTreeLayout.FramePadding, frame.Left);
    Assert.Equal(load.Right + FlowTreeLayout.FramePadding, frame.Right);
    Assert.Equal(save.Top - FlowTreeLayout.FramePadding - FlowTreeLayout.FrameHeaderHeight, frame.Top);
    Assert.Equal(save.Bottom + FlowTreeLayout.FramePadding, frame.Bottom);
  }

  private static LayoutBox Node(string path) => new LayoutBox(path, BoxSize);
}
