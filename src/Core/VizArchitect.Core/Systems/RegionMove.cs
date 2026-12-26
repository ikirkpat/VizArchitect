using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Items to put in a region together, or to take out of theirs.
/// </summary>
/// <param name="Items">The items.</param>
/// <param name="ToRegionId">The region they go in; null to take them out.</param>
public sealed record RegionMove(IReadOnlyList<RegionItem> Items, ItemId? ToRegionId);
