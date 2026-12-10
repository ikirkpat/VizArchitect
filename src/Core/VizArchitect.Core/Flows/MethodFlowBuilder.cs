using System.Globalization;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Flows;

/// <summary>
/// Works out a member's method flow for drawing: the member at the top, fanning out to its steps in
/// the order they're written.
/// </summary>
public sealed class MethodFlowBuilder
{
  /// <summary>Why a method flow is refused for a member that isn't in the system.</summary>
  public const string NoSuchMemberReason = "There's no such member.";

  /// <summary>Why a method flow is refused for a build unit last read before flows were.</summary>
  public const string NotRefreshedReason = "Refresh this build unit to see its method flows.";

  /// <summary>Why a method flow is refused for a member without code of its own.</summary>
  public const string NoFlowReason = "This member has no method flow: only methods, properties with code and operators have one.";

  private const string RootPath = "0";
  private const string PathSeparator = ".";

  private static readonly IReadOnlyList<FlowBranch> NoBranches = Array.Empty<FlowBranch>();
  private static readonly IReadOnlyList<FlowTreeBranch> NoTreeBranches = Array.Empty<FlowTreeBranch>();

  private readonly CodeIndex index;
  private readonly MethodFlowQuery query;
  private readonly ImplementationFinder implementationFinder;
  private readonly Dictionary<CodeBoxKey, string> onPath = new Dictionary<CodeBoxKey, string>();
  private readonly HashSet<string> collapsed;
  private readonly HashSet<string> opened;
  private readonly ClassBoxRuns runs;

  private MethodFlowBuilder(CodeIndex index, MethodFlowQuery query)
  {
    this.index = index;
    this.query = query;
    implementationFinder = new ImplementationFinder(index);
    collapsed = query.Collapsed.ToHashSet(StringComparer.Ordinal);
    opened = query.Opened.ToHashSet(StringComparer.Ordinal);
    runs = new ClassBoxRuns(index, index.TypeHolding(query.Member));
  }

  /// <summary>
  /// The method flow of the member the query names.
  /// </summary>
  /// <param name="system">The system as shown.</param>
  /// <param name="index">The system's code, indexed.</param>
  /// <param name="query">What's asked for.</param>
  /// <exception cref="DomainRuleException">
  /// There's no such member, or it has no flow: then, when its build unit was last read before
  /// flows were, the reason asks to refresh it. A member with its own flow (one a plan moved in)
  /// shows it either way.
  /// </exception>
  public static MethodFlowTree Build(SoftwareSystem system, CodeIndex index, MethodFlowQuery query)
  {
    CodeBoxKey member = query.Member;
    CodeNode? node = member.Key is null ? null : index.NodeOf(member.Owner, member.Key);
    if (node is null)
    {
      throw new DomainRuleException(NoSuchMemberReason);
    }

    if (node.Flow is null)
    {
      bool isNotRefreshed = member.Owner.IsBuildUnit && !HasFlows(system, member.Owner);
      throw new DomainRuleException(isNotRefreshed ? NotRefreshedReason : NoFlowReason);
    }

    MethodFlowBuilder builder = new MethodFlowBuilder(index, query);
    return builder.Build(node, node.Flow);
  }

  // Whether the build unit's code was read since flows were.
  private static bool HasFlows(SoftwareSystem system, CodeOwner owner)
  {
    BuildUnit? buildUnit = system.Components
      .Where(component => component.Id == owner.ComponentId)
      .SelectMany(component => component.BuildUnits)
      .FirstOrDefault(candidate => candidate.Id == owner.BuildUnitId);

    return buildUnit?.Code?.HasFlows == true;
  }

  private MethodFlowTree Build(CodeNode node, MethodFlow flow)
  {
    CodeBoxKey member = query.Member;
    FlowTreeNode root = new FlowTreeNode(
      RootPath,
      FlowCopyKeys.OfMember(member),
      FlowNodeKind.Method,
      node.Name,
      null,
      member,
      NoTreeBranches,
      null,
      node.Spot?.Line ?? 0);

    if (collapsed.Contains(RootPath))
    {
      return new MethodFlowTree(Closed(root, HasShownSteps(flow.Steps)), runs.Boxes);
    }

    IReadOnlyList<FlowTreeNode> steps = ExpandedNodesOf(member, flow, RootPath);
    FlowTreeBranch body = new FlowTreeBranch(null, steps);
    return new MethodFlowTree(Finished(root with { Branches = new[] { body } }), runs.Boxes);
  }

  // The nodes for one list of a member's steps, on one branch of the node at the parent path.
  // A step keeps the path its place in the code gives it, even when steps before it are left out,
  // so what's collapsed stays put when platform libraries are shown or hidden.
  private List<FlowTreeNode> NodesOf(IReadOnlyList<FlowStep> steps, CodeBoxKey member, string parentPath, int branch)
  {
    List<FlowTreeNode> nodes = new List<FlowTreeNode>(steps.Count);
    for (int index = 0; index < steps.Count; index++)
    {
      if (IsLeftOut(steps[index]))
      {
        continue;
      }

      string path = ChildPath(parentPath, branch, index);
      nodes.Add(Finished(NodeOf(steps[index], member, path)));
    }

    return runs.Group(nodes).ToList();
  }

  // A use of the platform's own libraries is left out unless they're shown.
  private bool IsLeftOut(FlowStep step)
  {
    return step.Kind == FlowNodeKind.MemberUse
      && !query.ShowsPlatformLibraries
      && index.IsPlatform(step.Uses!.CodeOwner!);
  }

  // An open node as drawn: whether it has anything below it. A closed node already says so.
  private static FlowTreeNode Finished(FlowTreeNode node)
  {
    if (node.IsCollapsed)
    {
      return node;
    }

    bool hasChildren = node.Branches.Any(branch => branch.Nodes.Count > 0);
    return node with { CanCollapse = hasChildren };
  }

  // A used member's node is a member use step only when it stands for a step of the code.
  private static FlowNodeKind? MemberUseKindOf(FlowStepKey? stepKey)
  {
    return stepKey is null ? null : FlowNodeKind.MemberUse;
  }

  // A node the screen collapsed, with nothing built below it. It's only marked collapsed when it
  // had something below it to hide.
  private static FlowTreeNode Closed(FlowTreeNode node, bool hasChildren)
  {
    return node with { Branches = NoTreeBranches, IsCollapsed = hasChildren, CanCollapse = hasChildren };
  }

  // Whether a used member's own flow is open: a used member below the top starts closed.
  private bool IsOwnFlowOpen(string path)
  {
    return query.OpensUsedMembers || opened.Contains(path);
  }

  // Whether any of these steps would be drawn, without building them.
  private bool HasShownSteps(IReadOnlyList<FlowStep> steps)
  {
    return steps.Any(step => !IsLeftOut(step));
  }

  private bool HasShownSteps(IReadOnlyList<FlowBranch> branches)
  {
    return branches.Any(branch => HasShownSteps(branch.Steps));
  }

  private FlowTreeNode NodeOf(FlowStep step, CodeBoxKey member, string path)
  {
    FlowStepKey stepKey = new FlowStepKey(member, step.Key);
    if (step.Kind == FlowNodeKind.MemberUse)
    {
      return UseNodeOf(step, stepKey, path);
    }

    string name = step.Name ?? step.Text ?? string.Empty;
    FlowTreeNode node = new FlowTreeNode(path, FlowCopyKeys.OfStep(stepKey), step.Kind, name, step.Text, null, NoTreeBranches, stepKey, step.Line)
    {
      StepKind = step.Kind,
    };
    if (collapsed.Contains(path))
    {
      return Closed(node, HasShownSteps(step.Branches));
    }

    List<FlowTreeBranch> branches = BranchesOf(step.Branches, member, path, 0);
    return node with { Branches = branches };
  }

  // A member use: a decision over the members it could end up in when its member is implemented or
  // overridden elsewhere, otherwise the member itself.
  private FlowTreeNode UseNodeOf(FlowStep step, FlowStepKey stepKey, string path)
  {
    CodeBoxKey used = new CodeBoxKey(step.Uses!.CodeOwner!, step.Uses.CodeKey!);
    IReadOnlyList<CodeBoxKey> implementations = onPath.ContainsKey(used)
      ? Array.Empty<CodeBoxKey>()
      : implementationFinder.ImplementationsOf(used);

    if (implementations.Count > 0)
    {
      return ImplementationsNodeOf(step, stepKey, used, implementations, path);
    }

    return MemberNodeOf(used, path, stepKey, step.Line, step.Branches);
  }

  // A decision with a branch per member the use could end up in, each labeled with its type: the
  // used member itself first when it has code of its own, then each implementation.
  private FlowTreeNode ImplementationsNodeOf(
    FlowStep step,
    FlowStepKey stepKey,
    CodeBoxKey used,
    IReadOnlyList<CodeBoxKey> implementations,
    string path)
  {
    FlowTreeNode node = new FlowTreeNode(path, FlowCopyKeys.OfMember(used), FlowNodeKind.Decision, NameOf(used), null, used, NoTreeBranches, stepKey, step.Line)
    {
      StepKind = FlowNodeKind.MemberUse,
    };
    if (collapsed.Contains(path))
    {
      return Closed(node, true);
    }

    List<CodeBoxKey> candidates = new List<CodeBoxKey>();
    if (OwnedFlowOf(used) is not null)
    {
      candidates.Add(used);
    }

    candidates.AddRange(implementations);
    List<FlowTreeBranch> branches = new List<FlowTreeBranch>(candidates.Count);
    for (int branch = 0; branch < candidates.Count; branch++)
    {
      FlowTreeNode candidate = Finished(MemberNodeOf(candidates[branch], ChildPath(path, branch, 0), null, step.Line, NoBranches));
      branches.Add(new FlowTreeBranch(TypeNameOf(candidates[branch]), runs.Group(new[] { candidate })));
    }

    branches.AddRange(BranchesOf(step.Branches, stepKey.Member, path, branches.Count));
    return node with { Branches = branches };
  }

  // A member: an arrow back when it's already further up this path; otherwise its own flow
  // under it when it's one of the system's members with a flow, or a leaf. Its own flow starts
  // closed until it's opened. Inner functions passed to it follow as its other branches, keeping
  // their place whether its own flow is open or not.
  private FlowTreeNode MemberNodeOf(CodeBoxKey used, string path, FlowStepKey? stepKey, int line, IReadOnlyList<FlowBranch> passed)
  {
    string copyKey = FlowCopyKeys.OfMember(used);
    CodeBoxKey declaring = stepKey?.Member ?? used;
    if (onPath.TryGetValue(used, out string? earlierPath))
    {
      FlowTreeNode arrowBack = new FlowTreeNode(path, copyKey, FlowNodeKind.ArrowBack, NameOf(used), null, used, NoTreeBranches, stepKey, line)
      {
        LoopsBackTo = earlierPath,
        StepKind = MemberUseKindOf(stepKey),
      };

      if (collapsed.Contains(path))
      {
        return Closed(arrowBack, HasShownSteps(passed));
      }

      return arrowBack with { Branches = BranchesOf(passed, declaring, path, 0) };
    }

    MethodFlow? usedFlow = OwnedFlowOf(used);
    FlowTreeNode node = new FlowTreeNode(path, copyKey, FlowNodeKind.MemberUse, NameOf(used), null, used, NoTreeBranches, stepKey, line)
    {
      StepKind = MemberUseKindOf(stepKey),
    };
    bool hasOwnSteps = usedFlow is not null && HasShownSteps(usedFlow.Steps);
    if (collapsed.Contains(path))
    {
      return Closed(node, hasOwnSteps || HasShownSteps(passed));
    }

    bool isOwnFlowShut = hasOwnSteps && !IsOwnFlowOpen(path);
    int firstPassedBranch = usedFlow is null ? 0 : 1;
    List<FlowTreeBranch> branches = new List<FlowTreeBranch>();
    if (usedFlow is not null && !isOwnFlowShut)
    {
      branches.Add(new FlowTreeBranch(null, ExpandedNodesOf(used, usedFlow, path)));
    }

    branches.AddRange(BranchesOf(passed, declaring, path, firstPassedBranch));
    if (isOwnFlowShut)
    {
      return node with { Branches = branches, IsCollapsed = true, CanCollapse = true };
    }

    return node with { Branches = branches };
  }

  // The name of the type holding a member, for a branch label.
  private string? TypeNameOf(CodeBoxKey member)
  {
    CodeBoxKey? type = index.TypeHolding(member);
    return type is null ? null : index.NodeOf(type.Owner, type.Key!)?.Name;
  }

  // A member's steps, under the node at this path, with the member on the path while they're made.
  private List<FlowTreeNode> ExpandedNodesOf(CodeBoxKey member, MethodFlow flow, string path)
  {
    onPath[member] = path;
    try
    {
      return NodesOf(flow.Steps, member, path, 0);
    }
    finally
    {
      onPath.Remove(member);
    }
  }

  // The flow of a build unit's member; null for a package's member, or a member with no flow.
  private MethodFlow? OwnedFlowOf(CodeBoxKey member)
  {
    if (!member.Owner.IsBuildUnit)
    {
      return null;
    }

    return index.NodeOf(member.Owner, member.Key!)?.Flow;
  }

  private List<FlowTreeBranch> BranchesOf(IReadOnlyList<FlowBranch> branches, CodeBoxKey member, string path, int firstBranch)
  {
    List<FlowTreeBranch> mapped = new List<FlowTreeBranch>(branches.Count);
    for (int branch = 0; branch < branches.Count; branch++)
    {
      List<FlowTreeNode> nodes = NodesOf(branches[branch].Steps, member, path, firstBranch + branch);
      mapped.Add(new FlowTreeBranch(branches[branch].Label, nodes));
    }

    return mapped;
  }

  // A used member's name, or its key when the member isn't found.
  private string NameOf(CodeBoxKey member)
  {
    CodeNode? node = index.NodeOf(member.Owner, member.Key!);
    return node?.Name ?? member.Key!.Value;
  }

  private static string ChildPath(string parentPath, int branch, int index)
  {
    return parentPath
      + PathSeparator + branch.ToString(CultureInfo.InvariantCulture)
      + PathSeparator + index.ToString(CultureInfo.InvariantCulture);
  }
}
