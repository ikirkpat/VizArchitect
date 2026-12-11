using Avalonia;
using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// How a folded box is drawn: a run of expanded boxes that each show only the next is one box,
/// whose header lists each level on its own line, indented one step per level. Each line keeps its
/// level's fill, look, toggle and badges, so it reads and clicks as that level's own box. The last
/// level owns the box's outline and contents.
/// </summary>
public partial class MapCanvas
{
  private const double LabelLineKindGap = 4;

  /// <summary>
  /// The level of a folded box that a palette entry dragged over the map would be dropped into,
  /// drawn in the drop-target look; null when the drag isn't over a level of a folded box.
  /// </summary>
  public string? DropTargetKey { get; private set; }

  /// <summary>
  /// Marks the level of a folded box under <paramref name="viewPoint"/>, a point on the canvas, as
  /// where a palette entry dragged there would go, and redraws. Over anything else, nothing is
  /// marked.
  /// </summary>
  public void ShowDropTargetAt(Point viewPoint)
  {
    MapBoxViewModel? box = BoxAt(Viewport.ToMapPoint(viewPoint));
    string? key = null;
    if (box is not null && current.Placements.FoldedChainOf(box.Key) is not null)
    {
      key = box.Key;
    }

    if (key == DropTargetKey)
    {
      return;
    }

    DropTargetKey = key;
    InvalidateVisual();
  }

  /// <summary>
  /// Stops marking a level as where a dragged palette entry would go, for when the drag leaves the
  /// map or is dropped.
  /// </summary>
  public void ClearDropTarget()
  {
    if (DropTargetKey is null)
    {
      return;
    }

    DropTargetKey = null;
    InvalidateVisual();
  }

  /// <summary>
  /// Where a level's line is drawn in a folded box's header, in map units, or null when the box
  /// isn't a level of a folded box. The last level's line is the header's bottom one.
  /// </summary>
  public Rect? LabelLineSpotOf(string boxKey)
  {
    SyncPlacements();
    FoldedChain? chain = current.Placements.FoldedChainOf(boxKey);
    if (chain is null || !current.Placements.All.TryGetValue(chain.Last, out Rect whole))
    {
      return null;
    }

    int index = chain.IndexOf(boxKey);
    return NestedBoxLayout.LabelLineIn(whole, chain, index);
  }

  /// <summary>
  /// Where a level's status is drawn on its line in a folded box's header, under its name, in map
  /// units, or null when the box isn't a level of a folded box or has no status.
  /// </summary>
  public Rect? LabelLineStatusSpotOf(string boxKey)
  {
    MapBoxViewModel? box = BoxWithKey(boxKey);
    Rect? line = LabelLineSpotOf(boxKey);
    if (box?.StatusText is null || line is null)
    {
      return null;
    }

    FormattedText status = StatusText(box.StatusText);
    Point origin = LabelLineStatusOrigin(box, line.Value);
    return new Rect(origin, new Size(status.WidthIncludingTrailingWhitespace, status.Height));
  }

  /// <summary>
  /// Where a level's line in a folded box starts its text (its kind label, then its name), in map
  /// units, or null when the box isn't a level of a folded box.
  /// </summary>
  public Point? LabelLineTextOriginOf(string boxKey)
  {
    MapBoxViewModel? box = BoxWithKey(boxKey);
    Rect? line = LabelLineSpotOf(boxKey);
    if (box is null || line is null)
    {
      return null;
    }

    return LabelLineTexts(box, line.Value).Origin;
  }

  /// <summary>
  /// What a level's line in a folded box is filled with, or null when the box isn't a level of a
  /// folded box: the level's own fill, its plan color under a plan.
  /// </summary>
  public IBrush? LabelLineFillOf(string boxKey)
  {
    MapBoxViewModel? box = BoxWithKey(boxKey);
    if (box is null || LabelLineSpotOf(boxKey) is null)
    {
      return null;
    }

    return FillOf(box);
  }

  // Whether a box is the last level of a folded box: it's drawn as the whole box, and its text,
  // toggle and badges go on its line in the header instead.
  private bool IsFoldedBoxLastLevel(MapBoxViewModel box)
  {
    FoldedChain? chain = current.Placements.FoldedChainOf(box.Key);
    return chain is not null && chain.Last == box.Key;
  }

  // Each folded box's lines, drawn after every box so they sit on top of the last level's header.
  private void DrawLabelLines(DrawingContext context)
  {
    foreach (MapBoxViewModel box in AllCurrentBoxes())
    {
      Rect? line = LabelLineSpotOf(box.Key);
      if (line is null)
      {
        continue;
      }

      DrawLabelLine(context, box, line.Value);
    }
  }

  private void DrawLabelLine(DrawingContext context, MapBoxViewModel box, Rect line)
  {
    FoldedChain chain = current.Placements.FoldedChainOf(box.Key)!;
    Rect whole = current.Placements.All[chain.Last];
    RoundedRect outline = new RoundedRect(whole, BoxCornerRadius);
    using (context.PushClip(outline))
    {
      context.FillRectangle(FillOf(box), line);
    }

    DrawLabelLineBorder(context, box, line, chain);

    LabelLineText texts = LabelLineTexts(box, line);
    if (texts.KindLabel is not null)
    {
      context.DrawText(texts.KindLabel, texts.KindLabelOrigin);
    }

    context.DrawText(texts.Name, texts.NameOrigin);
    DrawLabelLineStatus(context, box, line);
    DrawToggle(context, box);
    foreach (ShownBadge badge in BadgesOf(box))
    {
      DrawBadge(context, badge);
    }
  }

  // A level above the last shows its selected, highlighted or drop-target look around its line;
  // the last level shows its look on the whole box's outline, apart from being where a dragged
  // palette entry would go, which marks its own line.
  private void DrawLabelLineBorder(DrawingContext context, MapBoxViewModel box, Rect line, FoldedChain chain)
  {
    BoxLook look = LabelLineLookOf(box);
    bool isDropTarget = box.Key == DropTargetKey;
    if (look == BoxLook.Normal || (chain.Last == box.Key && !isDropTarget))
    {
      return;
    }

    Pen border = new Pen(BorderOf(box, look), BorderThicknessOf(look));
    context.DrawRectangle(null, border, line);
  }

  // How a level's line looks: as its box would, or as a drop target while a palette entry dragged
  // over the map would go into it.
  private BoxLook LabelLineLookOf(MapBoxViewModel box)
  {
    if (box.Key == DropTargetKey)
    {
      return BoxLook.Target;
    }

    return LookOf(box.Key, box);
  }

  // A level's status, such as when a build unit's code was last generated, under its name.
  private static void DrawLabelLineStatus(DrawingContext context, MapBoxViewModel box, Rect line)
  {
    if (box.StatusText is null)
    {
      return;
    }

    FormattedText status = StatusText(box.StatusText);
    context.DrawText(status, LabelLineStatusOrigin(box, line));
  }

  // A line's status starts under its name's text, in the room below its name row.
  private static Point LabelLineStatusOrigin(MapBoxViewModel box, Rect line)
  {
    LabelLineText texts = LabelLineTexts(box, line);
    double nameRowBottom = line.Top + NestedBoxLayout.LabelLineHeight;
    return new Point(texts.Origin.X, nameRowBottom);
  }

  // A line's text: its kind label in small type, then its name, on one row, centered in the row.
  // The row is the line's top; a level with a status has it in the room below.
  private static LabelLineText LabelLineTexts(MapBoxViewModel box, Rect line)
  {
    FormattedText name = LineText(box.Name, FontSize, TextColor);
    FormattedText? kindLabel = box.KindLabel is null ? null : LineText(box.KindLabel, KindLabelFontSize, KindLabelColor);
    Point origin = new Point(line.Left + BoxCornerRadius, line.Top);
    double rowCenter = NameRowOf(line).Center.Y;

    double nameLeft = origin.X;
    Point kindLabelOrigin = origin;
    if (kindLabel is not null)
    {
      kindLabelOrigin = new Point(origin.X, rowCenter - (kindLabel.Height / 2));
      nameLeft = origin.X + kindLabel.WidthIncludingTrailingWhitespace + LabelLineKindGap;
    }

    Point nameOrigin = new Point(nameLeft, rowCenter - (name.Height / 2));
    double end = nameOrigin.X + name.WidthIncludingTrailingWhitespace;
    return new LabelLineText(origin, kindLabel, kindLabelOrigin, name, nameOrigin, end);
  }

  // Where a level's toggle goes on its line: at the right end of its name row, centered in it.
  private static Rect ToggleOnLine(Rect line)
  {
    double top = NameRowOf(line).Center.Y - (ToggleSize / 2);
    return new Rect(line.Right - ToggleInset - ToggleSize, top, ToggleSize, ToggleSize);
  }

  // The top of a level's line, where its kind label, name, toggle and badges go.
  private static Rect NameRowOf(Rect line) => new Rect(line.Left, line.Top, line.Width, NestedBoxLayout.LabelLineHeight);

  // One line's text, and where each part of it is drawn.
  private sealed record LabelLineText(
    Point Origin,
    FormattedText? KindLabel,
    Point KindLabelOrigin,
    FormattedText Name,
    Point NameOrigin,
    double End);
}
