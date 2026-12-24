using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A named, colored area drawn on the map to show an architecture, with nodes and other regions in
/// it. A sub-region is a part its parent is divided into, so its shape comes from its parent.
/// </summary>
public sealed record Region
{
  /// <summary>
  /// Creates a solid region with no shape, nothing in it and no arrangement.
  /// </summary>
  /// <param name="id">The region's ID.</param>
  /// <param name="name">The region's name.</param>
  /// <param name="color">The color picked for it.</param>
  /// <param name="home">The map level it was last changed on.</param>
  public Region(ItemId id, string name, RegionColor color, MapLevelKey home)
  {
    Id = id;
    Name = name;
    Color = color;
    Home = home;
  }

  /// <summary>The region's ID.</summary>
  public ItemId Id { get; init; }

  /// <summary>The region's name.</summary>
  public string Name { get; init; }

  /// <summary>An optional description.</summary>
  public string? Description { get; init; }

  /// <summary>Its shape; null for a sub-region.</summary>
  public RegionShape? Shape { get; init; }

  /// <summary>Whether it has an empty middle, where it can surround another region.</summary>
  public bool IsHollow { get; init; }

  /// <summary>The color picked for it.</summary>
  public RegionColor Color { get; init; }

  /// <summary>
  /// The region it's nested in; null for none, and for a region that's surrounded, which is wherever
  /// the one around it is.
  /// </summary>
  public ItemId? ParentId { get; init; }

  /// <summary>The region it surrounds, in its hollow middle; null for none.</summary>
  public ItemId? MiddleRegionId { get; init; }

  /// <summary>
  /// Which one it was to be added to its parent, for a sub-region; null for any other region.
  /// </summary>
  public int? SubRegionNumber { get; init; }

  /// <summary>The nodes placed in it, in the order they were placed.</summary>
  public IReadOnlyList<PlacedNode> Nodes { get; init; } = Array.Empty<PlacedNode>();

  /// <summary>How it was arranged by hand, at most once per map level.</summary>
  public IReadOnlyList<RegionArrangement> Arrangements { get; init; } = Array.Empty<RegionArrangement>();

  /// <summary>The map level it was last changed on, where it's drawn when nothing in it is shown.</summary>
  public MapLevelKey Home { get; init; }

  /// <summary>Whether it's a part its parent is divided into.</summary>
  public bool IsSubRegion => SubRegionNumber is not null;
}
