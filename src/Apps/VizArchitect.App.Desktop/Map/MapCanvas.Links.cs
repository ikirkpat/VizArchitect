using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The links part of the map: drawing the lines between boxes, showing a hovered box's source
/// point icons, and drawing a link from one of them.
/// </summary>
public sealed partial class MapCanvas
{
  private const double LineThickness = 1.5;
  private const double ConnectedLineThickness = 2.5;
  private const double LabelFontSize = 11;
  private const string MismatchMark = "!";

  private const double LabelPadding = 2;
  private const double LabelGap = 6;
  private const double ReasonFontSize = 12;
  private const double ReasonOffset = 14;

  private static readonly IBrush LineColor = new SolidColorBrush(Color.FromRgb(0x5A, 0x67, 0x78));
  private static readonly IBrush HollowArrowFill = Brushes.White;
  private static readonly IBrush LabelBackground = new SolidColorBrush(Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF));
  private static readonly IBrush MismatchMarkerFill = new SolidColorBrush(Color.FromRgb(0xE0, 0x7A, 0x1F));
  private static readonly IBrush TargetBorder = new SolidColorBrush(Color.FromRgb(0x2E, 0x9E, 0x5B));
  private static readonly IBrush NotAllowedBorder = new SolidColorBrush(Color.FromRgb(0xC6, 0x28, 0x28));
  private static readonly IBrush HighlightedBorder = new SolidColorBrush(Color.FromRgb(0x8E, 0x44, 0xAD));

  private readonly LinkGesture linkGesture = new LinkGesture();
  private MapBoxViewModel? hoveredBox;
  private Point pointerMapPoint;
  private MapBoxViewModel? boxUnderArrow;

  /// <summary>
  /// Whether a link is being drawn on the level shown.
  /// </summary>
  public bool IsLinking => Level?.Linking is not null;

  /// <summary>
  /// The source point icons shown beside the hovered box, in map units. None while linking, and
  /// none on a code box's line in a folded box, since code links can't be drawn by hand. An item's
  /// line, such as a build unit's, shows its icons as its box would.
  /// </summary>
  public IReadOnlyList<ShownIcon> ShownIcons
  {
    get
    {
      if (Level is null || hoveredBox is null || IsLinking || !LaidOutBoxes.TryGetValue(hoveredBox.Key, out Rect box))
      {
        return Array.Empty<ShownIcon>();
      }

      if (current.Placements.IsLabelLine(hoveredBox.Key) && hoveredBox.Id is null)
      {
        return Array.Empty<ShownIcon>();
      }

      IReadOnlyList<SourcePointDto> points = Level.SourcePointsOf(hoveredBox);
      IReadOnlyList<Rect> spots = LinkGeometry.IconSpots(box, points.Count);
      return points.Select((point, index) => new ShownIcon(point, spots[index])).ToList();
    }
  }

  /// <summary>
  /// Why the box under the arrow can't be the target, or null when there's no such box.
  /// </summary>
  public string? ShownReason => VerdictUnderArrow()?.RefusedReason;

  /// <summary>
  /// What a box on the level shown is filled with: who owns its item. While it's expanded, only
  /// its header is (see <see cref="ContentFillOf(string)"/>). The looks only change its border.
  /// </summary>
  public IBrush FillOf(string boxKey)
  {
    MapBoxViewModel box = Level!.AllBoxes.Single(candidate => candidate.Key == boxKey);
    return FillOf(box);
  }

  /// <summary>
  /// What a box on the level shown is outlined with now: its look's border, or, for an external
  /// system or package the open plan changes, its plan color.
  /// </summary>
  public IBrush BorderOf(string boxKey)
  {
    MapBoxViewModel box = Level!.AllBoxes.Single(candidate => candidate.Key == boxKey);
    BoxLook look = LookOf(boxKey, box);
    return box.IsRegion ? RegionBorderOf(box, look) : BorderOf(box, look);
  }

  /// <summary>
  /// What a line on the level shown is drawn with now: picked out in the selection color, or in
  /// its plan color, or the usual gray.
  /// </summary>
  public IBrush StrokeOf(MapLineViewModel line)
  {
    return PenFor(line, LineLookOf(line)).Brush!;
  }

  /// <summary>
  /// How a box on the level shown is drawn now.
  /// </summary>
  public BoxLook LookOf(string boxKey) => LookOf(boxKey, BoxWithKey(boxKey));

  // Drawing passes the box it already has: finding it by key again for every box drawn costs a
  // pass over all the boxes each time.
  private BoxLook LookOf(string boxKey, MapBoxViewModel? box)
  {
    LinkTargetDto? verdict = VerdictUnderArrow();
    bool isUnderArrow = boxUnderArrow is not null && boxUnderArrow.Key == boxKey;
    if (isUnderArrow && verdict?.Pair is not null)
    {
      return BoxLook.Target;
    }

    if (isUnderArrow && verdict?.RefusedReason is not null)
    {
      return BoxLook.NotAllowed;
    }

    if (dropTargetKey == boxKey)
    {
      return BoxLook.DropTarget;
    }

    if (regionDrop?.Place == RegionDropPlace.Inside && regionDrop.RegionKey == boxKey)
    {
      return RegionDropLook(boxKey);
    }

    if (IsBuildUnitDropTarget(box))
    {
      return BuildUnitDropLook();
    }

    if (Level is not null && Level.Selection.Contains(boxKey))
    {
      return BoxLook.Selected;
    }

    if (box is not null && Level?.IsHighlighted(box) == true)
    {
      return BoxLook.Highlighted;
    }

    if (IsCommentHighlighted(boxKey))
    {
      return BoxLook.Highlighted;
    }

    return BoxLook.Normal;
  }

  /// <summary>
  /// How a line on the level shown is drawn now: picked out when it's selected, or when it goes to
  /// or from a selected box.
  /// </summary>
  public LineLook LineLookOf(MapLineViewModel line)
  {
    if (Level is null)
    {
      return LineLook.Normal;
    }

    if (Level.Selection.Contains(line))
    {
      return LineLook.Selected;
    }

    if (Level.IsConnectedToSelection(line))
    {
      return LineLook.Connected;
    }

    return LineLook.Normal;
  }

  /// <summary>
  /// Where the arrow being drawn ends, in map units, or null when no link is being drawn.
  /// </summary>
  public Point? ArrowEnd
  {
    get
    {
      if (!IsLinking)
      {
        return null;
      }

      return pointerMapPoint;
    }
  }

  /// <summary>
  /// Every line on the level shown and where it's drawn, in map units.
  /// </summary>
  public IReadOnlyList<DrawnLine> DrawnLines
  {
    get
    {
      List<DrawnLine> drawn = new List<DrawnLine>();
      if (Level is null)
      {
        return drawn;
      }

      IReadOnlyDictionary<string, Rect> boxes = LaidOutBoxes;
      foreach (IGrouping<string, MapLineViewModel> sameBoxes in Level.Lines.GroupBy(PairKeyOf))
      {
        AddSideBySide(drawn, sameBoxes.ToList(), boxes);
      }

      return drawn;
    }
  }

  // A press while linking belongs to the link: a right-click cancels it, a left press may activate
  // it or start a pan. A press on a hovered box's icon starts a link. Returns whether it was used.
  private bool HandleLinkPress(PointerPressedEventArgs args, Point pressedAt)
  {
    PointerPointProperties buttons = args.GetCurrentPoint(this).Properties;
    Point screenPoint = args.GetPosition(this);

    if (IsLinking && buttons.IsRightButtonPressed)
    {
      Level!.CancelLinking();
      return true;
    }

    if (IsLinking)
    {
      args.Pointer.Capture(this);
      linkGesture.Press(screenPoint);
      return true;
    }

    if (!buttons.IsLeftButtonPressed || hoveredBox is null)
    {
      return false;
    }

    ShownIcon? icon = IconAt(pressedAt);
    if (icon is null)
    {
      return false;
    }

    Level!.StartLinking(hoveredBox, icon.Value.Point);
    linkGesture.PressOnIcon(screenPoint);
    pointerMapPoint = pressedAt;
    args.Pointer.Capture(this);
    InvalidateVisual();
    return true;
  }

  // A move while linking moves the arrow, and pans when the gesture says so.
  private bool HandleLinkMove(Point screenPoint)
  {
    if (!IsLinking)
    {
      return false;
    }

    LinkGestureResult result = linkGesture.Move(screenPoint);
    if (result.Step == LinkGestureStep.Pan)
    {
      Viewport.PanBy(result.PanBy);
      Level?.NoteView(Viewport.SpotOf());
    }

    pointerMapPoint = Viewport.ToMapPoint(screenPoint);
    boxUnderArrow = BoxAt(pointerMapPoint);
    InvalidateVisual();
    return true;
  }

  private bool HandleLinkRelease(PointerReleasedEventArgs args)
  {
    if (!IsLinking)
    {
      return false;
    }

    args.Pointer.Capture(null);
    LinkGestureResult result = linkGesture.Release();
    if (result.Step == LinkGestureStep.Activate)
    {
      ActivateLinkAt(Viewport.ToMapPoint(args.GetPosition(this)));
    }

    return true;
  }

  // Finishing on a box links to it, cancels, or (on the link's own source) carries on. Finishing
  // on empty space comes with linking to a new build unit.
  private async void ActivateLinkAt(Point mapPoint)
  {
    if (Level is null)
    {
      return;
    }

    MapBoxViewModel? box = BoxAt(mapPoint);
    if (box is null)
    {
      current.Placements.PlaceNextNewAt(mapPoint);
      await Level.FinishLinkingInEmptySpace();
      return;
    }

    await Level.FinishLinkingOn(box);
    if (IsLinking)
    {
      linkGesture.KeepWaiting();
    }
  }

  // The hovered box stays hovered while the pointer is on it or on the strip that holds its icons,
  // gap included, so the icons can be reached. That strip wins over a box it overlaps.
  private void UpdateHover(Point mapPoint)
  {
    ShownIcon? iconUnderPointer = IconAt(mapPoint);

    MapBoxViewModel? hovered = hoveredBox;
    if (!IsInHoverZone(mapPoint))
    {
      hovered = BoxAt(mapPoint);
    }

    string? tip = iconUnderPointer?.Point.Name ?? BadgeTooltipAt(mapPoint) ?? BaseTypesTooltipAt(mapPoint);
    ToolTip.SetTip(this, tip);

    if (ReferenceEquals(hovered, hoveredBox))
    {
      return;
    }

    hoveredBox = hovered;
    InvalidateVisual();
  }

  private bool IsInHoverZone(Point mapPoint)
  {
    if (hoveredBox is null || !LaidOutBoxes.TryGetValue(hoveredBox.Key, out Rect box))
    {
      return false;
    }

    IReadOnlyList<Rect> spots = ShownIcons.Select(icon => icon.Spot).ToList();
    return LinkGeometry.IsInHoverZone(box, spots, mapPoint);
  }

  private ShownIcon? IconAt(Point mapPoint)
  {
    IReadOnlyList<ShownIcon> icons = ShownIcons;
    List<Rect> spots = icons.Select(icon => icon.Spot).ToList();
    int? index = LinkGeometry.IconAt(spots, mapPoint);
    if (index is null)
    {
      return null;
    }

    return icons[index.Value];
  }

  /// <inheritdoc />
  protected override void OnKeyDown(KeyEventArgs args)
  {
    base.OnKeyDown(args);

    if (args.Key != Key.Escape || !IsLinking)
    {
      return;
    }

    Level!.CancelLinking();
    args.Handled = true;
  }

  /// <inheritdoc />
  protected override void OnLostFocus(FocusChangedEventArgs args)
  {
    base.OnLostFocus(args);
    Level?.CancelLinking();
  }

  /// <inheritdoc />
  protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs args)
  {
    base.OnAttachedToVisualTree(args);

    if (TopLevel.GetTopLevel(this) is WindowBase window)
    {
      window.Deactivated += OnWindowDeactivated;
    }
  }

  /// <inheritdoc />
  protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs args)
  {
    base.OnDetachedFromVisualTree(args);

    if (TopLevel.GetTopLevel(this) is WindowBase window)
    {
      window.Deactivated -= OnWindowDeactivated;
    }
  }

  private void OnWindowDeactivated(object? sender, EventArgs args) => Level?.CancelLinking();

  private void OnLinkingChanged()
  {
    if (!IsLinking)
    {
      linkGesture.Reset();
      boxUnderArrow = null;
    }

    InvalidateVisual();
  }

  private void DrawHoverIcons(DrawingContext context)
  {
    foreach (ShownIcon icon in ShownIcons)
    {
      IntegrationIcons.Draw(context, icon.Point.Icon, icon.Spot);
    }
  }

  private void DrawLinkBeingDrawn(DrawingContext context)
  {
    LinkingViewModel? linking = Level?.Linking;
    if (linking is null || !LaidOutBoxes.ContainsKey(linking.Source.Key))
    {
      return;
    }

    LinkSpot source = current.Placements.LinkSpotOf(linking.Source.Key);
    Pen pen = new Pen(LineColor, LineThickness);
    LinkTargetDto? verdict = VerdictUnderArrow();
    if (verdict?.Pair is LinkPairDto pair && LaidOutBoxes.ContainsKey(boxUnderArrow!.Key))
    {
      LinkSpot target = current.Placements.LinkSpotOf(boxUnderArrow.Key);
      LineEnds toTarget = LinkGeometry.LineEnds(source, target, 0);
      DrawArrow(context, toTarget, pen);
      DrawTargetPointIcon(context, pair, toTarget.End);
      return;
    }

    LineEnds ends = LinkGeometry.LineEnds(source, pointerMapPoint);
    DrawArrow(context, ends, pen);
    DrawReason(context, verdict?.RefusedReason);
  }

  private static void DrawTargetPointIcon(DrawingContext context, LinkPairDto pair, Point at)
  {
    double half = LinkGeometry.IconSize / 2;
    Rect spot = new Rect(at.X - half, at.Y - half, LinkGeometry.IconSize, LinkGeometry.IconSize);
    IntegrationIcons.Draw(context, pair.TargetPointIcon, spot);
  }

  private void DrawReason(DrawingContext context, string? reason)
  {
    if (reason is null)
    {
      return;
    }

    FormattedText text = new FormattedText(
      reason,
      CultureInfo.CurrentUICulture,
      FlowDirection.LeftToRight,
      Typeface.Default,
      ReasonFontSize,
      NotAllowedBorder);

    Point origin = new Point(pointerMapPoint.X + ReasonOffset, pointerMapPoint.Y + ReasonOffset);
    context.DrawText(text, origin);
  }

  private LinkTargetDto? VerdictUnderArrow()
  {
    LinkingViewModel? linking = Level?.Linking;
    if (linking is null || boxUnderArrow is null)
    {
      return null;
    }

    return linking.VerdictFor(boxUnderArrow);
  }

  // The selection and linking looks are drawn on top of the plan color.
  private static IBrush BorderOf(MapBoxViewModel box, BoxLook look)
  {
    if (look == BoxLook.Normal && box.Ownership == BoxOwnership.External)
    {
      return PlanBrushes.BorderOf(box.PlanLook) ?? BoxBorder;
    }

    return BorderOf(look);
  }

  private static IBrush BorderOf(BoxLook look)
  {
    if (look == BoxLook.Target)
    {
      return TargetBorder;
    }

    if (look == BoxLook.NotAllowed)
    {
      return NotAllowedBorder;
    }

    if (look == BoxLook.Selected)
    {
      return SelectedBorder;
    }

    if (look == BoxLook.Highlighted)
    {
      return HighlightedBorder;
    }

    if (look == BoxLook.DropTarget)
    {
      return DropTargetBorder;
    }

    return BoxBorder;
  }

  // Lines between the same two boxes, either way round, are drawn side by side. The pair's first
  // box is the one whose key sorts first.
  private static string PairKeyOf(MapLineViewModel line)
  {
    if (RunsBack(line))
    {
      return line.TargetKey + "\n" + line.SourceKey;
    }

    return line.SourceKey + "\n" + line.TargetKey;
  }

  // Whether a line goes from its pair's second box to its first.
  private static bool RunsBack(MapLineViewModel line)
  {
    return string.CompareOrdinal(line.SourceKey, line.TargetKey) > 0;
  }

  private void AddSideBySide(
    List<DrawnLine> drawn,
    IReadOnlyList<MapLineViewModel> lines,
    IReadOnlyDictionary<string, Rect> boxes)
  {
    for (int index = 0; index < lines.Count; index++)
    {
      MapLineViewModel line = lines[index];
      if (!boxes.TryGetValue(line.SourceKey, out Rect source) || !boxes.ContainsKey(line.TargetKey))
      {
        continue;
      }

      bool isLabelShown = line.Label.Length > 0 && HiddenLabels?.Contains(line.Label) != true;
      if (line.SourceKey == line.TargetKey)
      {
        SelfLoop loop = LinkGeometry.SelfLoop(source);
        drawn.Add(new DrawnLine(line, loop.LastLeg, loop.LabelSpot, loop, isLabelShown));
        continue;
      }

      LinkSpot from = current.Placements.LinkSpotOf(line.SourceKey);
      LinkSpot to = current.Placements.LinkSpotOf(line.TargetKey);
      SideBySideLine placed = LinkGeometry.SideBySide(from, to, index, lines.Count, RunsBack(line));
      drawn.Add(new DrawnLine(line, placed.Ends, placed.LabelSpot, null, isLabelShown));
    }
  }

  // Picked-out lines are drawn last, so the lines they cross don't cover them.
  private void DrawLines(DrawingContext context)
  {
    List<DrawnLine> pickedOut = new List<DrawnLine>();
    foreach (DrawnLine drawn in DrawnLines)
    {
      LineLook look = LineLookOf(drawn.Line);
      if (look != LineLook.Normal)
      {
        pickedOut.Add(drawn);
        continue;
      }

      DrawLine(context, drawn, look);
    }

    foreach (DrawnLine drawn in pickedOut)
    {
      LineLook look = LineLookOf(drawn.Line);
      DrawLine(context, drawn, look);
    }
  }

  private static void DrawLine(DrawingContext context, DrawnLine drawn, LineLook look)
  {
    Pen pen = PenFor(drawn.Line, look);
    DrawLoop(context, drawn.Loop, pen);
    DrawArrow(context, drawn.Ends, pen, drawn.Line.ArrowHead);
  }

  private static Pen PenFor(MapLineViewModel line, LineLook look)
  {
    if (look == LineLook.Selected)
    {
      return new Pen(SelectedBorder, SelectedBorderThickness);
    }

    if (look == LineLook.Connected)
    {
      return new Pen(SelectedBorder, ConnectedLineThickness);
    }

    IBrush stroke = PlanBrushes.LineOf(line.PlanLook) ?? LineColor;
    IDashStyle? dashes = line.IsArrowBack ? DashStyle.Dash : null;
    return new Pen(stroke, LineThickness, dashes);
  }

  // A loop's first two legs; its last leg is drawn as the arrow.
  private static void DrawLoop(DrawingContext context, SelfLoop? loop, Pen pen)
  {
    if (loop is not SelfLoop shown)
    {
      return;
    }

    context.DrawLine(pen, shown.Start, shown.OutTop);
    context.DrawLine(pen, shown.OutTop, shown.OutBottom);
  }

  // Labels go on top of the boxes, on a background, so a short gap between boxes can't hide them.
  private void DrawLineLabels(DrawingContext context)
  {
    foreach (DrawnLine drawn in DrawnLines)
    {
      DrawLabel(context, drawn);
    }
  }

  // A press on a line (not on a box) selects only it, or with Ctrl adds it to the selection or
  // takes it out; a right-click also opens its menu. Returns whether there was a line there.
  private bool HandleLinePress(PointerPressedEventArgs args, Point pressedAt)
  {
    MapLineViewModel? line = LineAt(pressedAt);
    if (Level is null || line is null)
    {
      return false;
    }

    PointerPointProperties buttons = args.GetCurrentPoint(this).Properties;
    if (buttons.IsRightButtonPressed)
    {
      Level.SelectForMenu(line);
      OpenIfItShowsAnything(LineMenu, Level.LineMenuItems);
      return true;
    }

    if (IsTogglePress(args))
    {
      Level.Selection.Toggle(line);
    }
    else
    {
      Level.Selection.Replace(line);
    }

    return true;
  }

  private MapLineViewModel? LineAt(Point mapPoint)
  {
    foreach (DrawnLine drawn in DrawnLines)
    {
      if (IsNear(mapPoint, drawn))
      {
        return drawn.Line;
      }
    }

    return null;
  }

  private static bool IsNear(Point mapPoint, DrawnLine drawn)
  {
    if (LinkGeometry.IsNearLine(mapPoint, drawn.Ends))
    {
      return true;
    }

    if (drawn.Loop is not SelfLoop loop)
    {
      return false;
    }

    bool isNearFirstLeg = LinkGeometry.IsNearLine(mapPoint, new LineEnds(loop.Start, loop.OutTop));
    bool isNearSecondLeg = LinkGeometry.IsNearLine(mapPoint, new LineEnds(loop.OutTop, loop.OutBottom));
    return isNearFirstLeg || isNearSecondLeg;
  }

  private static void DrawArrow(DrawingContext context, LineEnds ends, Pen pen)
  {
    DrawArrow(context, ends, pen, ArrowHeadStyle.Open);
  }

  // An open arrowhead is two strokes; a hollow one is a closed triangle, as UML draws inheritance,
  // filled with the map's white so the line doesn't show through it.
  private static void DrawArrow(DrawingContext context, LineEnds ends, Pen pen, ArrowHeadStyle style)
  {
    context.DrawLine(pen, ends.Start, ends.End);

    ArrowHead head = LinkGeometry.ArrowHead(ends);
    if (style == ArrowHeadStyle.Open)
    {
      context.DrawLine(pen, ends.End, head.Left);
      context.DrawLine(pen, ends.End, head.Right);
      return;
    }

    StreamGeometry triangle = new StreamGeometry();
    using (StreamGeometryContext outline = triangle.Open())
    {
      outline.BeginFigure(ends.End, true);
      outline.LineTo(head.Left);
      outline.LineTo(head.Right);
      outline.EndFigure(true);
    }

    context.DrawGeometry(HollowArrowFill, pen, triangle);
  }

  // A line whose pattern's labels are hidden keeps only its mismatch marker, if it has one.
  private static void DrawLabel(DrawingContext context, DrawnLine drawn)
  {
    if (!drawn.IsLabelShown)
    {
      Rect spot = new Rect(drawn.LabelSpot, new Size(0, LabelFontSize));
      DrawMismatchMarker(context, drawn, spot);
      return;
    }

    FormattedText label = new FormattedText(
      drawn.LabelText,
      CultureInfo.CurrentUICulture,
      FlowDirection.LeftToRight,
      Typeface.Default,
      LabelFontSize,
      LineColor);

    Point middle = drawn.LabelSpot;
    double top = middle.Y - label.Height - LabelGap;
    Point origin = new Point(middle.X - (label.Width / 2), top);
    Rect background = new Rect(origin, new Size(label.Width, label.Height)).Inflate(LabelPadding);
    context.DrawRectangle(LabelBackground, null, background, LabelPadding, LabelPadding);
    context.DrawText(label, origin);
    DrawMismatchMarker(context, drawn, background);
  }

  // A mismatched line, or one missing a reference, gets a warning dot with "!" just left of its
  // label.
  private static void DrawMismatchMarker(DrawingContext context, DrawnLine drawn, Rect labelBackground)
  {
    if (!drawn.Line.HasWarning)
    {
      return;
    }

    double radius = labelBackground.Height / 2;
    Point center = new Point(labelBackground.Left - radius - LabelPadding, labelBackground.Center.Y);
    context.DrawEllipse(MismatchMarkerFill, null, center, radius, radius);

    FormattedText mark = new FormattedText(
      MismatchMark,
      CultureInfo.CurrentUICulture,
      FlowDirection.LeftToRight,
      Typeface.Default,
      LabelFontSize,
      Brushes.White);

    context.DrawText(mark, new Point(center.X - (mark.Width / 2), center.Y - (mark.Height / 2)));
  }
}
