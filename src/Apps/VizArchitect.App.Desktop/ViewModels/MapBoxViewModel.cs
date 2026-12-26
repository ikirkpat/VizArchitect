using System.Globalization;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One box on the map, on any level: a system in the world view, a component on the System level,
/// a build unit on a component's level, or a build unit, package or code node on a code level.
/// </summary>
public sealed class MapBoxViewModel
{
  private const string BuildUnitKeyPrefix = "unit:";
  private const string PackageKeyPrefix = "package:";
  private const string ComponentKeyPrefix = "component:";
  private const string PackageGroupKeyPrefix = "package-group:";
  private const string RegionKeyPrefix = "region:";
  private const string ExternalSystemKeyPrefix = "external-system:";
  private const string SystemKeyPrefix = "system:";
  private const string NodeKeySeparator = "#";

  /// <summary>
  /// Creates the box for an item.
  /// </summary>
  /// <param name="id">The item's ID.</param>
  /// <param name="name">The name shown in the box.</param>
  /// <param name="previousKey">The box's key before the item's ID just changed, if it did.</param>
  /// <param name="ownership">Who owns the item; the open system unless it's an external system.</param>
  /// <param name="status">For a build unit, what its box says about its code; otherwise null.</param>
  /// <param name="planStatus">The item's statuses under the open plan; null with no plan open.</param>
  /// <param name="diffMarks">Whether Show Only Diffs hides the item under the open plan, for each Primarily Nodes and Show Removed setting.</param>
  public MapBoxViewModel(
    ItemId id,
    string name,
    string? previousKey = null,
    BoxOwnership ownership = BoxOwnership.Owned,
    BoxStatus? status = null,
    PlanStatusDto? planStatus = null,
    DiffMarksDto diffMarks = default)
  {
    PlanStatus = planStatus;
    DiffMarks = diffMarks;
    Id = id;
    Key = id.Value;
    Name = name;
    PreviousKey = previousKey;
    Ownership = ownership;
    Status = status;
    Distance = DistanceOf(ownership);
    LayoutGroupKey = ownership.ToString();
  }

  private MapBoxViewModel(
    CodeBoxDto box,
    ItemId? id,
    string key,
    string name,
    string? previousKey,
    string? kindLabel,
    BoxStatus? status,
    PlanStatusDto? planStatus,
    IReadOnlyList<MapBoxViewModel> children)
  {
    PlanStatus = planStatus;
    Status = status;
    Id = id;
    Key = key;
    PreviousKey = previousKey;
    Name = name;
    Node = box.Ref;
    KindLabel = kindLabel;
    CodeKind = box.Kind;
    Description = box.Description;
    Details = box.Details;
    Shape = ShapeOf(box.Kind);
    CanExpand = box.CanExpand;
    IsExpanded = box.IsExpanded;
    Children = children;
    Ownership = OwnershipOf(box.Ownership);
    BaseTypesText = BaseTypesTextOf(box.BaseTypes);
    Distance = box.Distance;
    LayoutGroupKey = KeyOf(CodeBoxRef.ForOwner(box.Ref.Owner));
    Spot = box.Spot;
    HasFlow = box.HasFlow;
    DiffMarks = box.DiffMarks;
    RegionLook = box.Region;
  }

  // A box on a method flow level: a node of the flow, or a class box around some of them. One
  // standing for an outside package's member or type is gray, as on code levels.
  private MapBoxViewModel(
    string key,
    string name,
    BoxShape shape,
    CodeBoxRef? node,
    string copyKey,
    string? flowPath,
    string? classBoxId,
    bool canCollapse,
    bool isCollapsed,
    CodeSpotDto? spot,
    PlanStatusDto? planStatus,
    FlowNodeDto? flowNode = null)
  {
    DiffMarks = flowNode?.DiffMarks ?? default;
    CanExpand = canCollapse;
    IsFlowCollapsed = isCollapsed;
    FlowNode = flowNode;
    Key = key;
    Name = name;
    Shape = shape;
    Node = node;
    CopyKey = copyKey;
    FlowPath = flowPath;
    ClassBoxId = classBoxId;
    Spot = spot;
    PlanStatus = planStatus;
    LayoutGroupKey = string.Empty;
    Ownership = node?.Owner.PackageKey is null ? BoxOwnership.Owned : BoxOwnership.External;
  }

  // A copy of a box holding other children.
  private MapBoxViewModel(
    MapBoxViewModel source,
    IReadOnlyList<MapBoxViewModel> children,
    IReadOnlyList<MapBoxViewModel> hiddenLayers)
  {
    HiddenLayers = hiddenLayers;
    Id = source.Id;
    Key = source.Key;
    PreviousKey = source.PreviousKey;
    Name = source.Name;
    Node = source.Node;
    KindLabel = source.KindLabel;
    CodeKind = source.CodeKind;
    Description = source.Description;
    Details = source.Details;
    Shape = source.Shape;
    CanExpand = source.CanExpand;
    IsExpanded = source.IsExpanded;
    Children = children;
    Ownership = source.Ownership;
    Status = source.Status;
    BaseTypesText = source.BaseTypesText;
    Distance = source.Distance;
    LayoutGroupKey = source.LayoutGroupKey;
    Spot = source.Spot;
    PlanStatus = source.PlanStatus;
    HasFlow = source.HasFlow;
    CopyKey = source.CopyKey;
    FlowPath = source.FlowPath;
    ClassBoxId = source.ClassBoxId;
    IsFlowCollapsed = source.IsFlowCollapsed;
    DiffMarks = source.DiffMarks;
    RegionLook = source.RegionLook;
  }

  /// <summary>
  /// The box for a build unit, package or code node on a code level.
  /// </summary>
  public static MapBoxViewModel ForCode(CodeBoxDto box) => ForCode(box, null);

  /// <summary>
  /// The box for a build unit, package or code node on a code level, whose key until the last
  /// change was <paramref name="previousKey"/>, so it keeps its spot on the map.
  /// </summary>
  /// <param name="box">The code box.</param>
  /// <param name="previousKey">Its key before the change; null when it didn't change.</param>
  public static MapBoxViewModel ForCode(CodeBoxDto box, string? previousKey)
  {
    string key = KeyOf(box.Ref);
    BoxStatus? status = StatusOf(box);
    List<MapBoxViewModel> children = box.Children.Select(ForCode).ToList();
    return new MapBoxViewModel(box, null, key, box.Name, previousKey, box.KindLabel, status, box.PlanStatus, children);
  }

  /// <summary>
  /// The box for a region, holding the boxes its level made for what's placed in it.
  /// </summary>
  /// <param name="box">The region's box.</param>
  /// <param name="previousKey">Its key before its ID just changed; null when it didn't change.</param>
  /// <param name="children">The boxes in it: its nodes and the regions nested in it.</param>
  public static MapBoxViewModel ForRegion(CodeBoxDto box, string? previousKey, IReadOnlyList<MapBoxViewModel> children)
  {
    string key = KeyOf(box.Ref);
    return new MapBoxViewModel(box, null, key, box.Name, previousKey, box.KindLabel, null, box.PlanStatus, children);
  }

  /// <summary>
  /// The box for one node of a method flow, laid out under its path in the flow.
  /// </summary>
  public static MapBoxViewModel ForFlowNode(FlowNodeDto node)
  {
    BoxShape shape = ShapeOf(node.Kind);
    return new MapBoxViewModel(
      node.Path,
      node.Name,
      shape,
      node.Box,
      node.CopyKey,
      node.Path,
      node.ClassBoxId,
      node.CanCollapse,
      node.IsCollapsed,
      node.Spot,
      node.PlanStatus,
      node);
  }

  /// <summary>
  /// The frame drawn around a method flow's nodes that stand for members of one type, labeled
  /// with where the type is.
  /// </summary>
  public static MapBoxViewModel ForClassBox(FlowClassBoxDto box)
  {
    return new MapBoxViewModel(box.Id, box.Label, BoxShape.ClassBox, box.Type, box.CopyKey, null, null, false, false, null, box.PlanStatus);
  }

  /// <summary>
  /// This item box, standing for the code box Core gave for its item: it keeps its ID, key and
  /// name and plan statuses, and takes the code box's contents and expand state.
  /// </summary>
  public MapBoxViewModel WithCode(CodeBoxDto box)
  {
    List<MapBoxViewModel> children = box.Children.Select(ForCode).ToList();
    return new MapBoxViewModel(box, Id, Key, Name, PreviousKey, KindLabel, Status, PlanStatus, children);
  }

  /// <summary>
  /// The key a code box is laid out under: unique across build units, packages and their nodes.
  /// </summary>
  public static string KeyOf(CodeBoxRef box)
  {
    string ownerKey = OwnerKeyOf(box.Owner);
    if (box.Key is null)
    {
      return ownerKey;
    }

    return ownerKey + NodeKeySeparator + box.Key.Value;
  }

  /// <summary>
  /// Whether Show Only Diffs hides the box under the open plan, as Core marks it, for each
  /// Primarily Nodes and Show Removed setting. Every answer is false with no plan open.
  /// </summary>
  public DiffMarksDto DiffMarks { get; }

  /// <summary>
  /// The item's statuses under the open plan; null with no plan open.
  /// </summary>
  public PlanStatusDto? PlanStatus { get; }

  /// <summary>
  /// Whether the open plan removes the item, or an item holding it. Show Removed hides it while
  /// it's off. Always false with no plan open.
  /// </summary>
  public bool IsRemoved => PlanStatus?.Statuses.Contains(Domain.Common.PlanStatus.Removed) == true;

  /// <summary>
  /// How the map colors it under the open plan.
  /// </summary>
  public PlanLook PlanLook => PlanLooks.Of(PlanStatus);

  /// <summary>Why the open plan's change to it no longer lines up; null when it does.</summary>
  public string? PlanProblem => PlanStatus?.Problem;

  /// <summary>Whether it's drawn with a plan warning badge, whose tooltip is <see cref="PlanProblem"/>.</summary>
  public bool HasPlanProblem => PlanProblem is not null;

  /// <summary>
  /// The item's ID, unique within the level it's shown on. Null on a code level's box, which is
  /// named by <see cref="Node"/> instead.
  /// </summary>
  public ItemId? Id { get; }

  /// <summary>
  /// The key the map lays the box out under: the item's ID, or the code box's own key.
  /// </summary>
  public string Key { get; }

  /// <summary>
  /// The key the box had before its item's ID just changed, or null. The map uses it to keep the
  /// box where it was.
  /// </summary>
  public string? PreviousKey { get; }

  /// <summary>
  /// The name shown in the box.
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// The build unit, package or code node a code level's box stands for; null on other levels.
  /// </summary>
  public CodeBoxRef? Node { get; }

  /// <summary>
  /// The external package's name when the box stands for a whole package; otherwise null.
  /// </summary>
  public string? PackageName => Node is CodeBoxRef node && node.Key is null && node.Owner.PackageKey is not null ? Name : null;

  /// <summary>
  /// The package group's ID when the box stands for a package group; otherwise null.
  /// </summary>
  public ItemId? PackageGroupId => Node?.Owner.PackageGroupId;

  /// <summary>
  /// Whether the box stands for a package group.
  /// </summary>
  public bool IsPackageGroup => PackageGroupId is not null;

  /// <summary>
  /// How a region's box is drawn; null for any other box.
  /// </summary>
  public RegionLookDto? RegionLook { get; }

  /// <summary>
  /// Whether the box is a region.
  /// </summary>
  public bool IsRegion => RegionLook is not null;

  /// <summary>
  /// The region's ID when the box is a region; otherwise null.
  /// </summary>
  public ItemId? RegionId => Node?.Owner.RegionId;

  /// <summary>
  /// Whether the box stands for the system's own code: a build unit (on a component's level, an
  /// own build unit's box is named by its ID and always has a <see cref="Status"/>), or a
  /// namespace, folder, file, type or member of one. Not packages, package groups, their
  /// contents, component context boxes, or a method flow's boxes. Expand Diffs From Here and Hide
  /// Everything Else take only these.
  /// </summary>
  public bool IsSystemCode => !IsInFlow && (Status is not null || Node?.Owner.BuildUnit is not null);

  // Whether the box is one of a method flow's nodes or the frame around some of them.
  private bool IsInFlow => FlowPath is not null || Shape == BoxShape.ClassBox;

  /// <summary>
  /// Where the box's code is on this machine, or why it can't be opened, as Core gave it; null when
  /// the box has no code to open (and on levels above a component's).
  /// </summary>
  public CodeSpotDto? Spot { get; }

  /// <summary>
  /// The label shown above the name, such as «class», or null for no label.
  /// </summary>
  public string? KindLabel { get; }

  /// <summary>
  /// For a code node's box, its language-neutral kind; otherwise null.
  /// </summary>
  public CodeNodeKind? CodeKind { get; }

  /// <summary>
  /// For a code node's box, its description, if it has one; otherwise null.
  /// </summary>
  public string? Description { get; }

  /// <summary>
  /// For a planned code node's box, its detail fields by name; otherwise null.
  /// </summary>
  public IReadOnlyDictionary<string, string>? Details { get; }

  /// <summary>
  /// How the box is drawn.
  /// </summary>
  public BoxShape Shape { get; } = BoxShape.Item;

  /// <summary>
  /// On a code level, whether the box is a member with a method flow to scope into.
  /// </summary>
  public bool HasFlow { get; }

  /// <summary>
  /// On a method flow level, what the box's copies share: every box with the same key stands for
  /// the same member, type or step. Null on other levels.
  /// </summary>
  public string? CopyKey { get; }

  /// <summary>
  /// On a method flow level, the node's place in the flow, such as "0.1.2"; null for a class box
  /// and on other levels.
  /// </summary>
  public string? FlowPath { get; }

  /// <summary>
  /// On a method flow level, the key of the class box the node sits in, or null.
  /// </summary>
  public string? ClassBoxId { get; }

  /// <summary>
  /// On a method flow level, the node the box stands for; null for a class box and on other levels.
  /// </summary>
  public FlowNodeDto? FlowNode { get; }

  /// <summary>
  /// Whether the box has contents that can be opened or expanded.
  /// </summary>
  public bool CanExpand { get; }

  /// <summary>
  /// Whether the box shows its contents inside it.
  /// </summary>
  public bool IsExpanded { get; }

  /// <summary>
  /// On a method flow level, whether the steps under the node are hidden.
  /// </summary>
  public bool IsFlowCollapsed { get; }

  /// <summary>
  /// Whether the box has a +/− toggle: a region, a code box with contents, or a flow node with steps
  /// under it.
  /// </summary>
  public bool HasToggle => CanExpand && (Node is not null || FlowPath is not null);

  /// <summary>
  /// Whether what's under the box is shown: a code box's contents inside it, or the steps under a
  /// flow node.
  /// </summary>
  public bool ShowsContents => FlowPath is null ? IsExpanded : !IsFlowCollapsed;

  /// <summary>
  /// The boxes shown inside it while it's expanded.
  /// </summary>
  public IReadOnlyList<MapBoxViewModel> Children { get; } = Array.Empty<MapBoxViewModel>();

  /// <summary>
  /// The onion layers hidden inside a region. They aren't drawn, but their room stays empty.
  /// </summary>
  public IReadOnlyList<MapBoxViewModel> HiddenLayers { get; } = Array.Empty<MapBoxViewModel>();

  /// <summary>
  /// Whether it's the box of the code item cut for a move, or a box inside it, drawn faded with a
  /// dashed outline until it's pasted or the cut is cleared. Set by its level; screen state, never
  /// saved.
  /// </summary>
  public bool IsCut { get; set; }

  /// <summary>
  /// The box and every box inside it, however deep.
  /// </summary>
  public IEnumerable<MapBoxViewModel> WithDescendants()
  {
    yield return this;
    foreach (MapBoxViewModel child in Children)
    {
      foreach (MapBoxViewModel inner in child.WithDescendants())
      {
        yield return inner;
      }
    }
  }

  /// <summary>
  /// This box without the boxes inside it, however deep, whose keys are in
  /// <paramref name="hiddenKeys"/>. The box itself if none of them are.
  /// </summary>
  public MapBoxViewModel Without(IReadOnlySet<string> hiddenKeys)
  {
    bool hasHiddenInside = WithDescendants().Skip(1).Any(box => hiddenKeys.Contains(box.Key));
    if (!hasHiddenInside)
    {
      return this;
    }

    List<MapBoxViewModel> shownChildren = Children
      .Where(child => !hiddenKeys.Contains(child.Key))
      .Select(child => child.Without(hiddenKeys))
      .ToList();

    return new MapBoxViewModel(this, shownChildren, HiddenLayersOf(Children, hiddenKeys));
  }

  /// <summary>
  /// The onion layers among some side-by-side boxes that are hidden: regions that surround another, or
  /// that another surrounds. The onion keeps their room.
  /// </summary>
  /// <param name="sideBySide">The boxes, hidden ones included.</param>
  /// <param name="hiddenKeys">The keys of the hidden boxes.</param>
  public static IReadOnlyList<MapBoxViewModel> HiddenLayersOf(IReadOnlyList<MapBoxViewModel> sideBySide, IReadOnlySet<string> hiddenKeys)
  {
    HashSet<ItemId> middleIds = sideBySide.Select(box => box.RegionLook?.MiddleRegionId).OfType<ItemId>().ToHashSet();

    return sideBySide
      .Where(box => box.IsRegion && hiddenKeys.Contains(box.Key))
      .Where(region => region.RegionLook!.MiddleRegionId is not null || middleIds.Contains(region.RegionId!))
      .Select(region => region.Without(hiddenKeys))
      .ToList();
  }

  /// <summary>
  /// Who owns the box's item, which decides its fill.
  /// </summary>
  /// <summary>
  /// How far the box is from the scope looked at, through the system's tree: the layout puts the
  /// nearest first.
  /// </summary>
  public ScopeDistance Distance { get; }

  /// <summary>
  /// Which group the layout puts the box in, outside the scope: its build unit or package on a
  /// code level, its ownership elsewhere.
  /// </summary>
  public string LayoutGroupKey { get; }

  /// <summary>
  /// Who owns the box's item, which decides its fill.
  /// </summary>
  public BoxOwnership Ownership { get; }

  /// <summary>
  /// For a build unit's box, what it says about its code; null for any other box.
  /// </summary>
  public BoxStatus? Status { get; }

  /// <summary>"Generated …" or "Never generated" on a build unit's box; null on others.</summary>
  public string? StatusText => Status?.StatusText;

  /// <summary>Why a build unit's code wasn't found the last time it was read, or null.</summary>
  public string? CodeProblem => Status?.CodeProblem;

  /// <summary>Whether the box shows the "code not found" badge.</summary>
  public bool IsCodeNotFound => CodeProblem is not null;

  /// <summary>Whether the box shows the "new" badge.</summary>
  public bool IsMarkedNew => Status?.IsMarkedNew == true;

  /// <summary>
  /// On a type's box, what it inherits from and implements, such as "inherits Entity; implements
  /// IOrder"; null for other boxes and types with neither.
  /// </summary>
  public string? BaseTypesText { get; }

  private static string? BaseTypesTextOf(BaseTypesDto? baseTypes)
  {
    if (baseTypes is null)
    {
      return null;
    }

    List<string> parts = new List<string>();
    if (baseTypes.Inherits.Count > 0)
    {
      string names = string.Join(MapText.BaseTypeNameSeparator, baseTypes.Inherits);
      parts.Add(string.Format(CultureInfo.CurrentCulture, MapText.InheritsFormat, names));
    }

    if (baseTypes.Implements.Count > 0)
    {
      string names = string.Join(MapText.BaseTypeNameSeparator, baseTypes.Implements);
      parts.Add(string.Format(CultureInfo.CurrentCulture, MapText.ImplementsFormat, names));
    }

    if (parts.Count == 0)
    {
      return null;
    }

    return string.Join(MapText.BaseTypesSeparator, parts);
  }

  private static string OwnerKeyOf(CodeOwnerRef owner)
  {
    if (owner.BuildUnit is BuildUnitRef buildUnit)
    {
      return BuildUnitKeyPrefix + buildUnit.ComponentId.Value + "." + buildUnit.Id.Value;
    }

    if (owner.ComponentId is ItemId componentId)
    {
      return ComponentKeyPrefix + componentId.Value;
    }

    if (owner.PackageGroupId is ItemId groupId)
    {
      return PackageGroupKeyPrefix + groupId.Value;
    }

    if (owner.RegionId is ItemId regionId)
    {
      return RegionKeyPrefix + regionId.Value;
    }

    if (owner.ExternalSystemId is ItemId externalSystemId)
    {
      return ExternalSystemKeyPrefix + externalSystemId.Value;
    }

    if (owner.SystemId is ItemId systemId)
    {
      return SystemKeyPrefix + systemId.Value;
    }

    return PackageKeyPrefix + owner.PackageKey;
  }

  // Only a build unit's own box has a status.
  private static BoxStatus? StatusOf(CodeBoxDto box)
  {
    if (box.Ref.Key is not null || box.Ref.Owner.BuildUnit is null)
    {
      return null;
    }

    return BoxStatus.Of(box.LastGeneratedAt, box.CodeProblem, box.IsMarkedNew);
  }

  // An item box's distance: an owned item is in the scope; an external system is outside it.
  private static ScopeDistance DistanceOf(BoxOwnership ownership)
  {
    switch (ownership)
    {
      case BoxOwnership.External:
        return ScopeDistance.OutsideSystem;
      case BoxOwnership.OtherOwned:
        return ScopeDistance.OtherBuildUnit;
      default:
        return ScopeDistance.InScope;
    }
  }

  private static BoxOwnership OwnershipOf(CodeOwnership ownership)
  {
    switch (ownership)
    {
      case CodeOwnership.OtherOwned:
        return BoxOwnership.OtherOwned;
      case CodeOwnership.External:
        return BoxOwnership.External;
      default:
        return BoxOwnership.Owned;
    }
  }

  private static BoxShape ShapeOf(FlowNodeKind kind)
  {
    switch (kind)
    {
      case FlowNodeKind.Decision:
        return BoxShape.Decision;
      case FlowNodeKind.Loop:
        return BoxShape.Loop;
      case FlowNodeKind.TryBlock:
        return BoxShape.TryBlock;
      case FlowNodeKind.Exit:
        return BoxShape.Exit;
      default:
        return BoxShape.Member;
    }
  }

  private static BoxShape ShapeOf(CodeNodeKind? kind)
  {
    switch (kind)
    {
      case CodeNodeKind.Type:
        return BoxShape.Type;
      case CodeNodeKind.Member:
        return BoxShape.Member;
      default:
        return BoxShape.Item;
    }
  }
}
