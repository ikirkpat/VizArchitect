using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Which build units depend on which: per pair of build units, the saved "package reference" link
/// between them and how many code links go from one to the other. External packages and components
/// don't count. Never changes once made; <see cref="WithMove"/> gives the counts after a code
/// item's move, and remembers the counts before it, to tell what the move adds and leaves unused.
/// </summary>
public sealed class BuildUnitDependencies
{
  private readonly IReadOnlyDictionary<BuildUnitPair, int> codeLinkCounts;
  private readonly IReadOnlyDictionary<BuildUnitPair, int> countsBefore;
  private readonly IReadOnlyDictionary<BuildUnitPair, Integration> savedLinks;
  private readonly IReadOnlyDictionary<BuildUnitKey, string> names;

  private BuildUnitDependencies(
    IReadOnlyDictionary<BuildUnitPair, int> codeLinkCounts,
    IReadOnlyDictionary<BuildUnitPair, int> countsBefore,
    IReadOnlyDictionary<BuildUnitPair, Integration> savedLinks,
    IReadOnlyDictionary<BuildUnitKey, string> names)
  {
    this.codeLinkCounts = codeLinkCounts;
    this.countsBefore = countsBefore;
    this.savedLinks = savedLinks;
    this.names = names;
  }

  /// <summary>
  /// The system's build-unit dependencies, worked out in one pass over its links.
  /// </summary>
  public static BuildUnitDependencies Of(SoftwareSystem system)
  {
    Dictionary<BuildUnitPair, int> counts = new Dictionary<BuildUnitPair, int>();
    Dictionary<BuildUnitPair, Integration> saved = new Dictionary<BuildUnitPair, Integration>();
    foreach (Integration link in system.AllLinks())
    {
      if (link.Source.IsCode)
      {
        AddCount(counts, PairOf(link.Source.CodeOwner!, link.Target.CodeOwner), 1);
        continue;
      }

      if (IsSavedReference(link))
      {
        BuildUnitPair pair = new BuildUnitPair(KeyOf(link.Source), KeyOf(link.Target));
        saved[pair] = link;
      }
    }

    Dictionary<BuildUnitKey, string> names = system.Components
      .SelectMany(component => component.BuildUnits)
      .ToDictionary(buildUnit => new BuildUnitKey(buildUnit.ComponentId, buildUnit.Id), buildUnit => buildUnit.Name);

    return new BuildUnitDependencies(counts, counts, saved, names);
  }

  /// <summary>
  /// How many code links go from one build unit to another.
  /// </summary>
  public int CodeLinkCountOf(BuildUnitKey from, BuildUnitKey to)
  {
    BuildUnitPair pair = new BuildUnitPair(from, to);
    return codeLinkCounts.GetValueOrDefault(pair);
  }

  /// <summary>
  /// The saved "package reference" link from one build unit to another, or null when there's none.
  /// </summary>
  public Integration? SavedLinkOf(BuildUnitKey from, BuildUnitKey to)
  {
    BuildUnitPair pair = new BuildUnitPair(from, to);
    return savedLinks.GetValueOrDefault(pair);
  }

  /// <summary>
  /// The build units one build unit depends on, through a saved link or code links.
  /// </summary>
  public IReadOnlyList<BuildUnitKey> DependenciesOf(BuildUnitKey buildUnit)
  {
    Dictionary<BuildUnitKey, List<BuildUnitKey>> next = NextBuildUnits();
    return NextOf(next, buildUnit);
  }

  /// <summary>
  /// A build unit's name, for a reason shown to the user.
  /// </summary>
  public string NameOf(BuildUnitKey buildUnit) => names.GetValueOrDefault(buildUnit, buildUnit.Id.Value);

  /// <summary>
  /// The dependencies after a code item moves to another owner. Each moved link loses its count
  /// between its old ends' build units and gains one between its new ends'. An end that's the moved
  /// item or inside it is in the new owner afterwards.
  /// </summary>
  /// <param name="movedLinks">The code links into or out of the moved item and anything inside it.</param>
  /// <param name="toOwner">The build unit or package it moves to.</param>
  public BuildUnitDependencies WithMove(IEnumerable<CodeMoveLink> movedLinks, CodeOwner toOwner)
  {
    Dictionary<BuildUnitPair, int> counts = new Dictionary<BuildUnitPair, int>(codeLinkCounts);
    foreach (CodeMoveLink moved in movedLinks)
    {
      CodeOwner source = moved.Link.Source.CodeOwner!;
      CodeOwner? target = moved.Link.Target.CodeOwner;
      AddCount(counts, PairOf(source, target), -1);

      CodeOwner newSource = moved.IsSourceInside ? toOwner : source;
      CodeOwner? newTarget = moved.IsTargetInside ? toOwner : target;
      AddCount(counts, PairOf(newSource, newTarget), 1);
    }

    return new BuildUnitDependencies(counts, codeLinkCounts, savedLinks, names);
  }

  /// <summary>
  /// A loop the move made: build units that, through a dependency the move adds, depend on
  /// themselves, as the build units in order from the first back to it. Null when there's none.
  /// A loop the system already had before the move isn't reported.
  /// </summary>
  public IReadOnlyList<BuildUnitKey>? Loop()
  {
    Dictionary<BuildUnitKey, List<BuildUnitKey>> next = NextBuildUnits();
    foreach (BuildUnitPair added in AddedEdges())
    {
      IReadOnlyList<BuildUnitKey>? back = LinkPaths.Find(added.To, added.From, buildUnit => NextOf(next, buildUnit));
      if (back is not null)
      {
        return back.Prepend(added.From).ToList();
      }
    }

    return null;
  }

  /// <summary>
  /// The "package reference" links the move needs: one for each pair of build units its code links
  /// now join that no code joined before and no saved link joins. Each is marked as found in code,
  /// since the code is what needs it, so it may join build units in different components.
  /// </summary>
  public IReadOnlyList<Integration> LinksNeeded()
  {
    return AddedEdges()
      .Where(pair => !savedLinks.ContainsKey(pair))
      .Select(pair => NewReference(pair))
      .ToList();
  }

  /// <summary>
  /// The saved "package reference" links no code uses after the move, that code did use before it.
  /// </summary>
  public IReadOnlyList<Integration> LinksUnused()
  {
    return savedLinks
      .Where(saved => countsBefore.GetValueOrDefault(saved.Key) > 0 && codeLinkCounts.GetValueOrDefault(saved.Key) == 0)
      .Select(saved => saved.Value)
      .ToList();
  }


  // Each build unit's dependencies after the move, through a saved link or code links.
  private Dictionary<BuildUnitKey, List<BuildUnitKey>> NextBuildUnits()
  {
    return EdgesAfter()
      .GroupBy(pair => pair.From)
      .ToDictionary(group => group.Key, group => group.Select(pair => pair.To).Distinct().ToList());
  }

  private static IReadOnlyList<BuildUnitKey> NextOf(Dictionary<BuildUnitKey, List<BuildUnitKey>> next, BuildUnitKey buildUnit)
  {
    if (next.TryGetValue(buildUnit, out List<BuildUnitKey>? dependencies))
    {
      return dependencies;
    }

    return Array.Empty<BuildUnitKey>();
  }

  // The pairs of build units one depends on the other through after the move.
  private IEnumerable<BuildUnitPair> EdgesAfter()
  {
    IEnumerable<BuildUnitPair> byCode = codeLinkCounts.Where(count => count.Value > 0).Select(count => count.Key);
    return byCode.Union(savedLinks.Keys);
  }

  // The pairs code joins after the move and didn't before.
  private IEnumerable<BuildUnitPair> AddedEdges()
  {
    return codeLinkCounts
      .Where(count => count.Value > 0 && countsBefore.GetValueOrDefault(count.Key) == 0)
      .Select(count => count.Key);
  }

  private static Integration NewReference(BuildUnitPair pair)
  {
    LinkEnd source = LinkEnd.ForBuildUnit(pair.From.ComponentId, pair.From.Id);
    LinkEnd target = LinkEnd.ForBuildUnit(pair.To.ComponentId, pair.To.Id);

    return new Integration(
      source,
      IntegrationCatalog.SourceReferenceId,
      target,
      IntegrationCatalog.SourceCodeId,
      IntegrationCatalog.PackageReferenceId,
      true);
  }

  // A pair counts only when both ends are build units, and different ones.
  private static void AddCount(Dictionary<BuildUnitPair, int> counts, BuildUnitPair? pair, int change)
  {
    if (pair is null)
    {
      return;
    }

    counts[pair] = counts.GetValueOrDefault(pair) + change;
  }

  private static BuildUnitPair? PairOf(CodeOwner source, CodeOwner? target)
  {
    if (!source.IsBuildUnit || target is null || !target.IsBuildUnit || source == target)
    {
      return null;
    }

    BuildUnitKey from = new BuildUnitKey(source.ComponentId!, source.BuildUnitId!);
    BuildUnitKey to = new BuildUnitKey(target.ComponentId!, target.BuildUnitId!);
    return new BuildUnitPair(from, to);
  }

  private static bool IsSavedReference(Integration link)
  {
    bool isBetweenBuildUnits = link.Source.Kind == ItemKind.BuildUnit && link.Target.Kind == ItemKind.BuildUnit;
    return isBetweenBuildUnits && link.PatternId == IntegrationCatalog.PackageReferenceId;
  }

  private static BuildUnitKey KeyOf(LinkEnd end) => new BuildUnitKey(end.ComponentId!, end.Id!);

  // One build unit depending on another.
  private sealed record BuildUnitPair(BuildUnitKey From, BuildUnitKey To);
}
