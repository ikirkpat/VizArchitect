namespace VizArchitect.Domain.Common;

/// <summary>
/// The shape of a region that isn't a sub-region. Any of them can be solid or hollow.
/// </summary>
public enum RegionShape
{
  /// <summary>A rectangle.</summary>
  Rectangle,

  /// <summary>A circle, which stays round when it's resized.</summary>
  Circle,

  /// <summary>An oval, which can be stretched.</summary>
  Oval,

  /// <summary>A triangle, pointing up.</summary>
  Triangle,

  /// <summary>A hexagon.</summary>
  Hexagon,

  /// <summary>An octagon.</summary>
  Octagon,
}
