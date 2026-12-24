using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Names one item a plan changes: the system, a component, a build unit, an external system, an
/// external package, a package group, a package's membership of a group, a code node, a step of a member's method flow, or a link. A plan entry names its item by where the merge finds
/// it once the entries of the items holding it are applied: for a changed item, its parent as
/// planned and its own ID or key as it is now; for an added item, its new place.
/// </summary>
public sealed record PlanItemRef
{
  /// <summary>
  /// How a plan records a code node's parent: by namespace, C#'s own grouping. C# is the only
  /// language today, and no language adapter reaches the plan rules in the domain.
  /// </summary>
  public const CodeGrouping RecordedGrouping = CodeGrouping.Namespace;

  private PlanItemRef(
    ItemKind kind,
    ItemId? componentId,
    ItemId? id,
    CodeOwner? codeOwner,
    CodeKey? codeKey,
    Integration? link,
    string? stepKey = null,
    string? packageName = null)
  {
    Kind = kind;
    ComponentId = componentId;
    Id = id;
    CodeOwner = codeOwner;
    CodeKey = codeKey;
    Link = link;
    StepKey = stepKey;
    PackageName = packageName;
  }

  /// <summary>What kind of item it is. A link has its source's kind.</summary>
  public ItemKind Kind { get; }

  /// <summary>The component a build unit is in; null for any other kind.</summary>
  public ItemId? ComponentId { get; }

  /// <summary>The item's own ID: the system's, a component's, a build unit's or an external system's.</summary>
  public ItemId? Id { get; }

  /// <summary>The build unit or package holding a code node, or the package itself.</summary>
  public CodeOwner? CodeOwner { get; }

  /// <summary>A code node's key, or the key of the member a flow step is in; null for any other kind.</summary>
  public CodeKey? CodeKey { get; }

  /// <summary>A flow step's key in its member's flow; null for any other kind.</summary>
  public string? StepKey { get; }

  /// <summary>The link, made by hand or found in code alike; null for any other kind.</summary>
  public Integration? Link { get; }

  /// <summary>The package whose group membership it names, by name; null for any other kind.</summary>
  public string? PackageName { get; }

  /// <summary>Whether it names a link.</summary>
  public bool IsLink => Link is not null;

  /// <summary>Whether it names a code node.</summary>
  public bool IsCodeNode => CodeKey is not null && Link is null && StepKey is null;

  /// <summary>Whether it names a step of a member's method flow.</summary>
  public bool IsFlowStep => StepKey is not null;

  /// <summary>
  /// The open system, by its ID.
  /// </summary>
  public static PlanItemRef ForSystem(ItemId id) => new PlanItemRef(ItemKind.System, null, id, null, null, null);

  /// <summary>
  /// The component with this ID.
  /// </summary>
  public static PlanItemRef ForComponent(ItemId id) => new PlanItemRef(ItemKind.Component, null, id, null, null, null);

  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static PlanItemRef ForBuildUnit(ItemId componentId, ItemId id)
  {
    return new PlanItemRef(ItemKind.BuildUnit, componentId, id, null, null, null);
  }

  /// <summary>
  /// The external system with this ID.
  /// </summary>
  public static PlanItemRef ForExternalSystem(ItemId id) => new PlanItemRef(ItemKind.ExternalSystem, null, id, null, null, null);

  /// <summary>
  /// The external package with this key.
  /// </summary>
  public static PlanItemRef ForPackage(string key)
  {
    CodeOwner owner = Systems.CodeOwner.ForPackage(key);
    return new PlanItemRef(ItemKind.ExternalPackage, null, null, owner, null, null);
  }

  /// <summary>
  /// The item this owner names.
  /// </summary>
  public static PlanItemRef ForOwner(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return ForBuildUnit(owner.ComponentId!, owner.BuildUnitId!);
    }

    if (owner.IsComponent)
    {
      return ForComponent(owner.ComponentId!);
    }

    if (owner.IsPackageGroup)
    {
      return ForPackageGroup(owner.PackageGroupId!);
    }

    if (owner.IsExternalSystem)
    {
      return ForExternalSystem(owner.ExternalSystemId!);
    }

    if (owner.IsSystem)
    {
      return ForSystem(owner.SystemId!);
    }

    return ForPackage(owner.PackageKey!);
  }

  /// <summary>
  /// The package group with this ID.
  /// </summary>
  public static PlanItemRef ForPackageGroup(ItemId id) => new PlanItemRef(ItemKind.PackageGroup, null, id, null, null, null);

  /// <summary>
  /// Which group the package with this name is in.
  /// </summary>
  public static PlanItemRef ForPackageMembership(string packageName)
  {
    return new PlanItemRef(ItemKind.PackageGroupMember, null, null, null, null, null, packageName: packageName);
  }

  /// <summary>
  /// The code node with this key, held by this build unit or package.
  /// </summary>
  /// <param name="kind">The node's kind of item (<see cref="SoftwareSystem.ItemKindOf"/>).</param>
  /// <param name="owner">The build unit or package holding it.</param>
  /// <param name="key">Its key.</param>
  public static PlanItemRef ForCode(ItemKind kind, CodeOwner owner, CodeKey key)
  {
    return new PlanItemRef(kind, null, null, owner, key, null);
  }

  /// <summary>
  /// The step with this key in the method flow of the member with that key.
  /// </summary>
  /// <param name="owner">The build unit or package holding the member.</param>
  /// <param name="member">The member's key.</param>
  /// <param name="key">The step's key in the member's flow.</param>
  public static PlanItemRef ForFlowStep(CodeOwner owner, CodeKey member, string key)
  {
    return new PlanItemRef(ItemKind.FlowStep, null, null, owner, member, null, key);
  }

  /// <summary>
  /// The link, whether it was made by hand or found in code.
  /// </summary>
  public static PlanItemRef ForLink(Integration link)
  {
    Integration plain = link with { IsFromCode = false };
    return new PlanItemRef(link.Source.Kind, null, null, null, null, plain);
  }

  /// <summary>
  /// The item at one end of a link.
  /// </summary>
  public static PlanItemRef ForEnd(LinkEnd end)
  {
    if (end.IsCode)
    {
      return ForCode(end.Kind, end.CodeOwner!, end.CodeKey!);
    }

    if (end.Kind == ItemKind.BuildUnit)
    {
      return ForBuildUnit(end.ComponentId!, end.Id!);
    }

    if (end.Kind == ItemKind.ExternalSystem)
    {
      return ForExternalSystem(end.Id!);
    }

    return ForSystem(end.Id!);
  }

  /// <summary>
  /// The item holding this one in the system, with code nodes held as the plan records them (by
  /// namespace, C#'s own grouping), or null for the system itself. A link is held by its source.
  /// </summary>
  /// <param name="system">The system the item is in.</param>
  public PlanItemRef? ParentOf(SoftwareSystem system) => ParentOf(system, RecordedGrouping);

  /// <summary>
  /// The item holding this one in the system, as a map grouped this way shows it, or null for the
  /// system itself. A link is held by its source.
  /// </summary>
  /// <param name="system">The system the item is in.</param>
  /// <param name="grouping">How build units' code is grouped.</param>
  public PlanItemRef? ParentOf(SoftwareSystem system, CodeGrouping grouping)
  {
    if (Link is not null)
    {
      return ForEnd(Link.Source);
    }

    if (StepKey is not null)
    {
      return MemberOfStep;
    }

    if (CodeKey is not null)
    {
      return CodeParentOf(system, grouping);
    }

    if (Kind == ItemKind.System)
    {
      return null;
    }

    if (Kind == ItemKind.BuildUnit)
    {
      return ForComponent(ComponentId!);
    }

    if (Kind == ItemKind.PackageGroupMember && system.GroupOfPackage(PackageName!) is PackageGroup group)
    {
      return ForPackageGroup(group.Id);
    }

    return ForSystem(system.Id);
  }

  /// <summary>
  /// Whether this item is inside the other, at any depth.
  /// </summary>
  /// <param name="other">The item that might hold it.</param>
  /// <param name="system">The system both are in.</param>
  /// <param name="grouping">How build units' code is grouped; as the plan records it if not given.</param>
  public bool IsInside(PlanItemRef other, SoftwareSystem system, CodeGrouping grouping = RecordedGrouping)
  {
    PlanItemRef? parent = ParentOf(system, grouping);
    while (parent is not null)
    {
      if (parent == other)
      {
        return true;
      }

      parent = parent.ParentOf(system, grouping);
    }

    return false;
  }

  /// <summary>
  /// The same item with each parent it names put through <paramref name="map"/>: a build unit's
  /// component, a code item's build unit, and a link's two ends. Its own ID stays.
  /// </summary>
  public PlanItemRef WithParents(Func<PlanItemRef, PlanItemRef> map)
  {
    if (Link is not null)
    {
      LinkEnd source = map(ForEnd(Link.Source)).ToEnd();
      LinkEnd target = map(ForEnd(Link.Target)).ToEnd();
      return ForLink(Link with { Source = source, Target = target });
    }

    if (StepKey is not null)
    {
      PlanItemRef member = map(MemberOfStep);
      return ForFlowStep(member.CodeOwner!, member.CodeKey!, StepKey);
    }

    if (CodeKey is not null && CodeOwner!.IsBuildUnit)
    {
      PlanItemRef buildUnit = map(ForBuildUnit(CodeOwner.ComponentId!, CodeOwner.BuildUnitId!));
      CodeOwner owner = Systems.CodeOwner.ForBuildUnit(buildUnit.ComponentId!, buildUnit.Id!);
      return ForCode(Kind, owner, CodeKey);
    }

    if (CodeKey is not null)
    {
      PlanItemRef package = map(ForPackage(CodeOwner!.PackageKey!));
      return ForCode(Kind, package.CodeOwner!, CodeKey);
    }

    if (Kind == ItemKind.BuildUnit)
    {
      ItemId componentId = map(ForComponent(ComponentId!)).Id!;
      return ForBuildUnit(componentId, Id!);
    }

    return this;
  }

  /// <summary>
  /// The same item with another ID of its own: a component, build unit, external system or the
  /// system.
  /// </summary>
  public PlanItemRef WithId(ItemId id) => new PlanItemRef(Kind, ComponentId, id, CodeOwner, CodeKey, Link, StepKey, PackageName);

  /// <summary>
  /// The same item under a new key written as text: a code item's key, a package's key, or the
  /// ID of any other item.
  /// </summary>
  public PlanItemRef WithKeyText(string text)
  {
    if (StepKey is not null)
    {
      return ForFlowStep(CodeOwner!, CodeKey!, text);
    }

    if (CodeKey is not null)
    {
      return ForCode(Kind, CodeOwner!, CodeKey.Parse(text));
    }

    if (Kind == ItemKind.ExternalPackage)
    {
      return ForPackage(text);
    }

    return WithId(ItemId.Parse(text));
  }

  /// <summary>
  /// The same item named with <paramref name="to"/> wherever it names <paramref name="from"/>, as
  /// itself or as a parent at any depth.
  /// </summary>
  public PlanItemRef Rekeyed(PlanItemRef from, PlanItemRef to)
  {
    PlanItemRef Swap(PlanItemRef place) => place == from ? to : place.WithParents(Swap);

    return Swap(this);
  }

  /// <summary>
  /// Whether this item sits inside <paramref name="parent"/> at any depth, judged from the names
  /// alone: a build unit in its component, a code item in its build unit or component, and a link
  /// at or inside either end.
  /// </summary>
  public bool IsUnder(PlanItemRef parent)
  {
    if (Link is not null)
    {
      return IsAtOrUnder(ForEnd(Link.Source), parent) || IsAtOrUnder(ForEnd(Link.Target), parent);
    }

    if (StepKey is not null)
    {
      return IsAtOrUnder(MemberOfStep, parent);
    }

    if (CodeKey is not null && CodeOwner!.IsBuildUnit)
    {
      PlanItemRef buildUnit = ForBuildUnit(CodeOwner.ComponentId!, CodeOwner.BuildUnitId!);
      return IsAtOrUnder(buildUnit, parent);
    }

    if (CodeKey is not null)
    {
      return ForPackage(CodeOwner!.PackageKey!) == parent;
    }

    return Kind == ItemKind.BuildUnit && parent.Kind == ItemKind.Component && !parent.IsLink && ComponentId == parent.Id;
  }

  /// <summary>
  /// The link end for this item: a system, build unit, external system, type or member.
  /// </summary>
  public LinkEnd ToEnd()
  {
    if (CodeKey is not null)
    {
      return LinkEnd.ForCode(Kind, CodeOwner!, CodeKey);
    }

    return Kind switch
    {
      ItemKind.BuildUnit => LinkEnd.ForBuildUnit(ComponentId!, Id!),
      ItemKind.ExternalSystem => LinkEnd.ForExternalSystem(Id!),
      _ => LinkEnd.ForSystem(Id!),
    };
  }

  // The member a flow step is in.
  private PlanItemRef MemberOfStep => ForCode(ItemKind.Member, CodeOwner!, CodeKey!);

  private static bool IsAtOrUnder(PlanItemRef item, PlanItemRef parent) => item == parent || item.IsUnder(parent);

  private PlanItemRef CodeParentOf(SoftwareSystem system, CodeGrouping grouping)
  {
    CodeNode? node = system.CodeNodeOf(CodeOwner!, CodeKey!);
    CodeKey? parentKey = node?.ParentIn(grouping);
    if (parentKey is not null)
    {
      CodeNode parentNode = system.CodeNodeOf(CodeOwner!, parentKey)!;
      ItemKind parentKind = SoftwareSystem.ItemKindOf(parentNode.Kind);
      return ForCode(parentKind, CodeOwner!, parentKey);
    }

    if (CodeOwner!.IsBuildUnit)
    {
      return ForBuildUnit(CodeOwner.ComponentId!, CodeOwner.BuildUnitId!);
    }

    return ForPackage(CodeOwner.PackageKey!);
  }
}
