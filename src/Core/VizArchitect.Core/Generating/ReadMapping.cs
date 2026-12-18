using VizArchitect.CodePort;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// Turns what a language adapter read for one build unit into Core's code nodes and code links:
/// each link gets its pattern and points from its kind, and its far end's owner (this build unit,
/// the build unit holding another project, or a package). Each node keeps where it's written as a
/// path inside the code location, each member its details, and each member with code its method
/// flow.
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
    return new CodeNode(node.Key, node.Kind, node.KindLabel, node.Name, node.NamespaceParent, node.FolderParent, details: node.Details);
  }

  /// <summary>
  /// The build unit's nodes, each with where it's written when that's inside the code location, and
  /// each member with its flow when one was read.
  /// </summary>
  public IReadOnlyList<CodeNode> Nodes(IReadOnlyList<CodeNodeInfo> nodes, IReadOnlyList<CodeFlowInfo>? flows)
  {
    Dictionary<CodeKey, CodeFlowInfo> flowsByMember = new Dictionary<CodeKey, CodeFlowInfo>();
    foreach (CodeFlowInfo flow in flows ?? Array.Empty<CodeFlowInfo>())
    {
      flowsByMember.TryAdd(flow.Member, flow);
    }

    return nodes.Select(node => BuildUnitNodeOf(node, flowsByMember.GetValueOrDefault(node.Key))).ToList();
  }

  private CodeNode BuildUnitNodeOf(CodeNodeInfo node, CodeFlowInfo? flow)
  {
    CodeSpot? spot = SpotOf(node.Spot);
    MethodFlow? methodFlow = flow is null ? null : new MethodFlow(StepsOf(flow.Steps));
    return new CodeNode(node.Key, node.Kind, node.KindLabel, node.Name, node.NamespaceParent, node.FolderParent, spot, details: node.Details, flow: methodFlow);
  }

  private IReadOnlyList<FlowStep> StepsOf(IReadOnlyList<CodeStepInfo> steps)
  {
    List<FlowStep> mapped = new List<FlowStep>(steps.Count);
    foreach (CodeStepInfo step in steps)
    {
      FlowStep? flowStep = StepOf(step);
      if (flowStep is not null)
      {
        mapped.Add(flowStep);
      }
    }

    return mapped;
  }

  // A step as Core's flow step. A member use whose member can't be placed (a project the adapter
  // didn't list) is left out, as its link would be.
  private FlowStep? StepOf(CodeStepInfo step)
  {
    LinkEnd? uses = null;
    if (step.Target is not null)
    {
      uses = TargetEndOf(step.Target);
      if (uses is null)
      {
        return null;
      }
    }

    List<FlowBranch> branches = step.Branches
      .Select(branch => new FlowBranch(branch.Label, StepsOf(branch.Steps)))
      .ToList();

    return new FlowStep(step.Key, step.Kind, uses, step.Text, step.Name, step.Line, branches);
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
    HashSet<Integration> seen = new HashSet<Integration>();
    foreach (CodeLinkInfo link in links)
    {
      Integration? integration = LinkOf(link, kinds);
      if (integration is not null && seen.Add(integration))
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

    LinkEnd? target = TargetEndOf(link.Target);
    if (target is null)
    {
      return null;
    }

    LinkEnd source = LinkEnd.ForCode(SoftwareSystem.ItemKindOf(sourceKind), owner, link.SourceKey);
    CodePattern pattern = CodePattern.Of(link.Kind);
    return new Integration(source, pattern.SourcePointId, target, pattern.TargetPointId, pattern.PatternId);
  }

  // The far end of a link or a member use, or null when its project isn't known.
  private LinkEnd? TargetEndOf(CodeTargetInfo target)
  {
    CodeOwner? targetOwner = TargetOwnerOf(target);
    if (targetOwner is null)
    {
      return null;
    }

    return LinkEnd.ForCode(SoftwareSystem.ItemKindOf(target.Kind), targetOwner, target.Key);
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
