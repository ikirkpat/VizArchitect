using VizArchitect.Core.Api;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.CodeSpots;
using VizArchitect.Core.Flows;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Maps a worked-out method flow to what the API returns, labeling each class box with where its
/// type is, and giving each node where its code is.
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
    return new MethodFlowQuery(CodeMapMapper.ToDomain(request.Member), request.Collapsed, request.ShowsPlatformLibraries);
  }

  /// <summary>
  /// The method flow as the API returns it.
  /// </summary>
  /// <param name="tree">The worked-out flow.</param>
  /// <param name="system">The system as shown.</param>
  /// <param name="index">The shown system's code, indexed.</param>
  /// <param name="path">The way down to the member.</param>
  /// <param name="spots">Finds where each node's code is on this machine.</param>
  public static MethodFlowDto ToDto(MethodFlowTree tree, SoftwareSystem system, CodeIndex index, IReadOnlyList<CodeCrumb> path, CodeSpotFinder spots)
  {
    List<FlowClassBoxDto> boxes = tree.ClassBoxes.Select(box => ToDto(box, system, index)).ToList();
    List<CodeCrumbDto> crumbs = path.Select(CodeMapMapper.ToDto).ToList();
    return new MethodFlowDto(ToDto(tree.Root, spots), boxes, crumbs);
  }

  private static FlowNodeDto ToDto(FlowTreeNode node, CodeSpotFinder spots)
  {
    CodeBoxRef? box = node.Box is null ? null : CodeMapMapper.ToRef(node.Box);
    List<FlowBranchDto> branches = node.Branches
      .Select(branch => new FlowBranchDto(branch.Label, branch.Nodes.Select(child => ToDto(child, spots)).ToList()))
      .ToList();
    FlowStepRef? step = node.Step is null ? null : new FlowStepRef(CodeMapMapper.ToRef(node.Step.Member), node.Step.Key);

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
      SpotOf(node, spots),
      null,
      step);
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

  private static FlowClassBoxDto ToDto(FlowClassBox box, SoftwareSystem system, CodeIndex index)
  {
    string label = OwnerLabelOf(system, box.Type.Owner) + LabelSeparator + TypeNameOf(index, box.Type);
    return new FlowClassBoxDto(box.Id, label, CodeMapMapper.ToRef(box.Type), box.CopyKey, null);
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
}
