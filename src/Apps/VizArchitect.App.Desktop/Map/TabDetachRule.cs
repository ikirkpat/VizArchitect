using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// When a tab dragged off its bar comes away as a window of its own: once the pointer is about
/// 5 mm from the bar, as in a web browser, so a drag along the bar that wobbles doesn't detach it.
/// </summary>
public static class TabDetachRule
{
  /// <summary>How far from the bar, in millimetres, the pointer goes before the tab comes off.</summary>
  public const double DetachMillimetres = 5;

  private const double DevicePixelsPerInch = 96;
  private const double MillimetresPerInch = 25.4;

  /// <summary>
  /// Whether the pointer is far enough from the bar for the tab to come off.
  /// </summary>
  /// <param name="pointer">The pointer, in screen pixels.</param>
  /// <param name="bar">The tab bar's bounds, in screen pixels.</param>
  /// <param name="renderScaling">The screen's scaling: how many screen pixels make one device-independent pixel.</param>
  public static bool IsDetached(PixelPoint pointer, PixelRect bar, double renderScaling)
  {
    double threshold = DetachMillimetres / MillimetresPerInch * DevicePixelsPerInch * renderScaling;

    double beyondX = Math.Max(bar.X - pointer.X, pointer.X - bar.Right);
    double outsideX = Math.Max(0, beyondX);
    double beyondY = Math.Max(bar.Y - pointer.Y, pointer.Y - bar.Bottom);
    double outsideY = Math.Max(0, beyondY);

    double distanceSquared = (outsideX * outsideX) + (outsideY * outsideY);
    double distance = Math.Sqrt(distanceSquared);
    return distance > threshold;
  }
}
