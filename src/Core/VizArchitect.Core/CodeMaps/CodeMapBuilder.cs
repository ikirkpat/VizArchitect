using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Works out what one code level of the map shows. Below a build unit, package or node: the
/// scope's children in the request's grouping, boxes at the edge for far ends elsewhere in the same
/// build unit (a member shown as its nearest parent, never on its own), and the other build units and packages the level's links reach: closed, or holding
/// only the nodes those links touch when expanded, each of those closed until it's expanded too. On a component's level: its build units, the packages their code
/// uses, and build units of other components at the edge. Links are rolled up to the nearest shown
/// boxes, one line per pair and pattern with a count. When asked to, it puts the level's regions on
/// it with <see cref="RegionPlacer"/>. Read only; it changes nothing.
/// </summary>
public sealed partial class CodeMapBuilder
{
  /// <summary>The label shown above a build unit's name on a code level.</summary>
  public const string BuildUnitKindLabel = "«build unit»";

  /// <summary>The label shown above a component's name, on the box around its build units on a code level.</summary>
  public const string ComponentKindLabel = "«component»";

  /// <summary>The label shown above an external package's name on a code level.</summary>
  public const string PackageKindLabel = "«external package»";

  /// <summary>The label shown above a package group's name on a code level.</summary>
  public const string PackageGroupKindLabel = "«package group»";

  /// <summary>The label shown above a region's name on a code level.</summary>
  public const string RegionKindLabel = "«region»";

  /// <summary>The label of a stand-in for a type that isn't found in its build unit's code.</summary>
  public const string StandInTypeLabel = "«type not found»";

  /// <summary>The label of a stand-in for a member that isn't found in its build unit's code.</summary>
  public const string StandInMemberLabel = "«member not found»";

  private readonly SoftwareSystem system;
  private readonly CodeIndex index;
  private readonly CodeMapQuery query;
  private readonly IReadOnlyCollection<BuildUnitKey> markedNew;
  private readonly HashSet<CodeBoxKey> shownInside = new HashSet<CodeBoxKey>();
  private readonly Dictionary<LinkEnd, CodeBoxKey?> deepestShownBoxes = new Dictionary<LinkEnd, CodeBoxKey?>();
  private readonly List<CodeMapBox> edgeBoxes = new List<CodeMapBox>();
  private readonly ForeignCode foreign = new ForeignCode();
  private readonly Func<Integration, PlanStatusSet>? statusOfLink;
  private readonly LineTally lines;
  private readonly HashSet<CodeBoxKey> collapsed;
  private readonly PlannedSystem? planned;
  private readonly Dictionary<string, PackageGroup> groupsByPackageKey = new Dictionary<string, PackageGroup>();

  private CodeMapBuilder(
    SoftwareSystem system,
    CodeIndex index,
    CodeMapQuery query,
    IReadOnlyCollection<BuildUnitKey> markedNew,
    PlannedSystem? planned)
  {
    this.system = system;
    this.index = index;
    this.query = query;
    this.markedNew = markedNew;
    this.planned = planned;
    collapsed = new HashSet<CodeBoxKey>(query.Collapsed ?? Array.Empty<CodeBoxKey>());
    if (planned is not null)
    {
      statusOfLink = link => planned.StatusOf(PlanItemRef.ForLink(link));
    }

    bool hasClosedRegion = query.ShowsRegions && collapsed.Any(box => box.Owner.IsRegion);
    lines = new LineTally(statusOfLink, hasClosedRegion);
    foreach (ExternalPackage package in system.ExternalPackages)
    {
      PackageGroup? group = system.GroupOfPackage(package.Name);
      if (group is not null)
      {
        groupsByPackageKey[package.Key] = group;
      }
    }
  }

  /// <summary>
  /// The code level a query asks for.
  /// </summary>
  /// <param name="system">The system to draw: under a plan, its shown system.</param>
  /// <param name="index">The system's code, indexed.</param>
  /// <param name="query">The level asked for.</param>
  /// <param name="markedNew">The build units generating marked new.</param>
  /// <param name="planned">The open plan's planned system, which gives each box and line its statuses; null with no plan open.</param>
  /// <exception cref="DomainRuleException">The scope's component, build unit, package or node isn't there.</exception>
  public static CodeMap Build(
    SoftwareSystem system,
    CodeIndex index,
    CodeMapQuery query,
    IReadOnlyCollection<BuildUnitKey> markedNew,
    PlannedSystem? planned = null)
  {
    CodeMapBuilder builder = new CodeMapBuilder(system, index, query, markedNew, planned);
    CodeMap map = builder.BuildLevel();
    if (query.ShowsRegions)
    {
      map = builder.WithRegions(map);
    }

    if (planned is null)
    {
      return map;
    }

    List<CodeMapBox> boxes = map.Boxes.Select(builder.WithPlanStatus).ToList();
    return map with { Boxes = boxes };
  }

  // The level with its regions, and the connections between them. A line to something in a closed region
  // ends at the region.
  private CodeMap WithRegions(CodeMap map)
  {
    RegionPlacer placer = new RegionPlacer(system, index, query.Scope.Level, collapsed);
    IReadOnlyList<CodeMapBox> boxes = placer.InRegions(map.Boxes);
    LineTally connections = ConnectionsBetweenRegionsIn(boxes, placer);
    bool isAnyClosed = RegionBoxesIn(boxes).Any(box => !box.IsExpanded);
    if (!isAnyClosed)
    {
      return map with { Boxes = boxes, Lines = map.Lines.Concat(connections.All()).ToList() };
    }

    LineTally all = new LineTally(statusOfLink);
    lines.CopyTo(all, box => placer.InClosedRegion(box) ?? box);
    connections.CopyTo(all, box => placer.InClosedRegion(box) ?? box);
    return map with { Boxes = boxes, Lines = all.All() };
  }

  // The connections with both of their regions among these boxes, or hidden in a closed one.
  private LineTally ConnectionsBetweenRegionsIn(IReadOnlyList<CodeMapBox> boxes, RegionPlacer placer)
  {
    HashSet<CodeBoxKey> shown = RegionBoxesIn(boxes).Select(box => box.Key).ToHashSet();
    bool IsHere(CodeBoxKey region) => shown.Contains(region) || placer.InClosedRegion(region) is not null;

    LineTally connections = new LineTally(statusOfLink);
    foreach (Integration link in system.Integrations.Where(link => link.Source.Kind == ItemKind.Region))
    {
      CodeBoxKey source = RegionBoxKey(link.Source.Id!);
      CodeBoxKey target = RegionBoxKey(link.Target.Id!);
      if (IsHere(source) && IsHere(target))
      {
        connections.AddSaved(source, target, link);
      }
    }

    return connections;
  }

  // Only a region's box holds regions.
  private static IEnumerable<CodeMapBox> RegionBoxesIn(IReadOnlyList<CodeMapBox> boxes)
  {
    IEnumerable<CodeMapBox> regionBoxes = boxes.Where(box => box.Key.Owner.IsRegion);
    return regionBoxes.SelectMany(box => RegionBoxesIn(box.Children).Prepend(box));
  }

  private static CodeBoxKey RegionBoxKey(ItemId id) => new CodeBoxKey(CodeOwner.ForRegion(id), null);

  private CodeMap BuildLevel()
  {
    if (query.Scope.IsWorld)
    {
      return BuildWorldLevel();
    }

    if (query.Scope.ComponentId is not null)
    {
      return BuildComponentLevel(query.Scope.ComponentId);
    }

    if (query.Scope.Box?.Owner.RegionId is ItemId regionId)
    {
      return BuildRegionLevel(regionId);
    }

    if (query.Scope.Box is not null)
    {
      return BuildBoxLevel(query.Scope.Box);
    }

    return BuildSystemLevel();
  }

  // A box and everything in it, each with its statuses under the plan.
  private CodeMapBox WithPlanStatus(CodeMapBox box)
  {
    List<CodeMapBox> children = box.Children.Select(WithPlanStatus).ToList();
    PlanStatusSet status = planned!.StatusOf(PlanItemOf(box));
    return box with { Children = children, PlanStatus = status };
  }

  private static PlanItemRef PlanItemOf(CodeMapBox box)
  {
    CodeOwner owner = box.Key.Owner;
    if (box.Key.Key is CodeKey key && box.Kind is CodeNodeKind kind)
    {
      return PlanItemRef.ForCode(SoftwareSystem.ItemKindOf(kind), owner, key);
    }

    return PlanItemRef.ForOwner(owner);
  }

  private CodeMap BuildBoxLevel(CodeBoxKey scopeBox)
  {
    RequireScope(scopeBox);

    CodeOwner scopeOwner = scopeBox.Owner;
    List<CodeMapBox> boxes = ChildBoxesOf(scopeOwner, scopeBox.Key);
    CodeOwner[] owners = { scopeOwner };
    AddLines(owners, end => IsBelow(end, scopeBox), end => InClosedGroup(InContext(PlaceOffBoxLevel(end, scopeBox), scopeOwner)));

    List<CodeMapBox> outside = new List<CodeMapBox>();
    CodeMapBox? ownContext = OwnContextBox(scopeOwner);
    if (ownContext is not null)
    {
      outside.Add(ownContext);
    }

    outside.AddRange(edgeBoxes.Where(box => box.Key.Owner != scopeOwner));
    outside.AddRange(foreign.Owners.Where(owner => owner != scopeOwner).Select(ForeignBoxOnBoxLevel));
    bool hasOwnContext = ownContext is not null;

    List<CodeMapBox> allBoxes = boxes
      .Concat(InComponentBoxes(outside))
      .Select(box => box with { Distance = DistanceOnBoxLevel(box, scopeOwner, hasOwnContext) })
      .ToList();

    return new CodeMap(allBoxes, lines.All(), CodePaths.To(system, index, scopeBox, query.Grouping));
  }

  private CodeMap BuildComponentLevel(ItemId componentId)
  {
    Component component = system.Components.FirstOrDefault(candidate => candidate.Id == componentId)
      ?? throw new DomainRuleException($"There's no component with the ID \"{componentId}\".");

    List<CodeOwner> owners = component.BuildUnits
      .Select(buildUnit => CodeOwner.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id))
      .ToList();

    List<CodeMapBox> boxes = owners.Select(ViewedOwnerBox).ToList();
    AddLines(owners, end => owners.Contains(end.CodeOwner!) && HasNode(end), end => InClosedGroup(InContext(PlaceOffComponentLevel(end), null)));
    AddSavedLinks(componentId, owners);

    List<CodeMapBox> foreignBoxes = foreign.Owners.Select(ForeignBoxOnComponentLevel).ToList();
    List<CodeMapBox> allBoxes = boxes
      .Concat(InComponentBoxes(foreignBoxes))
      .Select(box => box with { Distance = DistanceOnComponentLevel(box.Key.Owner, componentId) })
      .ToList();
    return new CodeMap(allBoxes, lines.All(), Array.Empty<CodeCrumb>());
  }

  // The world level: a box for the open system and one per external system, with their saved links.
  private CodeMap BuildWorldLevel()
  {
    CodeMapBox systemBox = WorldLevelBox(CodeOwner.ForSystem(system.Id), system.Name, PlanChangeTree.SystemKindLabel, CodeOwnership.Viewed);
    IEnumerable<CodeMapBox> externalBoxes = system.ExternalSystems.Select(external => WorldLevelBox(
      CodeOwner.ForExternalSystem(external.Id),
      external.Name,
      PlanChangeTree.ExternalSystemKindLabel,
      CodeOwnership.External));

    foreach (Integration link in system.Integrations.Where(link => IsSystemEnd(link.Source) && IsSystemEnd(link.Target)))
    {
      lines.AddSaved(WorldLevelBoxOf(link.Source), WorldLevelBoxOf(link.Target), link);
    }

    return new CodeMap(externalBoxes.Prepend(systemBox).ToList(), lines.All(), Array.Empty<CodeCrumb>());
  }

  private static bool IsSystemEnd(LinkEnd end) => end.Kind is ItemKind.System or ItemKind.ExternalSystem;

  private static CodeBoxKey WorldLevelBoxOf(LinkEnd end)
  {
    CodeOwner owner = end.Kind == ItemKind.System ? CodeOwner.ForSystem(end.Id!) : CodeOwner.ForExternalSystem(end.Id!);
    return new CodeBoxKey(owner, null);
  }

  // Neither box expands in place: the open system opens as its own level, an external system not at all.
  private static CodeMapBox WorldLevelBox(CodeOwner owner, string name, string kindLabel, CodeOwnership ownership)
  {
    CodeBoxKey key = new CodeBoxKey(owner, null);
    return new CodeMapBox(key, name, kindLabel, null, ownership, false, false, false, Array.Empty<CodeMapBox>(), null);
  }

  // The system's level: a box per component, and every code link from one component's build units
  // to another's rolled up into a line between their boxes. Packages aren't shown.
  private CodeMap BuildSystemLevel()
  {
    List<CodeOwner> owners = system.Components
      .SelectMany(component => component.BuildUnits)
      .Select(buildUnit => CodeOwner.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id))
      .ToList();

    List<CodeMapBox> boxes = system.Components.Select(SystemLevelComponentBox).ToList();
    foreach (Integration link in index.LinksTouching(owners))
    {
      AddLineBetweenComponents(link);
    }

    return new CodeMap(boxes, lines.All(), Array.Empty<CodeCrumb>());
  }

  private static CodeMapBox SystemLevelComponentBox(Component component)
  {
    return new CodeMapBox(
      ComponentBoxKey(component.Id),
      component.Name,
      ComponentKindLabel,
      null,
      CodeOwnership.Viewed,
      true,
      false,
      false,
      Array.Empty<CodeMapBox>(),
      null);
  }

  // A link from a build unit of one component to a build unit of another, as part of the line
  // between their components' boxes.
  private void AddLineBetweenComponents(Integration link)
  {
    CodeOwner source = link.Source.CodeOwner!;
    CodeOwner target = link.Target.CodeOwner!;
    if (!source.IsBuildUnit || !target.IsBuildUnit || source.ComponentId == target.ComponentId)
    {
      return;
    }

    CodeBoxKey from = ComponentBoxKey(source.ComponentId!);
    CodeBoxKey to = ComponentBoxKey(target.ComponentId!);
    LineShape shape = LineShapeFor(link, from, to);
    ItemId step = StepFor(link, shape);
    lines.Add(from, to, shape.PatternId, shape.IsRollUp, step, link, null);
  }

  // Every saved link between build units with an end in the component, going out of it or coming
  // in, gets a line between their boxes; a build unit in another component is shown in its
  // component's box, as code links show it.
  private void AddSavedLinks(ItemId componentId, IReadOnlyCollection<CodeOwner> owners)
  {
    IEnumerable<Integration> savedLinks = system.Integrations
      .Where(link => link.Source.Kind == ItemKind.BuildUnit && link.Target.Kind == ItemKind.BuildUnit)
      .Where(link => link.Source.ComponentId == componentId || link.Target.ComponentId == componentId);

    foreach (Integration link in savedLinks)
    {
      CodeBoxKey from = SavedLinkEndBox(link.Source, owners);
      CodeBoxKey to = SavedLinkEndBox(link.Target, owners);
      lines.AddSaved(from, to, link);
    }
  }

  // A saved link's end: its build unit's own box, or, for one in another component, that box in
  // its component's box (or the component's box, when it's collapsed).
  private CodeBoxKey SavedLinkEndBox(LinkEnd end, IReadOnlyCollection<CodeOwner> owners)
  {
    CodeOwner owner = CodeOwner.ForBuildUnit(end.ComponentId!, end.Id!);
    CodeBoxKey box = new CodeBoxKey(owner, null);
    if (owners.Contains(owner))
    {
      return box;
    }

    foreign.Touch(owner, null);
    return InContext(box, null)!;
  }

  // Below a box, its own nodes are in the scope, and the rest of its build unit (or package) at the
  // edge, with the boxes around it, is just outside it; other owners are as far as the system's
  // tree puts them. The scope's component's box is as near as the nearest thing it holds.
  private static ScopeDistance DistanceOnBoxLevel(CodeMapBox box, CodeOwner scopeOwner, bool hasOwnContext)
  {
    CodeOwner owner = box.Key.Owner;
    if (owner.IsComponent && owner.ComponentId == scopeOwner.ComponentId && hasOwnContext)
    {
      return ScopeDistance.ElsewhereInBuildUnit;
    }

    if (owner.IsComponent && owner.ComponentId == scopeOwner.ComponentId)
    {
      return ScopeDistance.OtherBuildUnit;
    }

    if (owner == scopeOwner && (box.IsAtEdge || box.IsContext))
    {
      return ScopeDistance.ElsewhereInBuildUnit;
    }

    if (owner == scopeOwner)
    {
      return ScopeDistance.InScope;
    }

    if (owner.IsBuildUnit && owner.ComponentId == scopeOwner.ComponentId)
    {
      return ScopeDistance.OtherBuildUnit;
    }

    return DistanceOutsideTheComponent(owner);
  }

  // On a component's level, its build units are in the scope.
  private static ScopeDistance DistanceOnComponentLevel(CodeOwner owner, ItemId componentId)
  {
    if (owner.IsBuildUnit && owner.ComponentId == componentId)
    {
      return ScopeDistance.InScope;
    }

    return DistanceOutsideTheComponent(owner);
  }

  private static ScopeDistance DistanceOutsideTheComponent(CodeOwner owner)
  {
    if (owner.IsBuildUnit || owner.IsComponent)
    {
      return ScopeDistance.OtherComponent;
    }

    return ScopeDistance.OutsideSystem;
  }

  // A far end placed off the level, or the context box around it when the user collapsed one: its
  // component's box, and for the scope's own build unit, the build unit's box or a namespace or
  // folder holding it.
  private CodeBoxKey? InContext(CodeBoxKey? placed, CodeOwner? scopeOwner)
  {
    if (placed is null)
    {
      return null;
    }

    CodeOwner owner = placed.Owner;
    if (owner.IsBuildUnit && collapsed.Contains(ComponentBoxKey(owner.ComponentId!)))
    {
      return ComponentBoxKey(owner.ComponentId!);
    }

    if (owner != scopeOwner || placed.Key is null)
    {
      return placed;
    }

    CodeBoxKey ownerBox = new CodeBoxKey(owner, null);
    if (collapsed.Contains(ownerBox))
    {
      return ownerBox;
    }

    foreach (CodeKey ancestor in index.AncestorsOf(owner, placed.Key, query.Grouping))
    {
      CodeBoxKey ancestorBox = new CodeBoxKey(owner, ancestor);
      if (collapsed.Contains(ancestorBox))
      {
        return ancestorBox;
      }
    }

    return placed;
  }

  // A far end in a package that's in a closed group is drawn at the group's box.
  private CodeBoxKey? InClosedGroup(CodeBoxKey? placed)
  {
    if (placed?.Owner.PackageKey is not string packageKey || !groupsByPackageKey.TryGetValue(packageKey, out PackageGroup? group))
    {
      return placed;
    }

    CodeBoxKey groupBox = GroupBoxKey(group.Id);
    return query.Expanded.Contains(groupBox) ? placed : groupBox;
  }

  // The scope's own build unit (or package), holding the nodes of it shown at the edge inside the
  // namespaces or folders that hold them, or null when none are shown.
  private CodeMapBox? OwnContextBox(CodeOwner owner)
  {
    List<CodeMapBox> leaves = edgeBoxes.Where(box => box.Key.Owner == owner).ToList();
    List<CodeMapBox> standIns = new List<CodeMapBox>();
    if (foreign.Owners.Contains(owner))
    {
      standIns.AddRange(foreign.MissingIn(owner).Select(end => StandInBox(end, true)));
    }

    if (leaves.Count == 0 && standIns.Count == 0)
    {
      return null;
    }

    Dictionary<CodeKey, CodeMapBox> leafByKey = leaves.ToDictionary(box => box.Key.Key!);
    HashSet<CodeKey> shown = new HashSet<CodeKey>(leafByKey.Keys);
    foreach (CodeKey key in leafByKey.Keys)
    {
      shown.UnionWith(index.AncestorsOf(owner, key, query.Grouping));
    }

    List<CodeMapBox> children = ContextChildren(owner, null, shown, leafByKey).Concat(standIns).ToList();
    CodeMapBox ownerBox = OwnerBox(owner, OwnershipOf(owner), false);
    return AsContext(ownerBox, children);
  }

  // The nodes inside a node (or at the top, for a null key) that hold, or are, an edge node.
  private IEnumerable<CodeMapBox> ContextChildren(
    CodeOwner owner,
    CodeKey? parentKey,
    HashSet<CodeKey> shown,
    Dictionary<CodeKey, CodeMapBox> leafByKey)
  {
    foreach (CodeNode node in index.ChildrenOf(owner, parentKey, query.Grouping).Where(node => shown.Contains(node.Key)))
    {
      if (leafByKey.TryGetValue(node.Key, out CodeMapBox? leaf))
      {
        yield return leaf;
        continue;
      }

      CodeMapBox box = NodeBox(owner, node, OwnershipOf(owner), false, Array.Empty<CodeMapBox>());
      List<CodeMapBox> children = ContextChildren(owner, node.Key, shown, leafByKey).ToList();
      yield return AsContext(box, children);
    }
  }

  // Build units from outside the scope go inside a box for their component, and packages inside a
  // box for their package group.
  private List<CodeMapBox> InComponentBoxes(IReadOnlyList<CodeMapBox> outside)
  {
    List<ItemId> componentOrder = new List<ItemId>();
    Dictionary<ItemId, List<CodeMapBox>> byComponent = new Dictionary<ItemId, List<CodeMapBox>>();
    List<CodeMapBox> rest = new List<CodeMapBox>();
    foreach (CodeMapBox box in outside)
    {
      CodeOwner owner = box.Key.Owner;
      if (!owner.IsBuildUnit)
      {
        rest.Add(box);
        continue;
      }

      ItemId componentId = owner.ComponentId!;
      if (!byComponent.TryGetValue(componentId, out List<CodeMapBox>? children))
      {
        children = new List<CodeMapBox>();
        byComponent[componentId] = children;
        componentOrder.Add(componentId);
      }

      children.Add(box);
    }

    IEnumerable<CodeMapBox> components = componentOrder.Select(id => ComponentBox(id, byComponent[id]));
    return components.Concat(InPackageGroupBoxes(rest)).ToList();
  }

  // Each package in a group goes inside the group's box, which stands where its first package
  // would. A group with no package shown isn't drawn, except an empty one on its home scope.
  private List<CodeMapBox> InPackageGroupBoxes(IReadOnlyList<CodeMapBox> boxes)
  {
    List<CodeMapBox> result = new List<CodeMapBox>();
    Dictionary<PackageGroup, int> groupSlots = new Dictionary<PackageGroup, int>();
    Dictionary<PackageGroup, List<CodeMapBox>> packagesByGroup = new Dictionary<PackageGroup, List<CodeMapBox>>();
    foreach (CodeMapBox box in boxes)
    {
      PackageGroup? group = GroupOfBox(box);
      if (group is null)
      {
        result.Add(box);
        continue;
      }

      if (!packagesByGroup.TryGetValue(group, out List<CodeMapBox>? packages))
      {
        packages = new List<CodeMapBox>();
        packagesByGroup[group] = packages;
        groupSlots[group] = result.Count;
        result.Add(box);
      }

      packages.Add(box);
    }

    foreach ((PackageGroup group, int slot) in groupSlots)
    {
      result[slot] = GroupBox(group, packagesByGroup[group]);
    }

    result.AddRange(EmptyGroupsAtHome().Select(group => GroupBox(group, Array.Empty<CodeMapBox>())));
    return result;
  }

  private PackageGroup? GroupOfBox(CodeMapBox box)
  {
    if (box.Key.Key is not null || box.Key.Owner.PackageKey is not string packageKey)
    {
      return null;
    }

    return groupsByPackageKey.GetValueOrDefault(packageKey);
  }

  private IEnumerable<PackageGroup> EmptyGroupsAtHome()
  {
    if (!query.ShowsExternalPackages)
    {
      return Array.Empty<PackageGroup>();
    }

    return system.PackageGroups.Where(group => group.PackageNames.Count == 0 && IsHomeScope(group.Home));
  }

  private bool IsHomeScope(MapLevelKey? home)
  {
    if (home is null)
    {
      return false;
    }

    if (home.ComponentId is not null)
    {
      return query.Scope.ComponentId == home.ComponentId;
    }

    if (home.Owner is not null)
    {
      return query.Scope.Box == new CodeBoxKey(home.Owner, home.Key);
    }

    return false;
  }

  // A group's box is closed unless it's asked to be expanded; open, it holds its shown packages.
  private CodeMapBox GroupBox(PackageGroup group, IReadOnlyList<CodeMapBox> packages)
  {
    CodeBoxKey key = GroupBoxKey(group.Id);
    bool isExpanded = query.Expanded.Contains(key);
    IReadOnlyList<CodeMapBox> children = isExpanded ? packages : Array.Empty<CodeMapBox>();
    return new CodeMapBox(key, group.Name, PackageGroupKindLabel, null, CodeOwnership.External, true, isExpanded, false, children, null);
  }

  private static CodeBoxKey GroupBoxKey(ItemId groupId) => new CodeBoxKey(CodeOwner.ForPackageGroup(groupId), null);

  private CodeMapBox ComponentBox(ItemId componentId, IReadOnlyList<CodeMapBox> children)
  {
    Component? component = system.Components.FirstOrDefault(candidate => candidate.Id == componentId);
    string name = component?.Name ?? componentId.Value;

    CodeMapBox box = new CodeMapBox(
      ComponentBoxKey(componentId),
      name,
      ComponentKindLabel,
      null,
      CodeOwnership.OtherOwned,
      true,
      false,
      false,
      Array.Empty<CodeMapBox>(),
      null);

    return AsContext(box, children);
  }

  // A context box starts open, holding these children, unless the user collapsed it.
  private CodeMapBox AsContext(CodeMapBox box, IReadOnlyList<CodeMapBox> children)
  {
    if (collapsed.Contains(box.Key))
    {
      return box with { IsContext = true, IsExpanded = false, Children = Array.Empty<CodeMapBox>() };
    }

    return box with { IsContext = true, IsExpanded = true, Children = children };
  }

  private static CodeBoxKey ComponentBoxKey(ItemId componentId) => new CodeBoxKey(CodeOwner.ForComponent(componentId), null);

  private void RequireScope(CodeBoxKey box)
  {
    if (!index.Has(box.Owner))
    {
      throw new DomainRuleException("There's no such build unit or package.");
    }

    if (box.Key is not null && index.NodeOf(box.Owner, box.Key) is null)
    {
      throw new DomainRuleException($"There's no code node \"{box.Key}\" here.");
    }
  }

  // A build unit or package the level is about, holding its top groups when it's expanded.
  private CodeMapBox ViewedOwnerBox(CodeOwner owner)
  {
    CodeMapBox box = OwnerBox(owner, ScopeOwnershipOf(owner), false);
    shownInside.Add(box.Key);
    if (!query.Expanded.Contains(box.Key))
    {
      return box;
    }

    List<CodeMapBox> children = ChildBoxesOf(owner, null);
    return box with { IsExpanded = true, Children = children };
  }

  // The nodes directly inside a node, each holding its own children when it's expanded.
  private List<CodeMapBox> ChildBoxesOf(CodeOwner owner, CodeKey? key)
  {
    List<CodeMapBox> boxes = new List<CodeMapBox>();
    foreach (CodeNode node in index.ChildrenOf(owner, key, query.Grouping))
    {
      CodeMapBox box = NodeBox(owner, node, ScopeOwnershipOf(owner), false, Array.Empty<CodeMapBox>());
      shownInside.Add(box.Key);
      if (box.CanExpand && query.Expanded.Contains(box.Key))
      {
        box = box with { IsExpanded = true, Children = ChildBoxesOf(owner, node.Key) };
      }

      boxes.Add(box);
    }

    return boxes;
  }

  // Every code link with an end inside the level becomes part of a line between the shown boxes
  // its ends are in. Links that start and end inside one closed box aren't shown.
  private void AddLines(
    IReadOnlyCollection<CodeOwner> owners,
    Func<LinkEnd, bool> isInside,
    Func<LinkEnd, CodeBoxKey?> placeOff)
  {
    foreach (Integration link in index.LinksTouching(owners).Where(IsShownLink))
    {
      bool isSourceInside = isInside(link.Source);
      bool isTargetInside = isInside(link.Target);
      if (!isSourceInside && !isTargetInside)
      {
        continue;
      }

      CodeBoxKey? from = isSourceInside ? DeepestShownBoxOf(link.Source) : placeOff(link.Source);
      CodeBoxKey? to = isTargetInside ? DeepestShownBoxOf(link.Target) : placeOff(link.Target);
      if (from is null || to is null)
      {
        continue;
      }

      if (from == to && !IsShownSelfLink(link, from))
      {
        continue;
      }

      CodeMismatch? mismatch = isTargetInside ? null : MismatchOf(link.Target);
      LineShape shape = LineShapeFor(link, from, to);
      ItemId step = StepFor(link, shape);
      lines.Add(from, to, shape.PatternId, shape.IsRollUp, step, link, mismatch);
    }
  }

  // A link from a node to itself, shown as a loop on that node's own box. One rolled up to a box
  // around it is inside one closed box, like any other link within it, and isn't shown.
  private static bool IsShownSelfLink(Integration link, CodeBoxKey box)
  {
    CodeBoxKey ownBox = new CodeBoxKey(link.Source.CodeOwner!, link.Source.CodeKey!);
    return link.Source == link.Target && box == ownBox;
  }

  // A link drawn between its own two nodes keeps its pattern. One rolled up to a box holding
  // either end takes the pattern its pattern rolls up into for those two boxes, or none (a plain
  // line) when nothing along its roll-up chain can join them.
  private LineShape LineShapeFor(Integration link, CodeBoxKey from, CodeBoxKey to)
  {
    CodeBoxKey sourceBox = new CodeBoxKey(link.Source.CodeOwner!, link.Source.CodeKey!);
    CodeBoxKey targetBox = new CodeBoxKey(link.Target.CodeOwner!, link.Target.CodeKey!);
    bool isRolledUp = from != sourceBox || to != targetBox;
    if (!isRolledUp)
    {
      return new LineShape(link.PatternId, false);
    }

    ItemKind fromKind = KindOf(from, link.Source);
    ItemKind toKind = KindOf(to, link.Target);
    IntegrationPattern? rolledInto = IntegrationCatalog.BuiltIn.RollUpFor(link.PatternId, fromKind, toKind);
    return new LineShape(rolledInto?.Id, true);
  }

  // The pattern a link is counted under in its line's breakdown: just below the line's on the link's
  // roll-up chain, or its own on a line of its own pattern or a plain one.
  private static ItemId StepFor(Integration link, LineShape shape)
  {
    if (shape.PatternId is null)
    {
      return link.PatternId;
    }

    return IntegrationCatalog.BuiltIn.StepBelow(link.PatternId, shape.PatternId);
  }

  // The kind of item a shown box is, for picking the pattern a line between boxes rolls up into: a
  // build unit or package for an owner's own box, otherwise its node's kind. A stand-in for a node
  // that isn't found takes the kind of the link end it stands for.
  private ItemKind KindOf(CodeBoxKey box, LinkEnd end)
  {
    if (box.Key is null && box.Owner.IsComponent)
    {
      return ItemKind.Component;
    }

    if (box.Key is null && box.Owner.IsBuildUnit)
    {
      return ItemKind.BuildUnit;
    }

    if (box.Owner.IsPackageGroup)
    {
      return ItemKind.PackageGroup;
    }

    if (box.Key is null)
    {
      return ItemKind.ExternalPackage;
    }

    CodeNode? node = index.NodeOf(box.Owner, box.Key);
    if (node is null)
    {
      return end.Kind;
    }

    return SoftwareSystem.ItemKindOf(node.Kind);
  }

  // Links into external packages are left out when packages are hidden, links into the platform's
  // own libraries unless they're asked for, and, below a build unit, links to and from other build
  // units when those are hidden.
  private bool IsShownLink(Integration link)
  {
    return IsShownOwner(link.Source.CodeOwner!) && IsShownOwner(link.Target.CodeOwner!);
  }

  private bool IsShownOwner(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return IsShownBuildUnit(owner);
    }

    if (!query.ShowsExternalPackages)
    {
      return false;
    }

    return query.ShowsPlatformLibraries || !index.IsPlatform(owner);
  }

  // Every build unit is shown on a component's level and in an opened region; below a build unit or a
  // node, other build units only when they're asked for.
  private bool IsShownBuildUnit(CodeOwner owner)
  {
    CodeBoxKey? scopeBox = query.Scope.Box;
    if (scopeBox is null || scopeBox.Owner.IsRegion || query.ShowsOtherBuildUnits)
    {
      return true;
    }

    return owner == scopeBox.Owner;
  }

  // Whether an end is a node below the scope (the scope's own node doesn't count).
  private bool IsBelow(LinkEnd end, CodeBoxKey scopeBox)
  {
    if (end.CodeOwner != scopeBox.Owner || !HasNode(end))
    {
      return false;
    }

    if (scopeBox.Key is null)
    {
      return true;
    }

    return index.AncestorsOf(scopeBox.Owner, end.CodeKey!, query.Grouping).Contains(scopeBox.Key);
  }

  private bool HasNode(LinkEnd end) => index.NodeOf(end.CodeOwner!, end.CodeKey!) is not null;

  // Off a box's level, a far end in the same build unit gets its own box at the edge; one in
  // another build unit or a package ends at that owner's box, or at the outermost closed box
  // holding it when the owner is expanded. A far end that isn't found gets a stand-in box: inside its build unit's box, or at
  // the edge if the build unit is gone.
  private CodeBoxKey? PlaceOffBoxLevel(LinkEnd end, CodeBoxKey scopeBox)
  {
    CodeOwner owner = end.CodeOwner!;
    CodeBoxKey ownerBox = new CodeBoxKey(owner, null);
    bool isClosedForeignOwner = owner != scopeBox.Owner && index.Has(owner) && !query.Expanded.Contains(ownerBox);
    if (isClosedForeignOwner)
    {
      foreign.Touch(owner, null);
      return ownerBox;
    }

    if (!HasNode(end))
    {
      return PlaceMissing(end);
    }

    if (end.CodeOwner == scopeBox.Owner)
    {
      return EdgeBoxFor(end);
    }

    return TouchOutermostClosed(end);
  }

  // Off a component's level, a far end is shown as its whole build unit (at the edge) or package;
  // an expanded one shows the outermost closed box holding the far end inside it. An end that isn't
  // found in one of the component's own build units is shown at that build unit's box.
  private CodeBoxKey? PlaceOffComponentLevel(LinkEnd end)
  {
    CodeOwner owner = end.CodeOwner!;
    if (!index.Has(owner))
    {
      return GoneBuildUnitBoxFor(owner);
    }

    CodeBoxKey ownerBox = new CodeBoxKey(owner, null);
    if (shownInside.Contains(ownerBox))
    {
      return ownerBox;
    }

    if (HasNode(end) && query.Expanded.Contains(ownerBox))
    {
      return TouchOutermostClosed(end);
    }

    foreign.Touch(owner, null);
    return ownerBox;
  }

  // Notes the far end's outermost closed box (the end's own node when every box around it is
  // expanded) as touched in its expanded owner, and gives that box.
  private CodeBoxKey TouchOutermostClosed(LinkEnd end)
  {
    CodeOwner owner = end.CodeOwner!;
    IEnumerable<CodeKey> chain = index.AncestorsOf(owner, end.CodeKey!, query.Grouping).Append(end.CodeKey!);
    foreach (CodeKey key in chain)
    {
      CodeBoxKey box = new CodeBoxKey(owner, key);
      if (!query.Expanded.Contains(box))
      {
        foreign.Touch(owner, key);
        return box;
      }
    }

    foreign.Touch(owner, end.CodeKey!);
    return new CodeBoxKey(owner, end.CodeKey!);
  }

  // The pattern a line shows (null for a plain one), and whether its links were rolled up.
  private sealed record LineShape(ItemId? PatternId, bool IsRollUp);

  private CodeMapBox ForeignBoxOnComponentLevel(CodeOwner owner)
  {
    if (foreign.TouchedIn(owner).Count > 0)
    {
      return TouchedTreeBox(owner);
    }

    return OwnerBox(owner, OwnershipOf(owner), owner.IsBuildUnit);
  }

  // A build unit or package off a box's level: closed unless it's expanded and holds something.
  private CodeMapBox ForeignBoxOnBoxLevel(CodeOwner owner)
  {
    bool hasTouched = foreign.TouchedIn(owner).Count > 0 || foreign.MissingIn(owner).Count > 0;
    if (hasTouched)
    {
      return TouchedTreeBox(owner);
    }

    return OwnerBox(owner, OwnershipOf(owner), false);
  }

  // The innermost shown box holding the end's node: the node itself, or the closest box around it.
  // Every shown box is known before lines are added, so each end's box is found once per build.
  private CodeBoxKey? DeepestShownBoxOf(LinkEnd end)
  {
    if (deepestShownBoxes.TryGetValue(end, out CodeBoxKey? known))
    {
      return known;
    }

    CodeBoxKey? found = FindDeepestShownBoxOf(end);
    deepestShownBoxes[end] = found;
    return found;
  }

  private CodeBoxKey? FindDeepestShownBoxOf(LinkEnd end)
  {
    CodeOwner owner = end.CodeOwner!;
    CodeBoxKey ownerBox = new CodeBoxKey(owner, null);
    IEnumerable<CodeKey> chain = index.AncestorsOf(owner, end.CodeKey!, query.Grouping).Append(end.CodeKey!);
    foreach (CodeKey key in chain.Reverse())
    {
      CodeBoxKey box = new CodeBoxKey(owner, key);
      if (shownInside.Contains(box))
      {
        return box;
      }
    }

    if (shownInside.Contains(ownerBox))
    {
      return ownerBox;
    }

    CodeBoxKey? holder = HolderOf(owner);
    return holder is not null && shownInside.Contains(holder) ? holder : null;
  }

  // The box around a whole build unit or package: its component's, or its package group's if it's in one.
  private CodeBoxKey? HolderOf(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return ComponentBoxKey(owner.ComponentId!);
    }

    return groupsByPackageKey.TryGetValue(owner.PackageKey!, out PackageGroup? group) ? GroupBoxKey(group.Id) : null;
  }

  private CodeBoxKey? PlaceMissing(LinkEnd end)
  {
    CodeOwner owner = end.CodeOwner!;
    if (!owner.IsBuildUnit)
    {
      return null;
    }

    if (index.Has(owner))
    {
      foreign.TouchMissing(end);
      return new CodeBoxKey(owner, end.CodeKey!);
    }

    CodeBoxKey key = new CodeBoxKey(owner, end.CodeKey!);
    if (!edgeBoxes.Any(box => box.Key == key))
    {
      edgeBoxes.Add(StandInBox(end, true));
    }

    return key;
  }

  // A build unit that's gone, shown at the edge of a component's level by its ID.
  private CodeBoxKey? GoneBuildUnitBoxFor(CodeOwner owner)
  {
    if (!owner.IsBuildUnit)
    {
      return null;
    }

    CodeBoxKey key = new CodeBoxKey(owner, null);
    if (edgeBoxes.Any(box => box.Key == key))
    {
      return key;
    }

    CodeMapBox gone = new CodeMapBox(
      key,
      owner.BuildUnitId!.Value,
      BuildUnitKindLabel,
      null,
      CodeOwnership.OtherOwned,
      false,
      false,
      true,
      Array.Empty<CodeMapBox>(),
      null);

    edgeBoxes.Add(gone);
    return key;
  }

  // A line's mismatch: its far end, in a build unit, isn't in that build unit's code now. Worked
  // out on every read, so refreshing that build unit clears it.
  private CodeMismatch? MismatchOf(LinkEnd farEnd)
  {
    CodeOwner owner = farEnd.CodeOwner!;
    if (!owner.IsBuildUnit || HasNode(farEnd))
    {
      return null;
    }

    BuildUnitKey key = new BuildUnitKey(owner.ComponentId!, owner.BuildUnitId!);
    if (!index.Has(owner))
    {
      return new CodeMismatch(key, owner.BuildUnitId!.Value, null, false);
    }

    BuildUnit buildUnit = BuildUnitOf(owner);
    return new CodeMismatch(key, buildUnit.Name, buildUnit.Code?.LastGeneratedAt, true);
  }

  // A box for a node that isn't found, named from its key.
  private static CodeMapBox StandInBox(LinkEnd end, bool isAtEdge)
  {
    CodeBoxKey key = new CodeBoxKey(end.CodeOwner!, end.CodeKey!);
    string name = NameFromKey(end.CodeKey!);
    CodeNodeKind kind = end.Kind == ItemKind.Type ? CodeNodeKind.Type : CodeNodeKind.Member;
    string kindLabel = kind == CodeNodeKind.Type ? StandInTypeLabel : StandInMemberLabel;

    return new CodeMapBox(
      key,
      name,
      kindLabel,
      kind,
      CodeOwnership.OtherOwned,
      false,
      false,
      isAtEdge,
      Array.Empty<CodeMapBox>(),
      null);
  }

  // A key's text without its "X:" kind prefix, if it has one.
  private static string NameFromKey(CodeKey key)
  {
    int prefixEnd = key.Value.IndexOf(':');
    if (prefixEnd < 0)
    {
      return key.Value;
    }

    return key.Value.Substring(prefixEnd + 1);
  }

  // A member or a nested type is never shown on its own at the edge: it's shown as the outermost
  // node holding it there, and inside each holding box the user has expanded.
  private CodeBoxKey EdgeBoxFor(LinkEnd end)
  {
    CodeOwner owner = end.CodeOwner!;
    CodeNode node = index.NodeOf(owner, end.CodeKey!)!;
    List<CodeNode> chain = EdgeChainOf(owner, node);
    CodeMapBox top = AddEdgeBox(owner, chain[0]);
    (CodeMapBox placedTop, CodeBoxKey placed) = PlaceInside(owner, top, chain, 1);
    int topAt = edgeBoxes.IndexOf(top);
    edgeBoxes[topAt] = placedTop;
    return placed;
  }

  // The nodes from the outermost one shown at the edge down to the node: the types holding it, or
  // for a member in a language without types, its file.
  private List<CodeNode> EdgeChainOf(CodeOwner owner, CodeNode node)
  {
    List<CodeNode> holders = index.AncestorsOf(owner, node.Key, query.Grouping)
      .Select(key => index.NodeOf(owner, key)!)
      .SkipWhile(holder => holder.Kind != CodeNodeKind.Type)
      .ToList();
    if (holders.Count == 0 && MemberParentOf(owner, node) is CodeNode parent)
    {
      holders.Add(parent);
    }

    holders.Add(node);
    return holders;
  }

  // The box with the chain's next node placed inside it, when it's expanded, and the box the
  // chain's last node is shown at: the node's own box, or the closed box holding it.
  private (CodeMapBox Box, CodeBoxKey Placed) PlaceInside(CodeOwner owner, CodeMapBox box, List<CodeNode> chain, int next)
  {
    if (next == chain.Count || !box.IsExpanded)
    {
      return (box, box.Key);
    }

    CodeBoxKey childKey = new CodeBoxKey(owner, chain[next].Key);
    CodeMapBox? child = box.Children.FirstOrDefault(candidate => candidate.Key == childKey);
    bool isNew = child is null;
    if (child is null)
    {
      child = NodeBox(owner, chain[next], OwnershipOf(owner), false, Array.Empty<CodeMapBox>());
      child = child with { IsExpanded = child.CanExpand && query.Expanded.Contains(childKey) };
    }

    (CodeMapBox placedChild, CodeBoxKey placed) = PlaceInside(owner, child, chain, next + 1);
    List<CodeMapBox> children = isNew
      ? box.Children.Append(placedChild).ToList()
      : box.Children.Select(candidate => candidate.Key == childKey ? placedChild : candidate).ToList();
    return (box with { Children = children }, placed);
  }

  // The node holding a member in this level's grouping: its type, or its file in a language without
  // types. Null for a node that isn't a member.
  private CodeNode? MemberParentOf(CodeOwner owner, CodeNode node)
  {
    if (node.Kind != CodeNodeKind.Member)
    {
      return null;
    }

    CodeKey? parentKey = index.AncestorsOf(owner, node.Key, query.Grouping).LastOrDefault();
    if (parentKey is null)
    {
      return null;
    }

    return index.NodeOf(owner, parentKey);
  }

  // The node's box at the edge, added closed (or expanded, if it's been expanded) the first time.
  // It's outside the scope, so it's colored like another build unit's nodes (or a package's).
  private CodeMapBox AddEdgeBox(CodeOwner owner, CodeNode node)
  {
    CodeBoxKey key = new CodeBoxKey(owner, node.Key);
    CodeMapBox? existing = edgeBoxes.FirstOrDefault(box => box.Key == key);
    if (existing is not null)
    {
      return existing;
    }

    CodeMapBox box = NodeBox(owner, node, OwnershipOf(owner), true, Array.Empty<CodeMapBox>());
    bool isExpanded = box.CanExpand && query.Expanded.Contains(key);
    box = box with { IsExpanded = isExpanded };
    edgeBoxes.Add(box);
    return box;
  }

  // Another build unit or a package, expanded to show only the nodes this level's links touch,
  // each inside the nodes holding it.
  private CodeMapBox TouchedTreeBox(CodeOwner owner)
  {
    HashSet<CodeKey> shown = new HashSet<CodeKey>();
    foreach (CodeKey touched in foreign.TouchedIn(owner))
    {
      shown.Add(touched);
      shown.UnionWith(index.AncestorsOf(owner, touched, query.Grouping));
    }

    IEnumerable<CodeMapBox> standIns = foreign.MissingIn(owner).Select(end => StandInBox(end, false));
    IReadOnlyList<CodeMapBox> children = TouchedChildren(owner, null, shown).Concat(standIns).ToList();
    CodeMapBox ownerBox = OwnerBox(owner, OwnershipOf(owner), false);
    return ownerBox with { IsExpanded = true, Children = children };
  }

  private IReadOnlyList<CodeMapBox> TouchedChildren(CodeOwner owner, CodeKey? key, HashSet<CodeKey> shown)
  {
    return index.ChildrenOf(owner, key, query.Grouping)
      .Where(node => shown.Contains(node.Key))
      .Select(node => TouchedNodeBox(owner, node, shown))
      .ToList();
  }

  private CodeMapBox TouchedNodeBox(CodeOwner owner, CodeNode node, HashSet<CodeKey> shown)
  {
    CodeMapBox box = NodeBox(owner, node, OwnershipOf(owner), false, Array.Empty<CodeMapBox>());
    if (!box.CanExpand || !query.Expanded.Contains(box.Key))
    {
      return box;
    }

    IReadOnlyList<CodeMapBox> children = TouchedChildren(owner, node.Key, shown);
    return box with { IsExpanded = true, Children = children };
  }

  private CodeMapBox OwnerBox(CodeOwner owner, CodeOwnership ownership, bool isAtEdge)
  {
    CodeBoxKey key = new CodeBoxKey(owner, null);
    string kindLabel = owner.IsBuildUnit ? BuildUnitKindLabel : PackageKindLabel;

    return new CodeMapBox(
      key,
      OwnerNameOf(owner),
      kindLabel,
      null,
      ownership,
      true,
      false,
      isAtEdge,
      Array.Empty<CodeMapBox>(),
      StatusOf(owner));
  }

  // A build unit's box says when its code was last generated, why it wasn't found, and whether
  // it's marked new; a package's says nothing.
  private BuildUnitStatus? StatusOf(CodeOwner owner)
  {
    if (!owner.IsBuildUnit)
    {
      return null;
    }

    BuildUnit buildUnit = BuildUnitOf(owner);
    BuildUnitKey key = new BuildUnitKey(buildUnit.ComponentId, buildUnit.Id);
    bool isMarkedNew = markedNew.Contains(key);
    return new BuildUnitStatus(buildUnit.Code?.LastGeneratedAt, buildUnit.Code?.CodeProblem, isMarkedNew);
  }

  private string OwnerNameOf(CodeOwner owner) => CodePaths.OwnerNameOf(system, owner);

  private BuildUnit BuildUnitOf(CodeOwner owner)
  {
    return system.Components
      .SelectMany(component => component.BuildUnits)
      .First(buildUnit => buildUnit.ComponentId == owner.ComponentId && buildUnit.Id == owner.BuildUnitId);
  }

  // The scope's own build unit is the one viewed; a package viewed is still outside the system.
  private static CodeOwnership ScopeOwnershipOf(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return CodeOwnership.Viewed;
    }

    return CodeOwnership.External;
  }

  private static CodeOwnership OwnershipOf(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return CodeOwnership.OtherOwned;
    }

    return CodeOwnership.External;
  }

  private CodeMapBox NodeBox(
    CodeOwner owner,
    CodeNode node,
    CodeOwnership ownership,
    bool isAtEdge,
    IReadOnlyList<CodeMapBox> children)
  {
    CodeBoxKey key = new CodeBoxKey(owner, node.Key);
    bool canExpand = node.Kind != CodeNodeKind.Member;
    CodeBaseTypes? baseTypes = BaseTypesOf(owner, node);
    bool hasFlow = owner.IsBuildUnit && node.Flow is not null;

    return new CodeMapBox(
      key,
      node.Name,
      node.KindLabel,
      node.Kind,
      ownership,
      canExpand,
      false,
      isAtEdge,
      children,
      null,
      baseTypes,
      HasFlow: hasFlow,
      Description: node.Description,
      Details: node.Details);
  }

  // A type's base types are shown whether or not their packages are, so the box always says what
  // it's built on.
  private CodeBaseTypes? BaseTypesOf(CodeOwner owner, CodeNode node)
  {
    if (node.Kind != CodeNodeKind.Type)
    {
      return null;
    }

    List<string> inherits = new List<string>();
    List<string> implements = new List<string>();
    foreach (Integration link in index.BaseTypeLinksOf(owner, node.Key))
    {
      string name = TargetNameOf(link.Target);
      if (link.PatternId == IntegrationCatalog.InheritsId)
      {
        inherits.Add(name);
      }
      else
      {
        implements.Add(name);
      }
    }

    if (inherits.Count == 0 && implements.Count == 0)
    {
      return null;
    }

    return new CodeBaseTypes(inherits, implements);
  }

  // The far end's name, or its key's text when its code doesn't have it.
  private string TargetNameOf(LinkEnd end)
  {
    CodeNode? node = index.NodeOf(end.CodeOwner!, end.CodeKey!);
    if (node is null)
    {
      return NameFromKey(end.CodeKey!);
    }

    return node.Name;
  }
}
