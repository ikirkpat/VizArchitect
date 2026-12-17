using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Where some build units may move: a verdict for every component of the system. Reading it
/// changes nothing.
/// </summary>
/// <param name="RefusedReasons">
/// Why moving them to each component is refused, by the component's ID; null when they may go
/// there, or are all there already.
/// </param>
public sealed record BuildUnitMoveTargetsDto(IReadOnlyDictionary<ItemId, string?> RefusedReasons);
