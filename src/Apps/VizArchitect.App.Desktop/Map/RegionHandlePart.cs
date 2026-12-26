namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// What part of a selected region the architect can drag to size or turn it.
/// </summary>
public enum RegionHandlePart
{
  /// <summary>Its outer edge, which sizes it.</summary>
  OuterEdge,

  /// <summary>The edge of its middle, which sizes that.</summary>
  InnerEdge,

  /// <summary>The spot above it that turns it.</summary>
  Anchor,

  /// <summary>A sub-region's border with the one next to it, or with free space, which changes how much each fills.</summary>
  Border,
}
