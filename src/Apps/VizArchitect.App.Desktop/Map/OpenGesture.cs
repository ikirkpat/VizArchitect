using Avalonia.Input;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Which way a click opens a place, the way a browser opens a link: a middle-click opens it in a
/// tab behind, the command key with the opening click in a tab in front, and the command key with
/// Shift in a new window.
/// </summary>
public static class OpenGesture
{
  /// <summary>The click count of a single click.</summary>
  public const int SingleClickCount = 1;

  /// <summary>The click count of a double-click.</summary>
  public const int DoubleClickCount = 2;

  /// <summary>
  /// The way a click opens, or null when it opens nothing.
  /// </summary>
  /// <param name="button">The mouse button clicked.</param>
  /// <param name="modifiers">The keys held down.</param>
  /// <param name="clickCount">How many clicks in a row this one is.</param>
  /// <param name="opensOnSingleClick">Whether one click opens, as in a list; on the map it takes two.</param>
  public static OpenWay? WayOf(MouseButton button, KeyModifiers modifiers, int clickCount, bool opensOnSingleClick)
  {
    if (button == MouseButton.Middle)
    {
      return OpenWay.NewTabBehind;
    }

    int opensAt = DoubleClickCount;
    if (opensOnSingleClick)
    {
      opensAt = SingleClickCount;
    }

    if (button != MouseButton.Left || clickCount < opensAt)
    {
      return null;
    }

    bool hasCommandKey = modifiers.HasFlag(PlatformKeys.CommandModifiers());
    if (!hasCommandKey)
    {
      return OpenWay.InPlace;
    }

    if (modifiers.HasFlag(KeyModifiers.Shift))
    {
      return OpenWay.NewWindow;
    }

    return OpenWay.NewTabInFront;
  }
}
