using System.Globalization;
using Avalonia;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A line the map drew, and where.
/// </summary>
/// <param name="Line">The line.</param>
/// <param name="Ends">Where it starts and ends, in map units; a loop's last leg.</param>
/// <param name="LabelSpot">Where its label goes, in map units.</param>
/// <param name="Loop">The loop, for a line from a box back to itself; otherwise null.</param>
public readonly record struct DrawnLine(MapLineViewModel Line, LineEnds Ends, Point LabelSpot, SelfLoop? Loop = null)
{
  /// <summary>
  /// The label drawn on it: the pattern's name, with how many links it stands for when that's more
  /// than one.
  /// </summary>
  public string LabelText
  {
    get
    {
      if (Line.Count <= 1)
      {
        return Line.Label;
      }

      return string.Format(CultureInfo.CurrentCulture, MapText.LineCountFormat, Line.Label, Line.Count);
    }
  }
}
