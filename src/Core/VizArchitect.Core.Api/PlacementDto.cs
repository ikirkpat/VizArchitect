using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// A node placed in a region.
/// </summary>
/// <param name="Node">The node.</param>
/// <param name="Name">The node's name; its key when it isn't on this machine.</param>
/// <param name="KindLabel">What kind of node it is, as a label.</param>
/// <param name="RegionId">The ID of the region it's placed in.</param>
/// <param name="RegionName">That region's name.</param>
/// <param name="IsOnThisMachine">Whether the node was found; a code item isn't until its code is read here.</param>
public sealed record PlacementDto(
  CodeBoxRef Node,
  string Name,
  string KindLabel,
  ItemId RegionId,
  string RegionName,
  bool IsOnThisMachine);
