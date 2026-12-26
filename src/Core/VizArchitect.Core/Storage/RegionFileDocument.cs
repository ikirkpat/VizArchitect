using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// What a region's file, <c>regions/&lt;id&gt;.json</c>, holds.
/// </summary>
/// <param name="Id">The region's ID.</param>
/// <param name="Name">The region's name.</param>
/// <param name="Description">An optional description.</param>
/// <param name="Shape">Its shape; null for a sub-region.</param>
/// <param name="Hollow">Whether it has an empty middle.</param>
/// <param name="Color">The color picked for it, as <c>#RRGGBB</c>.</param>
/// <param name="Parent">The ID of the region it's nested in, if any.</param>
/// <param name="Middle">The ID of the region it surrounds, if any.</param>
/// <param name="SubRegionNumber">Which one it was to be added to its parent, for a sub-region.</param>
/// <param name="Home">The map level it was last changed on; null for the system's level.</param>
/// <param name="Nodes">The nodes placed in it.</param>
/// <param name="Arrangements">How it was arranged by hand, by map level.</param>
/// <param name="Integrations">The connections that start at it.</param>
public sealed record RegionFileDocument(
  string Id,
  string Name,
  string? Description,
  RegionShape? Shape,
  bool Hollow,
  string Color,
  string? Parent,
  string? Middle,
  int? SubRegionNumber,
  MapLevelKeyFileDocument? Home,
  IReadOnlyList<PlacedNodeFileDocument>? Nodes = null,
  IReadOnlyList<RegionArrangementFileDocument>? Arrangements = null,
  IReadOnlyList<RegionLinkFileDocument>? Integrations = null);
