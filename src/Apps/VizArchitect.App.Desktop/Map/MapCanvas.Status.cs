using System.Globalization;
using Avalonia;
using Avalonia.Media;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The status part of the map: a build unit's box shows when its code was last generated along its
/// bottom, and its "code not found" and "new" badges in its top-left corner. The "code not found"
/// badge's tooltip says why. A type box's base types, drawn under its name and cut short to fit,
/// are shown whole in the box's tooltip.
/// </summary>
public sealed partial class MapCanvas
{
  private const double StatusFontSize = 10;
  private const double StatusMargin = 3;
  private const double BadgeFontSize = 9;
  private const double BadgeInset = 4;
  private const double BadgeGap = 3;
  private const double BadgePadding = 3;

  private static readonly IBrush StatusColor = new SolidColorBrush(Color.FromRgb(0x5A, 0x67, 0x78));
  private static readonly IBrush CodeNotFoundBadgeFill = new SolidColorBrush(Color.FromRgb(0xF8, 0xD7, 0xD3));
  private static readonly IBrush NewBadgeFill = new SolidColorBrush(Color.FromRgb(0xD6, 0xF0, 0xD6));

  /// <summary>
  /// The status line drawn along a build unit's box, or null when the box has none.
  /// </summary>
  public string? StatusTextOf(string boxKey) => BoxWithKey(boxKey)?.StatusText;

  /// <summary>
  /// What a type's box says under its name about what it inherits from and implements, or null
  /// when the box has none.
  /// </summary>
  public string? BaseTypesTextOf(string boxKey) => BoxWithKey(boxKey)?.BaseTypesText;

  /// <summary>
  /// The badges drawn on a box, in map units: "code not found" and "new" on build units, and a plan
  /// warning on any box whose change in the open plan no longer lines up.
  /// </summary>
  public IReadOnlyList<ShownBadge> BadgesOf(string boxKey) => BadgesOf(BoxWithKey(boxKey));

  // Drawing and hovering pass the box they already have, rather than finding it by key again.
  private IReadOnlyList<ShownBadge> BadgesOf(MapBoxViewModel? box)
  {
    if (box is null || !LaidOutBoxes.TryGetValue(box.Key, out Rect bounds))
    {
      return Array.Empty<ShownBadge>();
    }

    double left = bounds.Left + BadgeInset;
    if (LabelLineSpotOf(box.Key) is Rect line)
    {
      bounds = line;
      left = LabelLineTexts(box, line).End + BadgeGap;
    }

    List<ShownBadge> badges = new List<ShownBadge>();
    if (box.IsCodeNotFound)
    {
      ShownBadge codeNotFound = BadgeAt(MapText.CodeNotFound, left, bounds.Top + BadgeInset, box.CodeProblem);
      badges.Add(codeNotFound);
      left = codeNotFound.Spot.Right + BadgeGap;
    }

    if (box.IsMarkedNew)
    {
      ShownBadge isNew = BadgeAt(MapText.New, left, bounds.Top + BadgeInset, null);
      badges.Add(isNew);
      left = isNew.Spot.Right + BadgeGap;
    }

    if (box.HasPlanProblem)
    {
      badges.Add(BadgeAt(MapText.PlanProblemBadge, left, bounds.Top + BadgeInset, box.PlanProblem));
    }

    return badges;
  }

  // The height the status line takes at the bottom of a box, so its name sits above it.
  private static double StatusHeightOf(MapBoxViewModel box)
  {
    if (box.StatusText is null)
    {
      return 0;
    }

    return StatusText(box.StatusText).Height + StatusMargin;
  }

  private void DrawStatus(DrawingContext context, MapBoxViewModel box, Rect bounds)
  {
    if (box.StatusText is not null && !box.IsExpanded)
    {
      FormattedText status = StatusText(box.StatusText);
      double top = bounds.Bottom - StatusMargin - status.Height;
      Point origin = new Point(bounds.Center.X - (status.Width / 2), top);
      context.DrawText(status, origin);
    }

    foreach (ShownBadge badge in BadgesOf(box))
    {
      DrawBadge(context, badge);
    }
  }

  private static void DrawBadge(DrawingContext context, ShownBadge badge)
  {
    IBrush fill = badge.Text == MapText.New ? NewBadgeFill : CodeNotFoundBadgeFill;
    context.DrawRectangle(fill, null, badge.Spot, badge.Spot.Height / 2, badge.Spot.Height / 2);

    FormattedText text = BadgeText(badge.Text);
    Point origin = new Point(badge.Spot.Left + BadgePadding, badge.Spot.Top + BadgePadding / 2);
    context.DrawText(text, origin);
  }

  // The base types of the type box under a map point, so a line cut short can be read whole.
  private string? BaseTypesTooltipAt(Point mapPoint) => BoxAt(mapPoint)?.BaseTypesText;

  // The tooltip of the badge under a map point, if there's one with a tooltip there.
  private string? BadgeTooltipAt(Point mapPoint)
  {
    return AllCurrentBoxes()
      .SelectMany(box => BadgesOf(box))
      .FirstOrDefault(badge => badge.Tooltip is not null && badge.Spot.Contains(mapPoint))
      ?.Tooltip;
  }

  private static ShownBadge BadgeAt(string text, double left, double top, string? tooltip)
  {
    FormattedText formatted = BadgeText(text);
    Size size = new Size(formatted.Width + (2 * BadgePadding), formatted.Height + BadgePadding);
    return new ShownBadge(text, new Rect(new Point(left, top), size), tooltip);
  }

  private static FormattedText StatusText(string text) => LineText(text, StatusFontSize, StatusColor);

  private static FormattedText BadgeText(string text) => LineText(text, BadgeFontSize, TextColor);

  // One unwrapped line of text in a font size and color.
  private static FormattedText LineText(string text, double fontSize, IBrush color)
  {
    return new FormattedText(
      text,
      CultureInfo.CurrentUICulture,
      FlowDirection.LeftToRight,
      Typeface.Default,
      fontSize,
      color);
  }
}
