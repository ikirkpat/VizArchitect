using VizArchitect.CodePort;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// Turns what a language adapter read for one build unit into Core's code nodes and code links:
/// each link gets its pattern and points from its kind, and its far end's owner (this build unit,
/// the build unit holding another project, or a package). Each node keeps where it's written as a
/// path inside the code location.
/// </summary>
internal sealed class ReadMapping
{
  private readonly CodeOwner owner;
  private readonly string codeLocation;
  private readonly IReadOnlyDictionary<string, CodeOwner> projectOwners;
  private readonly RunPackages packages;

  public ReadMapping(
    BuildUnitKey buildUnit,
    string codeLocation,
    IReadOnlyDictionary<string, CodeOwner> projectOwners,
    RunPackages packages)
  {
    owner = CodeOwner.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
    this.codeLocation = codeLocation;
    this.projectOwners = projectOwners;
    this.packages = packages;
  }

  /// <summary>A node the adapter found in a package, as Core's code node. It has no spot.</summary>
  public static CodeNode NodeOf(CodeNodeInfo node)
  {
    return new CodeNode(node.Key, node.Kind, node.KindLabel, node.Name, node.NamespaceParent, node.FolderParent);
  }

  /// <summary>
  /// The build unit's nodes, each with where it's written when that's inside the code location.
  /// </summary>
  public IReadOnlyList<CodeNode> Nodes(IReadOnlyList<CodeNodeInfo> nodes)
  {
    return nodes.Select(BuildUnitNodeOf).ToList();
  }

  private CodeNode BuildUnitNodeOf(CodeNodeInfo node)
  {
    CodeSpot? spot = SpotOf(node.Spot);
    return new CodeNode(node.Key, node.Kind, node.KindLabel, node.Name, node.NamespaceParent, node.FolderParent, spot);
  }

  private CodeSpot? SpotOf(CodeSpotInfo? readSpot)
  {
    if (readSpot is null)
    {
      return null;
    }

    CodePath? file = CodeLocationPaths.Inside(codeLocation, readSpot.FilePath);
    if (file is null)
    {
      return null;
    }

    return new CodeSpot(file, readSpot.Line);
  }

  /// <summary>
  /// The build unit's links, one per pair. A link from a node the adapter didn't report, or to a
  /// project it didn't list, is left out.
  /// </summary>
  public IReadOnlyList<Integration> Links(IReadOnlyList<CodeLinkInfo> links, IReadOnlyList<CodeNodeInfo> nodes)
  {
    Dictionary<CodeKey, CodeNodeKind> kinds = nodes.ToDictionary(node => node.Key, node => node.Kind);
    List<Integration> mapped = new List<Integration>();
    foreach (CodeLinkInfo link in links)
    {
      Integration? integration = LinkOf(link, kinds);
      if (integration is not null && !mapped.Contains(integration))
      {
        mapped.Add(integration);
      }
    }

    return mapped;
  }

  private Integration? LinkOf(CodeLinkInfo link, Dictionary<CodeKey, CodeNodeKind> kinds)
  {
    if (!kinds.TryGetValue(link.SourceKey, out CodeNodeKind sourceKind))
    {
      return null;
    }

    CodeOwner? targetOwner = TargetOwnerOf(link.Target);
    if (targetOwner is null)
    {
      return null;
    }

    LinkEnd source = LinkEnd.ForCode(SoftwareSystem.ItemKindOf(sourceKind), owner, link.SourceKey);
    LinkEnd target = LinkEnd.ForCode(SoftwareSystem.ItemKindOf(link.Target.Kind), targetOwner, link.Target.Key);
    CodePattern pattern = CodePattern.Of(link.Kind);
    return new Integration(source, pattern.SourcePointId, target, pattern.TargetPointId, pattern.PatternId);
  }

  private CodeOwner? TargetOwnerOf(CodeTargetInfo target)
  {
    if (target.PackageKey is not null)
    {
      return CodeOwner.ForPackage(target.PackageKey);
    }

    if (target.ProjectPath is null)
    {
      return owner;
    }

    if (!projectOwners.TryGetValue(target.ProjectPath, out CodeOwner? projectOwner))
    {
      return null;
    }

    if (projectOwner.PackageKey is not null)
    {
      packages.AddTargetIfMissing(projectOwner.PackageKey, target.Key, target.Kind);
    }

    return projectOwner;
  }

  private sealed record CodePattern(ItemId SourcePointId, ItemId TargetPointId, ItemId PatternId)
  {
    public static CodePattern Of(CodeLinkKind kind)
    {
      switch (kind)
      {
        case CodeLinkKind.Inherits:
          return new CodePattern(IntegrationCatalog.DerivedId, IntegrationCatalog.BaseId, IntegrationCatalog.InheritsId);
        case CodeLinkKind.Implements:
          return new CodePattern(IntegrationCatalog.TypePointId, IntegrationCatalog.InterfaceId, IntegrationCatalog.ImplementsId);
        default:
          return new CodePattern(IntegrationCatalog.ReferenceId, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
      }
    }
  }
}
