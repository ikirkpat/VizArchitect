using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// The selection part of the map. A plain click selects only the item under the pointer, and a
/// click on empty space selects nothing. With Ctrl held, a click adds the item under the pointer to
/// the selection, or takes it out, and a drag from empty space draws a selection box: on release,
/// every shown box wholly inside it is selected instead of what was (or as well, with Shift held
/// too). The selection box never selects lines.
/// </summary>
public sealed partial class MapCanvas
{
  private const double SelectionAreaThickness = 1;

  private static readonly IBrush SelectionAreaFill = new SolidColorBrush(Color.FromArgb(0x30, 0xE0, 0x7A, 0x1F));
  private static readonly IPen SelectionAreaPen = new Pen(SelectedBorder, SelectionAreaThickness);

  private Point selectionAreaEnd;
  private bool isAddingToSelection;
  private string? soloSelectOnClickKey;

  /// <summary>
  /// The selection box being drawn, in map units; null when none is.
  /// </summary>
  public Rect? SelectionArea
  {
    get
    {
      if (drag != PointerDrag.SelectingArea)
      {
        return null;
      }

      Point start = Viewport.ToMapPoint(dragStartPosition);
      Point end = Viewport.ToMapPoint(selectionAreaEnd);
      return new Rect(start, end).Normalize();
    }
  }

  // Ctrl adds to (or takes from) the selection; it's read from the press, not the keyboard.
  private static bool IsTogglePress(PointerPressedEventArgs args)
  {
    bool isLeftPress = args.GetCurrentPoint(null).Properties.IsLeftButtonPressed;
    return isLeftPress && args.KeyModifiers.HasFlag(KeyModifiers.Control);
  }

  // A press on a box selects only it, or with Ctrl toggles it; a plain press on empty space
  // selects nothing, while Ctrl keeps the selection for the selection box about to be drawn.
  private void SelectPressed(PointerPressedEventArgs args, MapBoxViewModel? pressedBox)
  {
    if (Level is null)
    {
      return;
    }

    soloSelectOnClickKey = null;
    bool toggles = IsTogglePress(args);
    if (pressedBox is not null && toggles)
    {
      Level.Selection.Toggle(pressedBox.Key);
      return;
    }

    // A press on one of several selected boxes keeps them all selected, so they can be dragged
    // together; it selects only that box if it's released without a drag.
    bool isOneOfSeveral = pressedBox is not null
      && Level.Selection.ShownBoxes().Count > 1
      && Level.Selection.ShownBoxes().Any(box => box.Key == pressedBox.Key);
    if (isOneOfSeveral)
    {
      soloSelectOnClickKey = pressedBox!.Key;
      return;
    }

    if (pressedBox is not null)
    {
      Level.Selection.Replace(pressedBox);
      return;
    }

    if (!toggles)
    {
      Level.Selection.Clear();
    }
  }

  private void StartSelectionArea(PointerPressedEventArgs args)
  {
    dragStartPosition = args.GetPosition(this);
    selectionAreaEnd = dragStartPosition;
    isAddingToSelection = args.KeyModifiers.HasFlag(KeyModifiers.Shift);
    args.Pointer.Capture(this);
    drag = PointerDrag.SelectingArea;
  }

  private void GrowSelectionArea(Point pointerPosition)
  {
    selectionAreaEnd = pointerPosition;
    InvalidateVisual();
  }

  // Selects the boxes wholly inside the selection box, instead of or as well as what was.
  private void FinishSelectionArea()
  {
    Rect? area = SelectionArea;
    if (Level is null || area is null)
    {
      return;
    }

    IReadOnlyList<string> keys = current.Placements.BoxesInside(area.Value);
    MapLineViewModel[] noLines = Array.Empty<MapLineViewModel>();
    if (isAddingToSelection)
    {
      Level.Selection.Add(keys, noLines);
    }
    else
    {
      Level.Selection.Replace(keys, noLines);
    }

    InvalidateVisual();
  }

  private void DrawSelectionArea(DrawingContext context)
  {
    if (SelectionArea is not Rect area)
    {
      return;
    }

    context.DrawRectangle(SelectionAreaFill, SelectionAreaPen, area);
  }
}
