using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Which regions some items may go to. Reading it changes nothing.
/// </summary>
/// <param name="RefusedReasons">Why each region is refused, by its ID; null when the items may go in it.</param>
/// <param name="MiddleRefusedReasons">
/// The same for each hollow region's middle; null when it may surround the items.
/// </param>
public sealed record RegionTargetsDto(
  IReadOnlyDictionary<ItemId, string?> RefusedReasons,
  IReadOnlyDictionary<ItemId, string?> MiddleRefusedReasons);
