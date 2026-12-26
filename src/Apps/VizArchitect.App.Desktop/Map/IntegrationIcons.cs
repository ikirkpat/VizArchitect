using Avalonia;
using Avalonia.Media;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Draws the icon Core names for an integration point.
/// </summary>
public static class IntegrationIcons
{
  private const double CornerRadius = 4;
  private const double Inset = 5;
  private const double StrokeThickness = 1.5;

  private static readonly IBrush Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xF4, 0xE0));
  private static readonly IBrush Ink = new SolidColorBrush(Color.FromRgb(0x8A, 0x5A, 0x14));

  /// <summary>
  /// Draws an icon filling a spot, in the current transform's units.
  /// </summary>
  public static void Draw(DrawingContext context, IntegrationIcon icon, Rect spot)
  {
    Pen pen = new Pen(Ink, StrokeThickness);
    context.DrawRectangle(Background, pen, spot, CornerRadius, CornerRadius);

    Rect inside = spot.Deflate(Inset);
    switch (icon)
    {
      case IntegrationIcon.Package:
        DrawPackage(context, pen, inside);
        return;
      case IntegrationIcon.Arrow:
        DrawArrow(context, pen, inside);
        return;
      case IntegrationIcon.Call:
        DrawCall(context, pen, inside);
        return;
      case IntegrationIcon.Inherits:
        DrawInherits(context, pen, inside);
        return;
      case IntegrationIcon.Implements:
        DrawImplements(context, pen, inside);
        return;
      case IntegrationIcon.DependsOn:
        DrawDependsOn(context, pen, inside);
        return;
      case IntegrationIcon.ResultsInCalls:
        DrawResultsInCalls(context, pen, inside);
        return;
    }
  }

  // A call: a pair of brackets, as in a method call's "()".
  private static void DrawCall(DrawingContext context, Pen pen, Rect box)
  {
    double bend = box.Width / 4;
    Point leftTop = new Point(box.Left + bend, box.Top);
    Point leftMiddle = new Point(box.Left, box.Center.Y);
    Point leftBottom = new Point(box.Left + bend, box.Bottom);
    Point rightTop = new Point(box.Right - bend, box.Top);
    Point rightMiddle = new Point(box.Right, box.Center.Y);
    Point rightBottom = new Point(box.Right - bend, box.Bottom);

    context.DrawLine(pen, leftTop, leftMiddle);
    context.DrawLine(pen, leftMiddle, leftBottom);
    context.DrawLine(pen, rightTop, rightMiddle);
    context.DrawLine(pen, rightMiddle, rightBottom);
  }

  // Inheritance: a hollow triangle pointing up at the base, on a short stem.
  private static void DrawInherits(DrawingContext context, Pen pen, Rect box)
  {
    Point tip = new Point(box.Center.X, box.Top);
    double baseY = box.Top + (box.Height / 2);
    Point left = new Point(box.Left, baseY);
    Point right = new Point(box.Right, baseY);

    context.DrawLine(pen, tip, left);
    context.DrawLine(pen, left, right);
    context.DrawLine(pen, right, tip);
    context.DrawLine(pen, new Point(box.Center.X, baseY), new Point(box.Center.X, box.Bottom));
  }

  // Implementation: the inheritance triangle on a dashed stem.
  private static void DrawImplements(DrawingContext context, Pen pen, Rect box)
  {
    Point tip = new Point(box.Center.X, box.Top);
    double baseY = box.Top + (box.Height / 2);
    Point left = new Point(box.Left, baseY);
    Point right = new Point(box.Right, baseY);
    double dash = (box.Bottom - baseY) / 3;

    context.DrawLine(pen, tip, left);
    context.DrawLine(pen, left, right);
    context.DrawLine(pen, right, tip);
    context.DrawLine(pen, new Point(box.Center.X, baseY), new Point(box.Center.X, baseY + dash));
    context.DrawLine(pen, new Point(box.Center.X, box.Bottom - dash), new Point(box.Center.X, box.Bottom));
  }

  // A dependency: an arrow into the bar it leans on.
  private static void DrawDependsOn(DrawingContext context, Pen pen, Rect box)
  {
    double headSize = box.Width / 3;
    Point tip = new Point(box.Right - pen.Thickness, box.Center.Y);

    context.DrawLine(pen, new Point(box.Left, box.Center.Y), tip);
    context.DrawLine(pen, tip, new Point(tip.X - headSize, box.Center.Y - headSize));
    context.DrawLine(pen, tip, new Point(tip.X - headSize, box.Center.Y + headSize));
    context.DrawLine(pen, box.TopRight, box.BottomRight);
  }

  // Resulting calls: two arrowheads, one after the other, as a call passed along.
  private static void DrawResultsInCalls(DrawingContext context, Pen pen, Rect box)
  {
    double headWidth = box.Width / 2;
    foreach (double left in new[] { box.Left, box.Center.X })
    {
      Point tip = new Point(left + headWidth, box.Center.Y);
      context.DrawLine(pen, new Point(left, box.Top), tip);
      context.DrawLine(pen, tip, new Point(left, box.Bottom));
    }
  }

  // A parcel: a box with a lid line and a strip of tape down its middle.
  private static void DrawPackage(DrawingContext context, Pen pen, Rect box)
  {
    context.DrawRectangle(null, pen, box);

    double lidY = box.Top + (box.Height / 3);
    context.DrawLine(pen, new Point(box.Left, lidY), new Point(box.Right, lidY));
    context.DrawLine(pen, new Point(box.Center.X, box.Top), new Point(box.Center.X, box.Bottom));
  }

  // An arrow pointing right: a shaft across the middle, and a head of two strokes at its tip.
  private static void DrawArrow(DrawingContext context, Pen pen, Rect box)
  {
    Point tail = new Point(box.Left, box.Center.Y);
    Point tip = new Point(box.Right, box.Center.Y);
    double headLength = box.Width / 2;

    context.DrawLine(pen, tail, tip);
    context.DrawLine(pen, tip, new Point(box.Right - headLength, box.Top));
    context.DrawLine(pen, tip, new Point(box.Right - headLength, box.Bottom));
  }
}
