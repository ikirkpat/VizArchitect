using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// What a link started from one source point on one build unit can reach. Read once when linking
/// starts; nothing changes while linking.
/// </summary>
/// <param name="Pairs">Every pair that starts at the source point; a new build unit is linked through the first.</param>
/// <param name="Targets">A verdict per build unit in the source's component, by ID; the source isn't in it.</param>
public sealed record LinkTargetsDto(
  IReadOnlyList<LinkPairDto> Pairs,
  IReadOnlyDictionary<ItemId, LinkTargetDto> Targets);
