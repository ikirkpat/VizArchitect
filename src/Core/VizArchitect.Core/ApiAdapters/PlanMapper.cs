using VizArchitect.Core.Api;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Maps plans and their change lists to the DTOs front ends read.
/// </summary>
public static class PlanMapper
{
  /// <summary>
  /// A plan's details as front ends read them, for a system whose folder is
  /// <paramref name="systemFolder"/> (null for a system never saved).
  /// </summary>
  public static PlanDto ToDto(Plan plan, string? systemFolder)
  {
    PlanRef planRef = ToRef(plan.Place);
    string? filePath = plan.Place.FullPathIn(systemFolder);
    bool isRecent = !plan.Place.IsInPlansFolder;

    return new PlanDto(
      plan.Id,
      plan.Title,
      plan.Description,
      plan.Links,
      plan.CreatedAt,
      plan.UpdatedAt,
      planRef,
      filePath,
      isRecent);
  }

  /// <summary>
  /// Where a plan's file is, in the Api's terms.
  /// </summary>
  public static PlanRef ToRef(PlanPlace place)
  {
    if (place.IsInPlansFolder)
    {
      return PlanRef.ForPlansFolder(place.FileName);
    }

    return PlanRef.ForFile(place.FilePath!);
  }

  /// <summary>
  /// Where a plan's file is, from the Api's terms.
  /// </summary>
  public static PlanPlace ToDomain(PlanRef plan)
  {
    if (plan.FilePath is not null)
    {
      return PlanPlace.AtFile(plan.FilePath);
    }

    return PlanPlace.InPlansFolder(plan.PlansFolderFileName!);
  }

  /// <summary>
  /// An item's statuses under the open plan, or null with no plan open.
  /// </summary>
  public static PlanStatusDto? ToDto(PlanStatusSet? status)
  {
    if (status is null)
    {
      return null;
    }

    return new PlanStatusDto(status.Statuses, status.Problem);
  }

  /// <summary>
  /// A plan's change tree as front ends read it, with where to go for each entry.
  /// </summary>
  /// <param name="tree">The tree, from <see cref="PlannedSystem.ChangeTree"/>.</param>
  /// <param name="shown">The shown system the tree was built from.</param>
  public static IReadOnlyList<PlanChangeDto> ToDto(IReadOnlyList<PlanChangeNode> tree, SoftwareSystem shown)
  {
    return tree.Select(node => ToDto(node, shown)).ToList();
  }

  /// <summary>
  /// An item a plan can change, in the Api's terms.
  /// </summary>
  public static Api.PlanItemRef ToRef(Planning.PlanItemRef item)
  {
    if (item.Link is not null)
    {
      return Api.PlanItemRef.ForLink(SystemMapper.ToRef(item.Link));
    }

    if (item.IsFlowStep)
    {
      return Api.PlanItemRef.ForFlowStep(CodeBoxRef.ForNode(SystemMapper.ToRef(item.CodeOwner!), item.CodeKey!), item.StepKey!);
    }

    if (BoxOf(item) is CodeBoxRef box)
    {
      return Api.PlanItemRef.ForBox(item.Kind, box);
    }

    return item.Kind switch
    {
      ItemKind.System => Api.PlanItemRef.ForSystem(item.Id!),
      ItemKind.Component => Api.PlanItemRef.ForComponent(item.Id!),
      ItemKind.BuildUnit => Api.PlanItemRef.ForBuildUnit(item.ComponentId!, item.Id!),
      ItemKind.PackageGroup => Api.PlanItemRef.ForPackageGroup(item.Id!),
      ItemKind.PackageGroupMember => Api.PlanItemRef.ForPackageMembership(item.PackageName!),
      _ => Api.PlanItemRef.ForExternalSystem(item.Id!),
    };
  }

  /// <summary>
  /// An item a plan can change, in Core's terms: the reverse of <see cref="ToRef(Planning.PlanItemRef)"/>.
  /// </summary>
  public static Planning.PlanItemRef ToDomain(Api.PlanItemRef item)
  {
    if (item.Link is IntegrationRef link)
    {
      return Planning.PlanItemRef.ForLink(SystemMapper.ToDomain(link));
    }

    if (item.StepKey is string stepKey && item.Box is CodeBoxRef member)
    {
      return Planning.PlanItemRef.ForFlowStep(SystemMapper.ToDomain(member.Owner), member.Key!, stepKey);
    }

    if (item.Box is CodeBoxRef box)
    {
      return BoxItemOf(item.Kind, box);
    }

    return item.Kind switch
    {
      ItemKind.System => Planning.PlanItemRef.ForSystem(item.Id!),
      ItemKind.Component => Planning.PlanItemRef.ForComponent(item.Id!),
      ItemKind.BuildUnit => Planning.PlanItemRef.ForBuildUnit(item.ComponentId!, item.Id!),
      ItemKind.PackageGroup => Planning.PlanItemRef.ForPackageGroup(item.Id!),
      ItemKind.PackageGroupMember => Planning.PlanItemRef.ForPackageMembership(item.PackageName!),
      _ => Planning.PlanItemRef.ForExternalSystem(item.Id!),
    };
  }

  /// <summary>
  /// The statuses of the item at <paramref name="shownPlace"/> under <paramref name="planned"/>,
  /// or null with no plan open.
  /// </summary>
  /// <param name="planned">The system as the open plan shows it, or null with no plan open.</param>
  /// <param name="shownPlace">Where the item is in the shown system.</param>
  public static PlanStatusDto? StatusOf(PlannedSystem? planned, Planning.PlanItemRef shownPlace)
  {
    return ToDto(planned?.StatusOf(shownPlace));
  }

  private static PlanChangeDto ToDto(PlanChangeNode node, SoftwareSystem shown)
  {
    Planning.PlanItemRef jumpTo = node.Item;
    if (node.Item.Link is not null)
    {
      jumpTo = Planning.PlanItemRef.ForEnd(node.Item.Link.Source);
    }

    PlanStatusDto status = new PlanStatusDto(node.Status.Statuses, node.Status.Problem);
    List<PlanChangeDto> children = node.Children.Select(child => ToDto(child, shown)).ToList();
    Api.PlanItemRef? follows = node.Follows is null ? null : ToRef(node.Follows);
    Api.PlanItemRef item = ToRef(node.Item);
    CodeScopeRef? level = LevelOf(jumpTo, shown);
    CodeBoxRef? box = BoxOf(jumpTo);
    return new PlanChangeDto(item, node.Name, node.KindLabel, status, node.What, level, box, children, follows, node.IsOwnChange);
  }

  // The level an item is drawn on: a build unit's component, a code item's parent, or none (the
  // system's level) for the rest.
  private static CodeScopeRef? LevelOf(Planning.PlanItemRef item, SoftwareSystem shown)
  {
    if (item.Kind == ItemKind.BuildUnit)
    {
      return CodeScopeRef.ForComponent(item.ComponentId!);
    }

    if (!item.IsCodeNode || item.ParentOf(shown) is not Planning.PlanItemRef parent)
    {
      return null;
    }

    CodeOwnerRef owner = SystemMapper.ToRef(item.CodeOwner!);
    CodeBoxRef parentBox = parent.IsCodeNode ? CodeBoxRef.ForNode(owner, parent.CodeKey!) : CodeBoxRef.ForOwner(owner);
    return CodeScopeRef.ForBox(parentBox);
  }

  // A box: a code node, or the package, build unit, package group or component that owns code.
  private static Planning.PlanItemRef BoxItemOf(ItemKind kind, CodeBoxRef box)
  {
    if (box.Key is CodeKey key)
    {
      return Planning.PlanItemRef.ForCode(kind, SystemMapper.ToDomain(box.Owner), key);
    }

    if (box.Owner.PackageKey is string packageKey)
    {
      return Planning.PlanItemRef.ForPackage(packageKey);
    }

    if (box.Owner.BuildUnit is BuildUnitRef buildUnit)
    {
      return Planning.PlanItemRef.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
    }

    if (box.Owner.PackageGroupId is ItemId groupId)
    {
      return Planning.PlanItemRef.ForPackageGroup(groupId);
    }

    return Planning.PlanItemRef.ForComponent(box.Owner.ComponentId!);
  }

  // The code box of a code item or package; null for anything else.
  private static CodeBoxRef? BoxOf(Planning.PlanItemRef item)
  {
    if (item.CodeOwner is null || item.Link is not null)
    {
      return null;
    }

    CodeOwnerRef owner = SystemMapper.ToRef(item.CodeOwner);
    return item.CodeKey is null ? CodeBoxRef.ForOwner(owner) : CodeBoxRef.ForNode(owner, item.CodeKey);
  }
}
