using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// What a link started from one source point on one item can reach: the pairs it can be linked
/// through, and a verdict for every other build unit in the same component, or for every other
/// system.
/// </summary>
/// <param name="Pairs">Every pair that starts at the source point, in catalog order.</param>
/// <param name="Verdicts">A verdict per item it could reach, by ID; the source isn't in it.</param>
/// <param name="CodeVerdicts">
/// For a link from a type or member under a plan, a verdict per type or member it could reach, by
/// its end; null otherwise.
/// </param>
public sealed record LinkTargets(
  IReadOnlyList<PatternPair> Pairs,
  IReadOnlyDictionary<ItemId, LinkVerdict> Verdicts,
  IReadOnlyDictionary<LinkEnd, LinkVerdict>? CodeVerdicts = null);
