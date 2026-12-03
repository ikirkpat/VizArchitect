using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing;

/// <summary>
/// What a change to the open system really did, in words a front end can show to confirm it: the
/// action, the kind and names of the items it touched, how many, and what they were moved into or
/// out of.
/// </summary>
/// <param name="Action">What the change did.</param>
/// <param name="ItemKind">The kind of the items it touched; null when they're of mixed kinds, or for the system's save.</param>
/// <param name="ItemNames">The names of the items it touched, in order.</param>
/// <param name="Count">How many items it touched.</param>
/// <param name="TargetName">What the items were put into, taken out of or linked to, such as a group; null when there's none.</param>
/// <param name="RefusedCount">How many items it was asked to change but couldn't.</param>
public sealed record ChangeSummary(
  ChangeAction Action,
  ItemKind? ItemKind,
  IReadOnlyList<string> ItemNames,
  int Count,
  string? TargetName = null,
  int RefusedCount = 0)
{
  /// <summary>
  /// One item of this kind, with this name, that the change did this to.
  /// </summary>
  public static ChangeSummary ForOne(ChangeAction action, ItemKind? kind, string name, string? targetName = null)
  {
    return new ChangeSummary(action, kind, new[] { name }, 1, targetName);
  }

  /// <summary>
  /// These items, all of this kind, that the change did this to.
  /// </summary>
  public static ChangeSummary ForMany(ChangeAction action, ItemKind? kind, IReadOnlyList<string> names, string? targetName = null)
  {
    return new ChangeSummary(action, kind, names, names.Count, targetName);
  }

  /// <summary>
  /// One item whose details were edited: renamed, from its old name to its new one, when the name
  /// changed; otherwise edited.
  /// </summary>
  public static ChangeSummary ForEdit(ItemKind kind, string oldName, string newName)
  {
    if (oldName == newName)
    {
      return ForOne(ChangeAction.Edited, kind, newName);
    }

    return ForOne(ChangeAction.Renamed, kind, oldName, newName);
  }

  /// <summary>
  /// A link made or taken away: named by its source, with its target as what it links to.
  /// </summary>
  /// <param name="action"><see cref="ChangeAction.Linked"/> or <see cref="ChangeAction.Unlinked"/>.</param>
  /// <param name="link">The link.</param>
  /// <param name="system">The system holding both ends, for their names.</param>
  public static ChangeSummary ForLink(ChangeAction action, Integration link, SoftwareSystem system)
  {
    string sourceName = PlanItemNames.Of(PlanItemRef.ForEnd(link.Source), system);
    string targetName = PlanItemNames.Of(PlanItemRef.ForEnd(link.Target), system);
    return ForOne(action, null, sourceName, targetName);
  }

  /// <summary>
  /// An edit made under a plan: an add, an edit (a rename when the name changes) or a remove of
  /// one item, or a link made or taken away.
  /// </summary>
  /// <param name="edit">The edit.</param>
  /// <param name="before">The plan's shown system before the edit.</param>
  /// <param name="after">The plan's shown system after it.</param>
  public static ChangeSummary ForPlanEdit(PlanEdit edit, SoftwareSystem before, SoftwareSystem after)
  {
    if (edit.Item.Link is Integration link)
    {
      ChangeAction linkAction = edit.Kind == PlanEditKind.Remove ? ChangeAction.Unlinked : ChangeAction.Linked;
      return ForLink(linkAction, link, after);
    }

    string? newName = edit.Fields.GetValueOrDefault(PlanFields.Name);
    if (edit.Kind == PlanEditKind.Add)
    {
      return ForOne(ChangeAction.Added, edit.Item.Kind, newName ?? PlanItemNames.Of(edit.Item, after));
    }

    string oldName = PlanItemNames.Of(edit.Item, before);
    if (edit.Kind == PlanEditKind.Remove)
    {
      return ForOne(ChangeAction.Removed, edit.Item.Kind, oldName);
    }

    return ForEdit(edit.Item.Kind, oldName, newName ?? oldName);
  }
}
