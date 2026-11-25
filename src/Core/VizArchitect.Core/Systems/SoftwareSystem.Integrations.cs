using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The links part of the system: adding links between build units, and checking what a link being
/// drawn can reach. Every rule about links is checked here.
/// </summary>
public sealed partial class SoftwareSystem
{
  /// <summary>Why a build unit can't be linked to through a source point that pairs with nothing on it.</summary>
  public const string NoPairReason = "Nothing here can be linked to from this point.";

  /// <summary>Why a build unit can't be linked to again through the same pair.</summary>
  public const string AlreadyLinkedReason = "Already linked.";

  /// <summary>Why a build unit can't be linked to when the link would lead back to its source.</summary>
  public const string LoopReason = "This would make a loop.";

  /// <summary>Why a build unit can't be linked to itself.</summary>
  public const string SelfLinkReason = "A build unit can't be linked to itself.";

  /// <summary>Why build units in different components can't be linked.</summary>
  public const string OtherComponentReason = "Only build units in the same component can be linked.";

  /// <summary>Why a link that isn't there can't be removed.</summary>
  public const string NoSuchLinkReason = "That link isn't there.";

  /// <summary>
  /// Adds a link between two build units.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// A build unit is missing, both ends are the same build unit or in different components, a point
  /// or the pattern is unknown, a point isn't on build units, the pattern doesn't pair the two
  /// points, the same link is already there, or the link would make a loop where loops are blocked.
  /// </exception>
  public void AddIntegration(Integration link)
  {
    RequireLinkIsAllowed(link);
    integrations.Add(link);
  }

  /// <summary>
  /// Removes a link.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such link.</exception>
  public void RemoveIntegration(Integration link)
  {
    if (!integrations.Remove(link))
    {
      throw new DomainRuleException(NoSuchLinkReason);
    }
  }

  /// <summary>
  /// The build units, other than this one, whose links point at it. Their files hold those links.
  /// </summary>
  public IReadOnlyList<BuildUnitRef> SourcesLinkingTo(BuildUnitRef buildUnit)
  {
    return integrations
      .Where(integration => integration.Target == buildUnit && integration.Source != buildUnit)
      .Select(integration => integration.Source)
      .Distinct()
      .ToList();
  }

  /// <summary>
  /// The build units outside a component whose links point at a build unit inside it.
  /// </summary>
  public IReadOnlyList<BuildUnitRef> SourcesLinkingInto(ItemId componentId)
  {
    return integrations
      .Where(integration => integration.Target.ComponentId == componentId && integration.Source.ComponentId != componentId)
      .Select(integration => integration.Source)
      .Distinct()
      .ToList();
  }

  /// <summary>
  /// What a link started from <paramref name="sourcePointId"/> on <paramref name="source"/> can
  /// reach: the pairs it can go through, and a verdict for every other build unit in the same
  /// component.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such build unit or source point, or the point isn't on build units.
  /// </exception>
  public LinkTargets LinkTargetsFor(BuildUnitRef source, ItemId sourcePointId)
  {
    Component component = ComponentHolding(source);
    SourceIntegrationPoint sourcePoint = SourcePointOnBuildUnits(sourcePointId);

    IReadOnlyList<PatternPair> pairs = IntegrationCatalog.BuiltIn.PairsFrom(sourcePointId);
    Dictionary<ItemId, LinkVerdict> verdicts = new Dictionary<ItemId, LinkVerdict>();
    foreach (BuildUnit candidate in component.BuildUnits.Where(buildUnit => buildUnit.Id != source.BuildUnitId))
    {
      BuildUnitRef target = new BuildUnitRef(component.Id, candidate.Id);
      verdicts[candidate.Id] = VerdictFor(source, sourcePoint, target, pairs);
    }

    return new LinkTargets(pairs, verdicts);
  }

  private LinkVerdict VerdictFor(
    BuildUnitRef source,
    SourceIntegrationPoint sourcePoint,
    BuildUnitRef target,
    IReadOnlyList<PatternPair> pairs)
  {
    PatternPair? pair = pairs.FirstOrDefault(IsOnBuildUnits);
    if (pair is null)
    {
      return LinkVerdict.Refused(NoPairReason);
    }

    Integration link = new Integration(source, sourcePoint.Id, target, pair.Pair.TargetPointId, pair.Pattern.Id);
    string? refusedReason = WhyRefused(link, sourcePoint, pair.Pattern);
    if (refusedReason is not null)
    {
      return LinkVerdict.Refused(refusedReason);
    }

    return LinkVerdict.Allowed(pair);
  }

  private void RequireLinkIsAllowed(Integration link)
  {
    ComponentHolding(link.Source);
    ComponentHolding(link.Target);
    RequireEndsDiffer(link);

    SourceIntegrationPoint sourcePoint = SourcePointOnBuildUnits(link.SourcePointId);
    TargetIntegrationPoint targetPoint = TargetPointOnBuildUnits(link.TargetPointId);
    IntegrationPattern pattern = IntegrationCatalog.BuiltIn.Pattern(link.PatternId);
    if (!pattern.HasPair(sourcePoint.Id, targetPoint.Id))
    {
      throw new DomainRuleException($"\"{pattern.Name}\" doesn't link \"{sourcePoint.Name}\" to \"{targetPoint.Name}\".");
    }

    string? refusedReason = WhyRefused(link, sourcePoint, pattern);
    if (refusedReason is not null)
    {
      throw new DomainRuleException(refusedReason);
    }
  }

  private static void RequireEndsDiffer(Integration link)
  {
    if (link.Source == link.Target)
    {
      throw new DomainRuleException(SelfLinkReason);
    }

    if (link.Source.ComponentId != link.Target.ComponentId)
    {
      throw new DomainRuleException(OtherComponentReason);
    }
  }

  private static TargetIntegrationPoint TargetPointOnBuildUnits(ItemId targetPointId)
  {
    TargetIntegrationPoint targetPoint = IntegrationCatalog.BuiltIn.TargetPoint(targetPointId);
    if (!targetPoint.IsAllowedOn(ItemKind.BuildUnit))
    {
      throw new DomainRuleException($"\"{targetPoint.Name}\" can't be on a build unit.");
    }

    return targetPoint;
  }

  private static BuildUnitRef Replaced(BuildUnitRef buildUnit, BuildUnitRef before, BuildUnitRef after)
  {
    if (buildUnit != before)
    {
      return buildUnit;
    }

    return after;
  }

  private static BuildUnitRef MovedToComponent(BuildUnitRef buildUnit, ItemId fromComponentId, ItemId toComponentId)
  {
    if (buildUnit.ComponentId != fromComponentId)
    {
      return buildUnit;
    }

    return new BuildUnitRef(toComponentId, buildUnit.BuildUnitId);
  }

  private void DropLinksTouching(Func<BuildUnitRef, bool> isGone)
  {
    integrations.RemoveAll(integration => isGone(integration.Source) || isGone(integration.Target));
  }

  private void RePointLinks(Func<BuildUnitRef, BuildUnitRef> newRefOf)
  {
    for (int index = 0; index < integrations.Count; index++)
    {
      Integration integration = integrations[index];
      BuildUnitRef source = newRefOf(integration.Source);
      BuildUnitRef target = newRefOf(integration.Target);
      integrations[index] = integration with { Source = source, Target = target };
    }
  }

  // Why the system's links refuse this new one, or null if they don't.
  private string? WhyRefused(Integration link, SourceIntegrationPoint sourcePoint, IntegrationPattern pattern)
  {
    if (integrations.Contains(link))
    {
      return AlreadyLinkedReason;
    }

    bool doesBlockLoops = sourcePoint.DoesBlockLoops || pattern.DoesBlockLoops;
    if (doesBlockLoops && Reaches(link.Target, link.Source, pattern.Id))
    {
      return LoopReason;
    }

    return null;
  }

  // Whether following links of one pattern from one build unit ever arrives at another.
  private bool Reaches(BuildUnitRef from, BuildUnitRef to, ItemId patternId)
  {
    HashSet<BuildUnitRef> visited = new HashSet<BuildUnitRef>();
    Queue<BuildUnitRef> waiting = new Queue<BuildUnitRef>();
    waiting.Enqueue(from);

    while (waiting.Count > 0)
    {
      BuildUnitRef current = waiting.Dequeue();
      if (current == to)
      {
        return true;
      }

      if (!visited.Add(current))
      {
        continue;
      }

      IEnumerable<BuildUnitRef> next = integrations
        .Where(integration => integration.PatternId == patternId && integration.Source == current)
        .Select(integration => integration.Target);

      foreach (BuildUnitRef buildUnit in next)
      {
        waiting.Enqueue(buildUnit);
      }
    }

    return false;
  }

  private static bool IsOnBuildUnits(PatternPair pair)
  {
    TargetIntegrationPoint targetPoint = IntegrationCatalog.BuiltIn.TargetPoint(pair.Pair.TargetPointId);
    return targetPoint.IsAutomatic && targetPoint.IsAllowedOn(ItemKind.BuildUnit);
  }

  private static SourceIntegrationPoint SourcePointOnBuildUnits(ItemId sourcePointId)
  {
    SourceIntegrationPoint sourcePoint = IntegrationCatalog.BuiltIn.SourcePoint(sourcePointId);
    if (!sourcePoint.IsAllowedOn(ItemKind.BuildUnit))
    {
      throw new DomainRuleException($"\"{sourcePoint.Name}\" can't be on a build unit.");
    }

    return sourcePoint;
  }

  // The component the build unit is in. Throws if either one isn't in the system.
  private Component ComponentHolding(BuildUnitRef buildUnit)
  {
    Component component = components[IndexOfComponent(buildUnit.ComponentId)];
    IndexOfBuildUnit(component, buildUnit.BuildUnitId);
    return component;
  }
}
