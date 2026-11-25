using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// What a link started from one source point on one build unit can reach: the pairs it can be
/// linked through, and a verdict for every other build unit in the same component.
/// </summary>
/// <param name="Pairs">Every pair that starts at the source point, in catalog order.</param>
/// <param name="Verdicts">A verdict per build unit in the component, by ID; the source isn't in it.</param>
public sealed record LinkTargets(
  IReadOnlyList<PatternPair> Pairs,
  IReadOnlyDictionary<ItemId, LinkVerdict> Verdicts);
