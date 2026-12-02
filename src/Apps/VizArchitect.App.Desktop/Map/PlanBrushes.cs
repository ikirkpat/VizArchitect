using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The colors the map draws a plan's changes in: green for new, red for removed and yellow for
/// changed. Fills are darker in the scope looked at and lighter outside it, like the usual blues.
/// </summary>
public static class PlanBrushes
{
  /// <summary>The fill of a new box in the scope looked at.</summary>
  public static readonly IBrush NewFill = new SolidColorBrush(Color.FromRgb(0x8F, 0xD1, 0x9E));

  /// <summary>The fill of a new box outside the scope looked at.</summary>
  public static readonly IBrush NewOutsideFill = new SolidColorBrush(Color.FromRgb(0xC2, 0xE8, 0xC9));

  /// <summary>The fill of a removed box in the scope looked at.</summary>
  public static readonly IBrush RemovedFill = new SolidColorBrush(Color.FromRgb(0xE8, 0x9A, 0x9A));

  /// <summary>The fill of a removed box outside the scope looked at.</summary>
  public static readonly IBrush RemovedOutsideFill = new SolidColorBrush(Color.FromRgb(0xF4, 0xC7, 0xC7));

  /// <summary>The fill of a changed box in the scope looked at.</summary>
  public static readonly IBrush ChangedFill = new SolidColorBrush(Color.FromRgb(0xF2, 0xD3, 0x6B));

  /// <summary>The fill of a changed box outside the scope looked at.</summary>
  public static readonly IBrush ChangedOutsideFill = new SolidColorBrush(Color.FromRgb(0xF8, 0xE6, 0xA8));

  /// <summary>The border of a new external system's or package's box.</summary>
  public static readonly IBrush NewBorder = new SolidColorBrush(Color.FromRgb(0x2E, 0x9E, 0x5B));

  /// <summary>The border of a removed external system's or package's box.</summary>
  public static readonly IBrush RemovedBorder = new SolidColorBrush(Color.FromRgb(0xC6, 0x28, 0x28));

  /// <summary>The border of a changed external system's or package's box.</summary>
  public static readonly IBrush ChangedBorder = new SolidColorBrush(Color.FromRgb(0xC9, 0x9A, 0x06));

  /// <summary>The stroke of a new line.</summary>
  public static readonly IBrush NewLine = NewBorder;

  /// <summary>The stroke of a removed line.</summary>
  public static readonly IBrush RemovedLine = RemovedBorder;

  /// <summary>The stroke of a changed line.</summary>
  public static readonly IBrush ChangedLine = ChangedBorder;

  /// <summary>
  /// A box's fill for its look, or null for <see cref="PlanLook.None"/>, which keeps the usual fill.
  /// </summary>
  /// <param name="look">The box's plan look.</param>
  /// <param name="isInScope">Whether the box is in the scope looked at.</param>
  public static IBrush? FillOf(PlanLook look, bool isInScope)
  {
    switch (look)
    {
      case PlanLook.New:
        return isInScope ? NewFill : NewOutsideFill;
      case PlanLook.Removed:
        return isInScope ? RemovedFill : RemovedOutsideFill;
      case PlanLook.Changed:
        return isInScope ? ChangedFill : ChangedOutsideFill;
      default:
        return null;
    }
  }

  /// <summary>
  /// The border of a gray box for its look, or null for <see cref="PlanLook.None"/>, which keeps
  /// the usual border.
  /// </summary>
  public static IBrush? BorderOf(PlanLook look)
  {
    switch (look)
    {
      case PlanLook.New:
        return NewBorder;
      case PlanLook.Removed:
        return RemovedBorder;
      case PlanLook.Changed:
        return ChangedBorder;
      default:
        return null;
    }
  }

  /// <summary>
  /// A line's stroke for its look, or null for <see cref="PlanLook.None"/>, which keeps the usual
  /// stroke.
  /// </summary>
  public static IBrush? LineOf(PlanLook look)
  {
    switch (look)
    {
      case PlanLook.New:
        return NewLine;
      case PlanLook.Removed:
        return RemovedLine;
      case PlanLook.Changed:
        return ChangedLine;
      default:
        return null;
    }
  }
}
