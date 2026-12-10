using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The change list, docked left of the map while a plan is open: the plan's title, its change
/// tree, and its comments list under the tree. Clicking an entry goes to its item on the map. Dragging its right edge resizes it,
/// between its MinWidth and MaxWidth; the width is screen state, never saved.
/// </summary>
public partial class PlanChangesPanel : UserControl
{
  /// <summary>The name of the plan's title.</summary>
  public const string PlanTitleName = "PlanTitle";

  /// <summary>The name of the change tree.</summary>
  public const string ChangeTreeName = "ChangeTree";

  /// <summary>The name of the toggle that collapses the tree; the comments list has its own.</summary>
  public const string CollapseButtonName = "CollapseButton";

  /// <summary>The name of each entry's button, which goes to its item.</summary>
  public const string JumpButtonName = "JumpButton";

  /// <summary>The name of the comments list, under the tree.</summary>
  public const string CommentsListName = "CommentsList";

  /// <summary>The name of the strip along the right edge that is dragged to resize the panel.</summary>
  public const string ResizeGripName = "ResizeGrip";

  private Point? dragStart;
  private double widthAtDragStart;

  /// <summary>
  /// Creates the panel.
  /// </summary>
  public PlanChangesPanel()
  {
    InitializeComponent();
  }

  private void OnGripPressed(object? sender, PointerPressedEventArgs args)
  {
    bool isLeftButton = args.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
    if (!isLeftButton)
    {
      return;
    }

    dragStart = args.GetPosition(TopLevel.GetTopLevel(this));
    widthAtDragStart = Bounds.Width;
    args.Pointer.Capture(ResizeGrip);
    args.Handled = true;
  }

  private void OnGripMoved(object? sender, PointerEventArgs args)
  {
    if (dragStart == null)
    {
      return;
    }

    Point position = args.GetPosition(TopLevel.GetTopLevel(this));
    double draggedBy = position.X - dragStart.Value.X;
    Width = Math.Clamp(widthAtDragStart + draggedBy, MinWidth, MaxWidth);
  }

  private void OnGripReleased(object? sender, PointerReleasedEventArgs args)
  {
    if (dragStart == null)
    {
      return;
    }

    dragStart = null;
    args.Pointer.Capture(null);
  }
}
