using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Names map boxes the way a plan names its items, for Revert Change, and boxes and lines the way
/// a comment names what it's on.
/// </summary>
public static class PlanItemRefs
{
  /// <summary>
  /// The item a code box is: a code node of its kind, the package, build unit or component that
  /// owns code, a package group, or a region.
  /// </summary>
  /// <param name="box">The box.</param>
  /// <param name="kind">The code node's kind; unused for a box with no code key.</param>
  public static PlanItemRef OfCodeBox(CodeBoxRef box, CodeNodeKind? kind)
  {
    if (box.Key is not null)
    {
      return PlanItemRef.ForBox(ItemKindOf(kind), box);
    }

    if (box.Owner.PackageKey is not null)
    {
      return PlanItemRef.ForBox(ItemKind.ExternalPackage, box);
    }

    if (box.Owner.BuildUnit is BuildUnitRef buildUnit)
    {
      return PlanItemRef.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
    }

    if (box.Owner.PackageGroupId is ItemId groupId)
    {
      return PlanItemRef.ForPackageGroup(groupId);
    }

    if (box.Owner.RegionId is ItemId regionId)
    {
      return PlanItemRef.ForRegion(regionId);
    }

    if (box.Owner.ExternalSystemId is ItemId externalSystemId)
    {
      return PlanItemRef.ForExternalSystem(externalSystemId);
    }

    return PlanItemRef.ForComponent(box.Owner.ComponentId!);
  }

  /// <summary>
  /// What a comment on a box is on: a method flow's member at the top, or the member a member use
  /// uses; otherwise the item the level names the box by, or, for a code box it doesn't name, its
  /// code item. Null for a box nothing can name.
  /// </summary>
  /// <param name="box">The box.</param>
  /// <param name="itemOnLevel">The item the level names the box by, if any.</param>
  public static NoteTargetRef? NoteTargetOf(MapBoxViewModel box, PlanItemRef? itemOnLevel)
  {
    if (box.FlowNode is FlowNodeDto node && node.Box is CodeBoxRef member && (node.Kind == FlowNodeKind.MemberUse || node.Step is null))
    {
      PlanItemRef memberItem = PlanItemRef.ForBox(ItemKind.Member, member);
      return NoteTargetRef.ForItem(memberItem);
    }

    if (itemOnLevel is PlanItemRef item)
    {
      return NoteTargetRef.ForItem(item);
    }

    if (box.Node is CodeBoxRef codeBox)
    {
      PlanItemRef codeItem = OfCodeBox(codeBox, box.CodeKind);
      return NoteTargetRef.ForItem(codeItem);
    }

    return null;
  }

  /// <summary>
  /// What a comment on a line is on: the items of its two boxes and the pattern its label names;
  /// no pattern when none has that name.
  /// </summary>
  public static NoteLineRef NoteLineOf(MapLineViewModel line, PlanItemRef from, PlanItemRef to, IReadOnlyList<IntegrationPatternDto> patterns)
  {
    IntegrationPatternDto? pattern = patterns.FirstOrDefault(candidate => candidate.Name == line.Label);
    ItemId? patternId = pattern?.Id;
    return new NoteLineRef(from, to, patternId);
  }

  /// <summary>
  /// The key the level a box is on draws it under. A component, build unit or external system is drawn
  /// under its ID.
  /// </summary>
  public static string KeyOnLevel(CodeBoxRef box)
  {
    NoteTargetRef target = NoteTargetRef.ForItem(OfCodeBox(box, null));
    return BoxKeyOf(target)!;
  }

  /// <summary>
  /// The key a level draws a comment's node under: a code box's key for a code node, package,
  /// package group or region, and the item's ID for the system, a component, a build unit or an external
  /// system. Null for a line, which has no box.
  /// </summary>
  public static string? BoxKeyOf(NoteTargetRef target)
  {
    if (target.Item is not PlanItemRef item)
    {
      return null;
    }

    if (item.Box is CodeBoxRef box)
    {
      return MapBoxViewModel.KeyOf(box);
    }

    if (item.Kind == ItemKind.PackageGroup)
    {
      CodeOwnerRef group = CodeOwnerRef.ForPackageGroup(item.Id!);
      CodeBoxRef groupBox = CodeBoxRef.ForOwner(group);
      return MapBoxViewModel.KeyOf(groupBox);
    }

    if (item.Kind == ItemKind.Region)
    {
      CodeOwnerRef region = CodeOwnerRef.ForRegion(item.Id!);
      CodeBoxRef regionBox = CodeBoxRef.ForOwner(region);
      return MapBoxViewModel.KeyOf(regionBox);
    }

    return item.Id?.Value;
  }

  private static ItemKind ItemKindOf(CodeNodeKind? kind)
  {
    return kind switch
    {
      CodeNodeKind.Namespace => ItemKind.Namespace,
      CodeNodeKind.Folder => ItemKind.CodeFolder,
      CodeNodeKind.File => ItemKind.CodeFile,
      CodeNodeKind.Member => ItemKind.Member,
      _ => ItemKind.Type,
    };
  }
}
