using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Works out what one code level of the map shows. Below a build unit, package or node: the
/// scope's children in the system's grouping, boxes at the edge for far ends elsewhere in the same
/// build unit (a member shown as its nearest parent, never on its own), and the other build units and packages the level's links reach: closed, or holding
/// only the nodes those links touch when expanded, each of those closed until it's expanded too. On a component's level: its build units, the packages their code
/// uses, and build units of other components at the edge. Links are rolled up to the nearest shown
/// boxes, one line per pair and pattern with a count. Read only; it changes nothing.
/// </summary>
public sealed class CodeMapBuilder
{
  /// <summary>The label shown above a build unit's name on a code level.</summary>
  public const string BuildUnitKindLabel = "«build unit»";

  /// <summary>The label shown above an external package's name on a code level.</summary>
  public const string PackageKindLabel = "«external package»";

  /// <summary>The label of a stand-in for a type that isn't found in its build unit's code.</summary>
  public const string StandInTypeLabel = "«type not found»";

  /// <summary>The label of a stand-in for a member that isn't found in its build unit's code.</summary>
  public const string StandInMemberLabel = "«member not found»";

  private readonly SoftwareSystem system;
  private readonly CodeIndex index;
  private readonly CodeMapQuery query;
  private readonly IReadOnlyCollection<BuildUnitKey> markedNew;
  private readonly HashSet<CodeBoxKey> shownInside = new HashSet<CodeBoxKey>();
  private readonly List<CodeMapBox> edgeBoxes = new List<CodeMapBox>();
  private readonly ForeignCode foreign = new ForeignCode();
  private readonly LineTally lines = new LineTally();

  private CodeMapBuilder(
    SoftwareSystem system,
    CodeIndex index,
    CodeMapQuery query,
    IReadOnlyCollection<BuildUnitKey> markedNew)
  {
    this.system = system;
    this.index = index;
    this.query = query;
    this.markedNew = markedNew;
  }

  /// <summary>
  /// The code level a query asks for.
  /// </summary>
  /// <exception cref="DomainRuleException">The scope's component, build unit, package or node isn't there.</exception>
  public static CodeMap Build(
    SoftwareSystem system,
    CodeIndex index,
    CodeMapQuery query,
    IReadOnlyCollection<BuildUnitKey> markedNew)
  {
    CodeMapBuilder builder = new CodeMapBuilder(system, index, query, markedNew);
    if (query.Scope.ComponentId is not null)
    {
      return builder.BuildComponentLevel(query.Scope.ComponentId);
    }

    return builder.BuildBoxLevel(query.Scope.Box!);
  }

  private CodeMap BuildBoxLevel(CodeBoxKey scopeBox)
  {
    RequireScope(scopeBox);

    List<CodeMapBox> boxes = ChildBoxesOf(scopeBox.Owner, scopeBox.Key);
    CodeOwner[] owners = { scopeBox.Owner };
    AddLines(owners, end => IsBelow(end, scopeBox), end => PlaceOffBoxLevel(end, scopeBox));

    IEnumerable<CodeMapBox> foreignBoxes = foreign.Owners.Select(ForeignBoxOnBoxLevel);
    List<CodeMapBox> allBoxes = boxes
      .Concat(edgeBoxes)
      .Concat(foreignBoxes)
      .Select(box => box with { Distance = DistanceOnBoxLevel(box, scopeBox.Owner) })
      .ToList();

    return new CodeMap(allBoxes, lines.All(), PathTo(scopeBox));
  }

  private CodeMap BuildComponentLevel(ItemId componentId)
  {
    Component component = system.Components.FirstOrDefault(candidate => candidate.Id == componentId)
      ?? throw new DomainRuleException($"There's no component with the ID \"{componentId}\".");

    List<CodeOwner> owners = component.BuildUnits
      .Select(buildUnit => CodeOwner.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id))
      .ToList();

    List<CodeMapBox> boxes = owners.Select(ViewedOwnerBox).ToList();
    AddLines(owners, end => owners.Contains(end.CodeOwner!) && HasNode(end), PlaceOffComponentLevel);
    AddSavedLinks(componentId, owners);

    IEnumerable<CodeMapBox> foreignBoxes = foreign.Owners.Select(ForeignBoxOnComponentLevel);
    List<CodeMapBox> allBoxes = boxes
      .Concat(foreignBoxes)
      .Select(box => box with { Distance = DistanceOnComponentLevel(box.Key.Owner, componentId) })
      .ToList();
    return new CodeMap(allBoxes, lines.All(), Array.Empty<CodeCrumb>());
  }

  // Every saved link from one of the component's build units to a build unit gets a line between
  // their boxes; a build unit in another component is shown at the edge, as code links show it.
  private void AddSavedLinks(ItemId componentId, IReadOnlyCollection<CodeOwner> owners)
  {
    IEnumerable<Integration> savedLinks = system.Integrations
      .Where(link => link.Source.Kind == ItemKind.BuildUnit && link.Source.ComponentId == componentId)
      .Where(link => link.Target.Kind == ItemKind.BuildUnit);

    foreach (Integration link in savedLinks)
    {
      CodeOwner source = CodeOwner.ForBuildUnit(link.Source.ComponentId!, link.Source.Id!);
      CodeOwner target = CodeOwner.ForBuildUnit(link.Target.ComponentId!, link.Target.Id!);
      if (!owners.Contains(target))
      {
        foreign.Touch(target, null);
      }

      CodeBoxKey from = new CodeBoxKey(source, null);
      CodeBoxKey to = new CodeBoxKey(target, null);
      lines.AddSaved(from, to, link);
    }
  }

  // Below a box, its own nodes are in the scope, and the rest of its build unit (or package) at the
  // edge is just outside it; other owners are as far as the system's tree puts them.
  private static ScopeDistance DistanceOnBoxLevel(CodeMapBox box, CodeOwner scopeOwner)
  {
    CodeOwner owner = box.Key.Owner;
    if (owner == scopeOwner && box.IsAtEdge)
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
    if (owner.IsBuildUnit)
    {
      return ScopeDistance.OtherComponent;
    }

    return ScopeDistance.OutsideSystem;
  }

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

  // A build unit of the component shown, holding its top groups when it's expanded.
  private CodeMapBox ViewedOwnerBox(CodeOwner owner)
  {
    CodeMapBox box = OwnerBox(owner, CodeOwnership.Viewed, false);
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
      lines.Add(from, to, shape.PatternId, shape.IsRollUp, step, link.PatternId, mismatch);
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
    if (box.Key is null && box.Owner.IsBuildUnit)
    {
      return ItemKind.BuildUnit;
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

  // Every build unit is shown on a component's level; below a build unit or a node, other build
  // units only when they're asked for.
  private bool IsShownBuildUnit(CodeOwner owner)
  {
    CodeBoxKey? scopeBox = query.Scope.Box;
    if (scopeBox is null || query.ShowsOtherBuildUnits)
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
  // an expanded package shows the outermost closed box holding the far end inside it.
  private CodeBoxKey? PlaceOffComponentLevel(LinkEnd end)
  {
    CodeOwner owner = end.CodeOwner!;
    if (!index.Has(owner))
    {
      return GoneBuildUnitBoxFor(owner);
    }

    CodeBoxKey ownerBox = new CodeBoxKey(owner, null);
    if (!owner.IsBuildUnit && HasNode(end) && query.Expanded.Contains(ownerBox))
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
  private CodeBoxKey? DeepestShownBoxOf(LinkEnd end)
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

    return null;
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

  // A member is never shown on its own: at the edge, it's shown as its nearest parent, and inside
  // that parent once the parent is expanded.
  private CodeBoxKey EdgeBoxFor(LinkEnd end)
  {
    CodeOwner owner = end.CodeOwner!;
    CodeNode node = index.NodeOf(owner, end.CodeKey!)!;
    CodeNode? parent = MemberParentOf(owner, node);
    if (parent is null)
    {
      return AddEdgeBox(owner, node).Key;
    }

    CodeMapBox parentBox = AddEdgeBox(owner, parent);
    if (!parentBox.IsExpanded)
    {
      return parentBox.Key;
    }

    CodeBoxKey memberKey = new CodeBoxKey(owner, node.Key);
    if (parentBox.Children.Any(child => child.Key == memberKey))
    {
      return memberKey;
    }

    CodeMapBox memberBox = NodeBox(owner, node, OwnershipOf(owner), false, Array.Empty<CodeMapBox>());
    List<CodeMapBox> children = parentBox.Children.Append(memberBox).ToList();
    int parentAt = edgeBoxes.IndexOf(parentBox);
    edgeBoxes[parentAt] = parentBox with { Children = children };
    return memberKey;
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

  // The build unit or package, then each node holding the scope's node, then the node.
  private IReadOnlyList<CodeCrumb> PathTo(CodeBoxKey box)
  {
    CodeBoxKey ownerBox = new CodeBoxKey(box.Owner, null);
    List<CodeCrumb> path = new List<CodeCrumb> { new CodeCrumb(OwnerNameOf(box.Owner), CodeScope.ForBox(ownerBox)) };
    if (box.Key is null)
    {
      return path;
    }

    IEnumerable<CodeKey> keys = index.AncestorsOf(box.Owner, box.Key, query.Grouping).Append(box.Key);
    foreach (CodeKey key in keys)
    {
      CodeNode node = index.NodeOf(box.Owner, key)!;
      CodeBoxKey nodeBox = new CodeBoxKey(box.Owner, key);
      path.Add(new CodeCrumb(node.Name, CodeScope.ForBox(nodeBox)));
    }

    return path;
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

  private string OwnerNameOf(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return BuildUnitOf(owner).Name;
    }

    return system.ExternalPackages.First(package => package.Key == owner.PackageKey).Name;
  }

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
      baseTypes);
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
