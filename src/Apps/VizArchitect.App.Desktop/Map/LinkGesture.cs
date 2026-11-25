using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Tells the two ways of linking apart, from pointer events in screen units. Pressing an icon and
/// dragging is drag mode: letting go activates. Pressing an icon and letting go without dragging
/// is click mode: the next press and release activates, and a press that drags pans instead.
/// </summary>
public sealed class LinkGesture
{
  /// <summary>How far the pointer must move, in screen units, before a press counts as a drag.</summary>
  public const double DragThreshold = 4;

  private State state = State.Idle;
  private Point pressedAt;
  private Point lastPosition;

  private enum State
  {
    Idle,
    PressedOnIcon,
    Dragging,
    WaitingForClick,
    PressedForClick,
    Panning,
  }

  /// <summary>
  /// Whether a link is being drawn.
  /// </summary>
  public bool IsActive => state != State.Idle;

  /// <summary>
  /// The pointer was pressed on a source point's icon: linking starts.
  /// </summary>
  public void PressOnIcon(Point position)
  {
    state = State.PressedOnIcon;
    pressedAt = position;
    lastPosition = position;
  }

  /// <summary>
  /// The pointer was pressed while waiting for the activating click.
  /// </summary>
  public void Press(Point position)
  {
    if (state != State.WaitingForClick)
    {
      return;
    }

    state = State.PressedForClick;
    pressedAt = position;
    lastPosition = position;
  }

  /// <summary>
  /// The pointer moved.
  /// </summary>
  public LinkGestureResult Move(Point position)
  {
    Vector step = position - lastPosition;
    lastPosition = position;

    if (state == State.PressedOnIcon && IsPastDragThreshold(position))
    {
      state = State.Dragging;
      return LinkGestureResult.None;
    }

    if (state == State.PressedForClick && IsPastDragThreshold(position))
    {
      state = State.Panning;
      Vector fromPress = position - pressedAt;
      return LinkGestureResult.Pan(fromPress);
    }

    if (state == State.Panning)
    {
      return LinkGestureResult.Pan(step);
    }

    return LinkGestureResult.None;
  }

  /// <summary>
  /// The pointer was let go.
  /// </summary>
  public LinkGestureResult Release()
  {
    if (state == State.PressedOnIcon || state == State.Panning)
    {
      state = State.WaitingForClick;
      return LinkGestureResult.None;
    }

    if (state == State.Dragging || state == State.PressedForClick)
    {
      state = State.Idle;
      return LinkGestureResult.Activate;
    }

    return LinkGestureResult.None;
  }

  /// <summary>
  /// Linking ended: cancelled, or finished without an activation.
  /// </summary>
  public void Reset() => state = State.Idle;

  /// <summary>
  /// Linking carries on after an activation that didn't finish it (over its own source), waiting
  /// for the next click.
  /// </summary>
  public void KeepWaiting() => state = State.WaitingForClick;

  private bool IsPastDragThreshold(Point position)
  {
    Vector distance = position - pressedAt;
    bool isPastHorizontally = Math.Abs(distance.X) > DragThreshold;
    bool isPastVertically = Math.Abs(distance.Y) > DragThreshold;
    return isPastHorizontally || isPastVertically;
  }
}
