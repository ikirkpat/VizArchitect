using Avalonia;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Places map boxes group by group, in order, so none overlap. Top to bottom, a group spreads its
/// boxes in rows and the groups go down the map; left to right, a group stacks its boxes in columns
/// and the groups go across it. A group's rows (or columns) hold about the square root of its box
/// count each, so a big group stays roughly square. Positions are in map units, with the
/// top-left of the whole layout at (0, 0).
/// </summary>
public sealed class GroupLayout
{
  /// <summary>The gap between boxes in a group, and between a group's columns or rows.</summary>
  public const double BoxSpacing = 40;

  /// <summary>
  /// Works out where each box goes, keyed by the box's key.
  /// </summary>
  public IReadOnlyDictionary<string, Rect> Layout(IReadOnlyList<LayoutGroup> groups, LayoutOrientation orientation)
  {
    Dictionary<string, Rect> spots = new Dictionary<string, Rect>();
    double groupStart = 0;
    bool isFirst = true;
    foreach (LayoutGroup group in groups.Where(candidate => candidate.Boxes.Count > 0))
    {
      if (!isFirst)
      {
        groupStart += group.GapBefore;
      }

      groupStart = PlaceGroup(group.Boxes, orientation, groupStart, spots);
      isFirst = false;
    }

    return spots;
  }

  // Places a group's boxes line by line from where it starts, and gives where it ends.
  private static double PlaceGroup(IReadOnlyList<LayoutBox> boxes, LayoutOrientation orientation, double start, Dictionary<string, Rect> spots)
  {
    int perLine = (int)Math.Ceiling(Math.Sqrt(boxes.Count));
    double lineStart = start;
    double end = start;
    for (int first = 0; first < boxes.Count; first += perLine)
    {
      List<LayoutBox> line = boxes.Skip(first).Take(perLine).ToList();
      double thickness = PlaceLine(line, orientation, lineStart, spots);
      end = lineStart + thickness;
      lineStart = end + BoxSpacing;
    }

    return end;
  }

  // Places one row (top to bottom) or column (left to right), and gives how tall or wide it is.
  private static double PlaceLine(List<LayoutBox> line, LayoutOrientation orientation, double lineStart, Dictionary<string, Rect> spots)
  {
    double along = 0;
    double thickness = 0;
    foreach (LayoutBox box in line)
    {
      if (orientation == LayoutOrientation.TopToBottom)
      {
        spots[box.Key] = new Rect(along, lineStart, box.Size.Width, box.Size.Height);
        along += box.Size.Width + BoxSpacing;
        thickness = Math.Max(thickness, box.Size.Height);
      }
      else
      {
        spots[box.Key] = new Rect(lineStart, along, box.Size.Width, box.Size.Height);
        along += box.Size.Height + BoxSpacing;
        thickness = Math.Max(thickness, box.Size.Width);
      }
    }

    return thickness;
  }
}
