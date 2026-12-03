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
  private const string RootPath = "0";
  private const string PathSeparator = ".";

  private static readonly IReadOnlyList<FlowBranch> NoBranches = Array.Empty<FlowBranch>();

  private readonly CodeIndex index;
  private readonly MethodFlowQuery query;
  private readonly ImplementationFinder implementationFinder;
  private readonly Dictionary<CodeBoxKey, string> onPath = new Dictionary<CodeBoxKey, string>();

  private MethodFlowBuilder(CodeIndex index, MethodFlowQuery query)
  {
    this.index = index;
    this.query = query;
    implementationFinder = new ImplementationFinder(index);
  }

  /// <summary>
  /// The method flow of the member the query names.
  /// </summary>
  /// <param name="system">The system as shown.</param>
  /// <param name="index">The system's code, indexed.</param>
  /// <param name="query">What's asked for.</param>
  public static MethodFlowTree Build(SoftwareSystem system, CodeIndex index, MethodFlowQuery query)
  {
    MethodFlowBuilder builder = new MethodFlowBuilder(index, query);
    return builder.Build();
  }

  private MethodFlowTree Build()
  {
    CodeBoxKey member = query.Member;
    CodeNode node = index.NodeOf(member.Owner, member.Key!)!;
    IReadOnlyList<FlowTreeNode> steps = ExpandedNodesOf(member, node.Flow!, RootPath);
    FlowTreeBranch body = new FlowTreeBranch(null, steps);
    FlowTreeNode root = new FlowTreeNode(
      RootPath,
      FlowCopyKeys.OfMember(member),
      FlowNodeKind.Method,
      node.Name,
      null,
      member,
      new[] { body },
      null,
      node.Spot?.Line ?? 0);

    return new MethodFlowTree(root, Array.Empty<FlowClassBox>());
  }

  // The nodes for one list of a member's steps, on one branch of the node at the parent path.
  private List<FlowTreeNode> NodesOf(IReadOnlyList<FlowStep> steps, CodeBoxKey member, string parentPath, int branch)
  {
    List<FlowTreeNode> nodes = new List<FlowTreeNode>(steps.Count);
    for (int index = 0; index < steps.Count; index++)
    {
      string path = ChildPath(parentPath, branch, index);
      nodes.Add(NodeOf(steps[index], member, path));
    }

    return nodes;
  }

  private FlowTreeNode NodeOf(FlowStep step, CodeBoxKey member, string path)
  {
    FlowStepKey stepKey = new FlowStepKey(member, step.Key);
    if (step.Kind == FlowNodeKind.MemberUse)
    {
      return UseNodeOf(step, stepKey, path);
    }

    List<FlowTreeBranch> branches = BranchesOf(step.Branches, member, path, 0);
    string name = step.Name ?? step.Text ?? string.Empty;
    return new FlowTreeNode(path, FlowCopyKeys.OfStep(stepKey), step.Kind, name, step.Text, null, branches, stepKey, step.Line);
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
    List<CodeBoxKey> candidates = new List<CodeBoxKey>();
    if (OwnedFlowOf(used) is not null)
    {
      candidates.Add(used);
    }

    candidates.AddRange(implementations);
    List<FlowTreeBranch> branches = new List<FlowTreeBranch>(candidates.Count);
    for (int branch = 0; branch < candidates.Count; branch++)
    {
      FlowTreeNode node = MemberNodeOf(candidates[branch], ChildPath(path, branch, 0), null, step.Line, NoBranches);
      branches.Add(new FlowTreeBranch(TypeNameOf(candidates[branch]), new[] { node }));
    }

    branches.AddRange(BranchesOf(step.Branches, stepKey.Member, path, branches.Count));
    return new FlowTreeNode(path, FlowCopyKeys.OfMember(used), FlowNodeKind.Decision, NameOf(used), null, used, branches, stepKey, step.Line);
  }

  // A member: an arrow back when it's already further up this path; otherwise its own flow
  // expanded under it when it's one of the system's members with a flow, or a leaf. Inner
  // functions passed to it follow as its other branches.
  private FlowTreeNode MemberNodeOf(CodeBoxKey used, string path, FlowStepKey? stepKey, int line, IReadOnlyList<FlowBranch> passed)
  {
    string copyKey = FlowCopyKeys.OfMember(used);
    CodeBoxKey declaring = stepKey?.Member ?? used;
    if (onPath.TryGetValue(used, out string? earlierPath))
    {
      List<FlowTreeBranch> passedOnly = BranchesOf(passed, declaring, path, 0);
      return new FlowTreeNode(path, copyKey, FlowNodeKind.ArrowBack, NameOf(used), null, used, passedOnly, stepKey, line)
      {
        LoopsBackTo = earlierPath,
      };
    }

    List<FlowTreeBranch> branches = new List<FlowTreeBranch>();
    MethodFlow? usedFlow = OwnedFlowOf(used);
    if (usedFlow is not null)
    {
      branches.Add(new FlowTreeBranch(null, ExpandedNodesOf(used, usedFlow, path)));
    }

    branches.AddRange(BranchesOf(passed, declaring, path, branches.Count));
    return new FlowTreeNode(path, copyKey, FlowNodeKind.MemberUse, NameOf(used), null, used, branches, stepKey, line);
  }

  // The name of the type holding a member, for a branch label.
  private string? TypeNameOf(CodeBoxKey member)
  {
    CodeNode? node = index.NodeOf(member.Owner, member.Key!);
    if (node?.NamespaceParent is null)
    {
      return null;
    }

    return index.NodeOf(member.Owner, node.NamespaceParent)?.Name;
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
