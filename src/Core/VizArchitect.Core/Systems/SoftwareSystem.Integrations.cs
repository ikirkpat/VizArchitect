using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The links part of the system: adding links between build units, between the open system and its
/// external systems, or between regions, and checking what a link being drawn can reach. Every rule about links is
/// checked here.
/// </summary>
public sealed partial class SoftwareSystem
{
  /// <summary>Why a build unit can't be linked to through a source point that pairs with nothing on it.</summary>
  public const string NoPairReason = "Nothing here can be linked to from this point.";

  /// <summary>Why a build unit can't be linked to again through the same pair.</summary>
  public const string AlreadyLinkedReason = "Already linked.";

  /// <summary>Why a link of a roll-up-only pattern, such as "references", can't be made.</summary>
  public const string RollUpOnlyReason = "These lines only appear when links inside closed boxes roll up; they can't be made.";

  /// <summary>Why a build unit can't be linked to when the link would lead back to its source.</summary>
  public const string LoopReason = "This would make a loop.";

  /// <summary>Why an item can't be linked to itself.</summary>
  public const string SelfLinkReason = "An item can't be linked to itself.";

  /// <summary>Why items of different sorts, such as a build unit and a system, can't be linked.</summary>
  public const string OtherLevelReason = "Only build units with build units, systems with systems, or regions with regions, can be linked.";

  /// <summary>Why two regions can't be connected when one is inside the other.</summary>
  public const string RegionInsideOtherReason = "One of these regions is inside the other, so they can't be connected.";

  /// <summary>Why a link that isn't there can't be removed.</summary>
  public const string NoSuchLinkReason = "That link isn't there.";

  /// <summary>
  /// Adds a link between two build units in one component, between two systems, or between two regions.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// An end is missing, both ends are the same item, the ends are different sorts of item, one region is inside the other, a point or the pattern is unknown, a point isn't allowed on
  /// its end's kind, the pattern doesn't pair the two points, the same link is already there, or the
  /// link would make a loop where loops are blocked.
  /// </exception>
  public void AddIntegration(Integration link)
  {
    RequireNotCode(link);
    RequireLinkIsAllowed(link);
    integrations.Add(link);
  }

  /// <summary>
  /// Removes a link.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such link, or it was found in code.</exception>
  public void RemoveIntegration(Integration link)
  {
    int index = integrations.FindIndex(integration => integration.IsSameLinkAs(link));
    if (index < 0)
    {
      throw new DomainRuleException(NoSuchLinkReason);
    }

    if (integrations[index].IsFromCode)
    {
      throw new DomainRuleException(FoundInCodeReason);
    }

    integrations.RemoveAt(index);
  }

  /// <summary>
  /// The items, other than this one, whose links point at it. Their files hold those links.
  /// </summary>
  public IReadOnlyList<LinkEnd> SourcesLinkingTo(LinkEnd end)
  {
    return integrations
      .Where(integration => integration.Target == end && integration.Source != end)
      .Select(integration => integration.Source)
      .Distinct()
      .ToList();
  }

  /// <summary>
  /// The build units outside a component whose links point at a build unit inside it.
  /// </summary>
  public IReadOnlyList<LinkEnd> SourcesLinkingInto(ItemId componentId)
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
  /// component, or, from a system or region, for every other one.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such item or source point, or the point isn't allowed on the item's kind.
  /// </exception>
  public LinkTargets LinkTargetsFor(LinkEnd source, ItemId sourcePointId)
  {
    RequireEndExists(source);
    SourceIntegrationPoint sourcePoint = SourcePointOn(sourcePointId, source.Kind);

    IReadOnlyList<PatternPair> pairs = IntegrationCatalog.BuiltIn.PairsFrom(sourcePointId);
    Dictionary<ItemId, LinkVerdict> verdicts = new Dictionary<ItemId, LinkVerdict>();
    foreach (LinkEnd target in CandidateTargetsFor(source))
    {
      verdicts[target.Id!] = VerdictFor(source, sourcePoint, target, pairs);
    }

    return new LinkTargets(pairs, verdicts);
  }

  private LinkVerdict VerdictFor(
    LinkEnd source,
    SourceIntegrationPoint sourcePoint,
    LinkEnd target,
    IReadOnlyList<PatternPair> pairs)
  {
    PatternPair? pair = pairs.FirstOrDefault(candidate => IsAutomaticOn(candidate, target.Kind));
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
    RequireEndExists(link.Source);
    RequireEndExists(link.Target);
    RequireEndsDiffer(link);

    SourceIntegrationPoint sourcePoint = SourcePointOn(link.SourcePointId, link.Source.Kind);
    TargetIntegrationPoint targetPoint = TargetPointOn(link.TargetPointId, link.Target.Kind);
    IntegrationPattern pattern = IntegrationCatalog.BuiltIn.Pattern(link.PatternId);
    RequireNotRollUpOnly(pattern);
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

  private static void RequireNotRollUpOnly(IntegrationPattern pattern)
  {
    if (pattern.Origin == PatternOrigin.RollUpOnly)
    {
      throw new DomainRuleException(RollUpOnlyReason);
    }
  }

  private static void RequireNotCode(Integration link)
  {
    if (link.Source.IsCode || link.Target.IsCode)
    {
      throw new DomainRuleException(FromCodeOnlyReason);
    }
  }

  private static void RequireEndsDiffer(Integration link)
  {
    if (link.Source == link.Target)
    {
      throw new DomainRuleException(SelfLinkReason);
    }

    bool isBuildUnitWithAnother = IsOneOfKind(link, ItemKind.BuildUnit);
    bool isRegionWithAnother = IsOneOfKind(link, ItemKind.Region);
    if (isBuildUnitWithAnother || isRegionWithAnother)
    {
      throw new DomainRuleException(OtherLevelReason);
    }
  }

  // Whether just one end of a link is of this kind.
  private static bool IsOneOfKind(Integration link, ItemKind kind) => (link.Source.Kind == kind) != (link.Target.Kind == kind);

  private static TargetIntegrationPoint TargetPointOn(ItemId targetPointId, ItemKind kind)
  {
    TargetIntegrationPoint targetPoint = IntegrationCatalog.BuiltIn.TargetPoint(targetPointId);
    if (!targetPoint.IsAllowedOn(kind))
    {
      throw new DomainRuleException($"\"{targetPoint.Name}\" can't be on {KindText(kind)}.");
    }

    return targetPoint;
  }

  private static LinkEnd Replaced(LinkEnd end, LinkEnd before, LinkEnd after)
  {
    if (end != before)
    {
      return end;
    }

    return after;
  }

  private static LinkEnd MovedToComponent(LinkEnd end, ItemId fromComponentId, ItemId toComponentId)
  {
    if (end.ComponentId != fromComponentId)
    {
      return end;
    }

    return LinkEnd.ForBuildUnit(toComponentId, end.Id!);
  }

  private void DropLinksTouching(Func<LinkEnd, bool> isGone)
  {
    integrations.RemoveAll(integration => isGone(integration.Source) || isGone(integration.Target));
  }

  private void RePointLinks(Func<LinkEnd, LinkEnd> newEndOf)
  {
    for (int index = 0; index < integrations.Count; index++)
    {
      Integration integration = integrations[index];
      LinkEnd source = newEndOf(integration.Source);
      LinkEnd target = newEndOf(integration.Target);
      integrations[index] = integration with { Source = source, Target = target };
    }
  }

  // Why the system's links refuse this new one, or null if they don't.
  private string? WhyRefused(Integration link, SourceIntegrationPoint sourcePoint, IntegrationPattern pattern)
  {
    if (link.Source.Kind == ItemKind.Region && IsOneNestedInTheOther(link.Source.Id!, link.Target.Id!))
    {
      return RegionInsideOtherReason;
    }

    if (integrations.Any(integration => integration.IsSameLinkAs(link)))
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

  // A hollow region and the ones it surrounds are side by side, so they can be connected.
  private bool IsOneNestedInTheOther(ItemId regionId, ItemId otherRegionId)
  {
    RegionNesting nesting = new RegionNesting(regions);
    return nesting.IsNestedIn(regionId, otherRegionId) || nesting.IsNestedIn(otherRegionId, regionId);
  }

  // Whether following links of one pattern from one item ever arrives at another.
  private bool Reaches(LinkEnd from, LinkEnd to, ItemId patternId)
  {
    IReadOnlyList<LinkEnd>? path = LinkPaths.Find(from, to, current => TargetsOf(current, patternId));
    return path is not null;
  }

  // The items one link of a pattern away from an item.
  private IEnumerable<LinkEnd> TargetsOf(LinkEnd source, ItemId patternId)
  {
    return integrations
      .Where(integration => integration.PatternId == patternId && integration.Source == source)
      .Select(integration => integration.Target);
  }

  // Whether the pair's target point is on every item of this kind without being added by hand.
  private static bool IsAutomaticOn(PatternPair pair, ItemKind kind)
  {
    TargetIntegrationPoint targetPoint = IntegrationCatalog.BuiltIn.TargetPoint(pair.Pair.TargetPointId);
    return targetPoint.IsAutomatic && targetPoint.IsAllowedOn(kind);
  }

  private static SourceIntegrationPoint SourcePointOn(ItemId sourcePointId, ItemKind kind)
  {
    SourceIntegrationPoint sourcePoint = IntegrationCatalog.BuiltIn.SourcePoint(sourcePointId);
    if (!sourcePoint.IsAllowedOn(kind))
    {
      throw new DomainRuleException($"\"{sourcePoint.Name}\" can't be on {KindText(kind)}.");
    }

    return sourcePoint;
  }

  private static string KindText(ItemKind kind)
  {
    switch (kind)
    {
      case ItemKind.BuildUnit:
        return "a build unit";
      case ItemKind.System:
        return "the open system";
      case ItemKind.ExternalSystem:
        return "an external system";
      case ItemKind.Type:
        return "a type";
      case ItemKind.Member:
        return "a member";
      case ItemKind.Namespace:
        return "a namespace";
      case ItemKind.CodeFolder:
        return "a code folder";
      case ItemKind.CodeFile:
        return "a code file";
      case ItemKind.ExternalPackage:
        return "an external package";
      case ItemKind.PackageGroup:
        return "a package group";
      case ItemKind.Region:
        return "a region";
      default:
        return "a component";
    }
  }

  // Throws if the item an end names isn't in the system.
  private void RequireEndExists(LinkEnd end)
  {
    switch (end.Kind)
    {
      case ItemKind.BuildUnit:
        ComponentHolding(end);
        return;
      case ItemKind.System:
        RequireIsThisSystem(end.Id!);
        return;
      case ItemKind.ExternalSystem:
        IndexOfExternalSystem(end.Id!);
        return;
      case ItemKind.Region:
        IndexOfRegion(end.Id!);
        return;
      default:
        throw new DomainRuleException($"A {end.Kind} can't be linked.");
    }
  }

  private void RequireIsThisSystem(ItemId id)
  {
    if (id != Id)
    {
      throw new DomainRuleException($"The open system's ID is \"{Id}\", not \"{id}\".");
    }
  }

  // The ends a link from this source could reach: the other build units in its component, every other
  // region, or every other system.
  private IEnumerable<LinkEnd> CandidateTargetsFor(LinkEnd source)
  {
    if (source.Kind == ItemKind.BuildUnit)
    {
      Component component = ComponentHolding(source);
      return component.BuildUnits
        .Where(buildUnit => buildUnit.Id != source.Id)
        .Select(buildUnit => LinkEnd.ForBuildUnit(component.Id, buildUnit.Id));
    }

    if (source.Kind == ItemKind.Region)
    {
      return regions
        .Where(region => region.Id != source.Id)
        .Select(region => LinkEnd.ForRegion(region.Id));
    }

    return SystemEnds().Where(end => end != source);
  }

  // The open system and every external system, as link ends.
  private IEnumerable<LinkEnd> SystemEnds()
  {
    yield return LinkEnd.ForSystem(Id);
    foreach (ExternalSystem externalSystem in externalSystems)
    {
      yield return LinkEnd.ForExternalSystem(externalSystem.Id);
    }
  }

  // The component the build unit is in. Throws if either one isn't in the system.
  private Component ComponentHolding(LinkEnd buildUnit)
  {
    Component component = components[IndexOfComponent(buildUnit.ComponentId!)];
    IndexOfBuildUnit(component, buildUnit.Id!);
    return component;
  }
}
