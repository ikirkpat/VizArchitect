using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// What a pointer event means while linking, and how far to pan when it's a pan.
/// </summary>
/// <param name="Step">What to do.</param>
/// <param name="PanBy">How far to pan, in screen units; zero unless <paramref name="Step"/> is a pan.</param>
public readonly record struct LinkGestureResult(LinkGestureStep Step, Vector PanBy)
{
  /// <summary>Nothing to do.</summary>
  public static LinkGestureResult None { get; } = new LinkGestureResult(LinkGestureStep.None, default);

  /// <summary>Finish linking.</summary>
  public static LinkGestureResult Activate { get; } = new LinkGestureResult(LinkGestureStep.Activate, default);

  /// <summary>Pan the map by this much.</summary>
  public static LinkGestureResult Pan(Vector by) => new LinkGestureResult(LinkGestureStep.Pan, by);
}
