using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Turns the plan's change tree into the lines a view mode shows. Structured keeps the tree as it
/// is. Compact folds each entry into its only child, down a run, when the entry isn't changed
/// itself and both can fold: build units, namespaces, folders, files, types, external packages,
/// package groups and regions (never the system, a component, a member, a flow step, an external system or a
/// link). A folded line shows the last entry of its run, with the path of the ones above it.
/// Minimal lists, in tree order, only the entries changed themselves, each as a line with no lines
/// inside it and the path of the entries above it below the system.
/// </summary>
public static class PlanChangeLayout
{
  private static readonly HashSet<ItemKind> FoldableKinds = new HashSet<ItemKind>
  {
    ItemKind.BuildUnit,
    ItemKind.Namespace,
    ItemKind.CodeFolder,
    ItemKind.CodeFile,
    ItemKind.Type,
    ItemKind.ExternalPackage,
    ItemKind.PackageGroup,
    ItemKind.PackageGroupMember,
    ItemKind.Region,
    ItemKind.RegionPlacement,
  };

  /// <summary>
  /// The lines for the change tree in a view mode.
  /// </summary>
  /// <param name="entries">The top entries of the change tree, as Core gives them.</param>
  /// <param name="mode">The view mode to lay them out in.</param>
  public static IReadOnlyList<PlanChangeLine> Lay(IReadOnlyList<PlanChangeDto> entries, ChangeListViewMode mode)
  {
    if (mode == ChangeListViewMode.Compact)
    {
      return Compact(entries);
    }

    if (mode == ChangeListViewMode.Minimal)
    {
      return Minimal(entries);
    }

    return Structured(entries);
  }

  private static List<PlanChangeLine> Structured(IReadOnlyList<PlanChangeDto> entries)
  {
    return entries.Select(entry => new PlanChangeLine(entry, null, Structured(entry.Children))).ToList();
  }

  private static List<PlanChangeLine> Compact(IReadOnlyList<PlanChangeDto> entries)
  {
    return entries.Select(CompactLineFrom).ToList();
  }

  // The line for a run starting at this entry: its last entry, with the path of the ones above it.
  private static PlanChangeLine CompactLineFrom(PlanChangeDto top)
  {
    List<PlanChangeDto> above = new List<PlanChangeDto>();
    PlanChangeDto last = top;
    while (FoldsIntoOnlyChild(last))
    {
      above.Add(last);
      last = last.Children[0];
    }

    string? path = PlanChangePath.Of(above);
    List<PlanChangeLine> children = Compact(last.Children);
    return new PlanChangeLine(last, path, children);
  }

  private static List<PlanChangeLine> Minimal(IReadOnlyList<PlanChangeDto> entries)
  {
    List<PlanChangeLine> lines = new List<PlanChangeLine>();
    List<PlanChangeDto> noneAbove = new List<PlanChangeDto>();
    foreach (PlanChangeDto entry in entries)
    {
      AddMinimalLines(entry, noneAbove, lines);
    }

    return lines;
  }

  // Adds a line for the entry if it's changed itself, then for each changed entry inside it.
  private static void AddMinimalLines(PlanChangeDto entry, IReadOnlyList<PlanChangeDto> above, List<PlanChangeLine> lines)
  {
    if (entry.IsOwnChange)
    {
      string? path = PlanChangePath.Of(above);
      lines.Add(new PlanChangeLine(entry, path, Array.Empty<PlanChangeLine>()));
    }

    List<PlanChangeDto> aboveChildren = above.ToList();
    if (!IsSystem(entry))
    {
      aboveChildren.Add(entry);
    }

    foreach (PlanChangeDto child in entry.Children)
    {
      AddMinimalLines(child, aboveChildren, lines);
    }
  }

  private static bool IsSystem(PlanChangeDto entry)
  {
    return entry.Item.Link is null && entry.Item.Kind == ItemKind.System;
  }

  private static bool FoldsIntoOnlyChild(PlanChangeDto entry)
  {
    if (entry.IsOwnChange || entry.Children.Count != 1)
    {
      return false;
    }

    PlanChangeDto onlyChild = entry.Children[0];
    return CanFold(entry) && CanFold(onlyChild);
  }

  // A link's kind is its source's, so a link is told apart by its Link.
  private static bool CanFold(PlanChangeDto entry)
  {
    return entry.Item.Link is null && FoldableKinds.Contains(entry.Item.Kind);
  }
}
