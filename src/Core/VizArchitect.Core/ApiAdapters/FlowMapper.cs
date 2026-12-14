using VizArchitect.Core.Api;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.CodeSpots;
using VizArchitect.Core.Flows;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Maps a worked-out method flow to what the API returns, labeling each class box with where its
/// type is, and giving each node where its code is and, under a plan, its plan status.
/// </summary>
public static class FlowMapper
{
  /// <summary>Between the build unit or package and the type in a class box's label.</summary>
  public const string LabelSeparator = " › ";

  private const string NamespaceSeparator = ".";
  private const string VersionSeparator = " ";

  /// <summary>Turns a method flow query from the API into the domain's.</summary>
  public static MethodFlowQuery ToQuery(MethodFlowRequest request)
  {
    return new MethodFlowQuery(
      CodeMapMapper.ToDomain(request.Member),
      request.Collapsed,
      request.Opened,
      request.OpensUsedMembers,
      request.ShowsPlatformLibraries);
  }

  /// <summary>
  /// The method flow as the API returns it.
  /// </summary>
  /// <param name="tree">The worked-out flow.</param>
  /// <param name="system">The system as shown.</param>
  /// <param name="index">The shown system's code, indexed.</param>
  /// <param name="path">The way down to the member.</param>
  /// <param name="spots">Finds where each node's code is on this machine.</param>
  /// <param name="planned">The open plan's system as planned, or null with no plan open.</param>
  /// <param name="focus">Which nodes Diffs Only hides under the open plan; null with no plan open.</param>
  /// <param name="isDiffsOnly">Whether to leave out the nodes <paramref name="focus"/> hides, and the class boxes left with no node.</param>
  public static MethodFlowDto ToDto(
    MethodFlowTree tree,
    SoftwareSystem system,
    CodeIndex index,
    IReadOnlyList<CodeCrumb> path,
    CodeSpotFinder spots,
    Planning.PlannedSystem? planned = null,
    Planning.DiffFocusResult<string>? focus = null,
    bool isDiffsOnly = false)
  {
    FlowMarks marks = new FlowMarks(spots, planned, focus, isDiffsOnly);
    FlowNodeDto root = ToDto(tree.Root, marks);
    IEnumerable<FlowClassBox> shownBoxes = tree.ClassBoxes;
    if (marks.LeavesOut)
    {
      HashSet<string> usedBoxIds = AllNodes(root).Select(node => node.ClassBoxId).OfType<string>().ToHashSet();
      shownBoxes = shownBoxes.Where(box => usedBoxIds.Contains(box.Id));
    }

    List<FlowClassBoxDto> boxes = shownBoxes.Select(box => ToDto(box, system, index, planned)).ToList();
    List<CodeCrumbDto> crumbs = path.Select(CodeMapMapper.ToDto).ToList();
    return new MethodFlowDto(root, boxes, crumbs);
  }

  /// <summary>
  /// A flow node's plan status under the open plan, as <see cref="Planning.DiffFocus.ForFlow"/> reads it.
  /// </summary>
  public static Planning.PlanStatusSet StatusOf(Planning.PlannedSystem planned, FlowTreeNode node)
  {
    return planned.StatusOf(PlanItemOf(node));
  }

  private static FlowNodeDto ToDto(FlowTreeNode node, FlowMarks marks)
  {
    CodeBoxRef? box = node.Box is null ? null : CodeMapMapper.ToRef(node.Box);
    List<FlowBranchDto> branches = node.Branches
      .Select(branch => new FlowBranchDto(branch.Label, ShownNodes(branch, marks).Select(child => ToDto(child, marks)).ToList()))
      .ToList();
    FlowStepRef? step = node.Step is null ? null : new FlowStepRef(CodeMapMapper.ToRef(node.Step.Member), node.Step.Key);
    PlanStatusDto? status = marks.Planned is null ? null : PlanMapper.StatusOf(marks.Planned, PlanItemOf(node));
    bool isOutsideDiffs = marks.Focus?.IsOutside(node.Path) == true;
    bool isOutsidePrimaryDiffs = marks.Focus?.IsOutsidePrimary(node.Path) == true;
    bool hasLeftOutNeighbors = marks.LeavesOut && marks.Focus!.HasLeftOutNeighbors(node.Path);

    return new FlowNodeDto(
      node.Path,
      node.CopyKey,
      node.Kind,
      node.Name,
      node.Text,
      box,
      node.ClassBoxId,
      branches,
      node.LoopsBackTo,
      node.IsCollapsed,
      node.CanCollapse,
      SpotOf(node, marks.Spots),
      status,
      step,
      node.StepKind,
      isOutsideDiffs,
      hasLeftOutNeighbors,
      isOutsidePrimaryDiffs);
  }

  // A branch's nodes, without the ones Diffs Only leaves out.
  private static IEnumerable<FlowTreeNode> ShownNodes(FlowTreeBranch branch, FlowMarks marks)
  {
    if (!marks.LeavesOut)
    {
      return branch.Nodes;
    }

    return branch.Nodes.Where(child => !marks.Focus!.IsOutside(child.Path));
  }

  private static IEnumerable<FlowNodeDto> AllNodes(FlowNodeDto node)
  {
    yield return node;
    foreach (FlowNodeDto child in node.Branches.SelectMany(branch => branch.Nodes))
    {
      foreach (FlowNodeDto below in AllNodes(child))
      {
        yield return below;
      }
    }
  }

  // A step is its own plan item; the member a flow starts at is a member.
  private static Planning.PlanItemRef PlanItemOf(FlowTreeNode node)
  {
    if (node.Step is FlowStepKey step)
    {
      return Planning.PlanItemRef.ForFlowStep(step.Member.Owner, step.Member.Key!, step.Key);
    }

    return Planning.PlanItemRef.ForCode(ItemKind.Member, node.Box!.Owner, node.Box.Key!);
  }

  // A node standing for a member opens at the member's declaration; any other step at its own
  // line in its member's file. A step with no line yet, such as a planned one, has no spot.
  private static CodeSpotDto? SpotOf(FlowTreeNode node, CodeSpotFinder spots)
  {
    if (node.Box is not null)
    {
      return spots.SpotOf(CodeMapMapper.ToRef(node.Box));
    }

    if (node.Step is null || node.Line <= 0)
    {
      return null;
    }

    return spots.SpotOfStep(CodeMapMapper.ToRef(node.Step.Member), node.Line);
  }

  private static FlowClassBoxDto ToDto(FlowClassBox box, SoftwareSystem system, CodeIndex index, Planning.PlannedSystem? planned)
  {
    string label = OwnerLabelOf(system, box.Type.Owner) + LabelSeparator + TypeNameOf(index, box.Type);
    PlanStatusDto? status = planned is null ? null : PlanMapper.StatusOf(planned, Planning.PlanItemRef.ForCode(ItemKind.Type, box.Type.Owner, box.Type.Key!));
    return new FlowClassBoxDto(box.Id, label, CodeMapMapper.ToRef(box.Type), box.CopyKey, status);
  }

  // The build unit's name, or the package's name and version.
  private static string OwnerLabelOf(SoftwareSystem system, CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return CodePaths.OwnerNameOf(system, owner);
    }

    ExternalPackage package = CodePaths.PackageOf(system, owner);
    return package.Name + VersionSeparator + package.Version;
  }

  // The type's name after each namespace and type holding it, such as "Shop.Sales.Store".
  private static string TypeNameOf(CodeIndex index, CodeBoxKey type)
  {
    IEnumerable<CodeKey> keys = index.AncestorsOf(type.Owner, type.Key!, CodeGrouping.Namespace).Append(type.Key!);
    IEnumerable<string> names = keys.Select(key => index.NodeOf(type.Owner, key)?.Name ?? key.Value);
    return string.Join(NamespaceSeparator, names);
  }

  // What every node of one flow is mapped with.
  private sealed record FlowMarks(
    CodeSpotFinder Spots,
    Planning.PlannedSystem? Planned,
    Planning.DiffFocusResult<string>? Focus,
    bool IsDiffsOnly)
  {
    public bool LeavesOut => Focus is not null && IsDiffsOnly;
  }
}
