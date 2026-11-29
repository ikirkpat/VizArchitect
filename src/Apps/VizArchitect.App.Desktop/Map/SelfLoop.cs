using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A line from a box back to itself, drawn as a loop out of its right edge and back in, in map
/// units.
/// </summary>
/// <param name="Start">Where it leaves the box's right edge.</param>
/// <param name="OutTop">Its top outer corner.</param>
/// <param name="OutBottom">Its bottom outer corner.</param>
/// <param name="End">Where it comes back into the box, at the arrow's tip.</param>
/// <param name="LabelSpot">Where its label goes: just right of the loop.</param>
public readonly record struct SelfLoop(Point Start, Point OutTop, Point OutBottom, Point End, Point LabelSpot)
{
  /// <summary>The loop's last leg, which carries the arrowhead.</summary>
  public LineEnds LastLeg => new LineEnds(OutBottom, End);
}
