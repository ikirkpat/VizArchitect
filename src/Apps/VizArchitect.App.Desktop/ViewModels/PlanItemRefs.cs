using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Names map boxes the way a plan names its items, for Revert Change.
/// </summary>
public static class PlanItemRefs
{
  /// <summary>
  /// The item a code box is: a code node of its kind, the package, build unit or component that
  /// owns code, or a package group.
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

    return PlanItemRef.ForComponent(box.Owner.ComponentId!);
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
