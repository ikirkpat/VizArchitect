using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Folds an edit into a plan's entries, so each item keeps one entry that reads as its end result:
/// an edit after an add stays an add, a remove after an add drops it, and an edit back to the actual
/// state's values drops the change.
/// </summary>
public static class PlanEditor
{
  /// <summary>The reason an edit to an item the plan removes is refused.</summary>
  public const string RemovedItemReason = "The plan removes this. Revert the removal to change it.";

  private static readonly IReadOnlyDictionary<string, string?> NoFields = new Dictionary<string, string?>();

  /// <summary>
  /// The plan's entries after the edit.
  /// </summary>
  /// <param name="entries">The plan's entries now.</param>
  /// <param name="edit">The edit, naming its item by its place in the shown system.</param>
  /// <param name="actual">The actual state.</param>
  /// <param name="planned">The system as planned now.</param>
  /// <exception cref="DomainRuleException">The edit changes an item the plan removes.</exception>
  public static IReadOnlyList<PlanEntry> Fold(
    IReadOnlyList<PlanEntry> entries,
    PlanEdit edit,
    SoftwareSystem actual,
    PlannedSystem planned)
  {
    PlanItemRef key = planned.ActualPlaceOf(edit.Item);
    PlanEntry? existing = entries.FirstOrDefault(entry => entry.Item == key);
    List<PlanEntry> others = entries.Where(entry => !ReferenceEquals(entry, existing)).ToList();

    IReadOnlyList<PlanEntry> folded = edit.Kind switch
    {
      PlanEditKind.Add => FoldAdd(others, key, edit.Fields),
      PlanEditKind.Edit => FoldEdit(others, existing, key, edit.Fields, actual),
      _ => FoldRemove(others, existing, key),
    };
    return WithMembershipsFollowingGroupId(folded, edit);
  }

  private static IReadOnlyList<PlanEntry> FoldAdd(List<PlanEntry> others, PlanItemRef key, IReadOnlyDictionary<string, string?> fields)
  {
    others.Add(PlanEntry.For(key, PlanEntryChange.Added, WithoutId(fields)));
    return others;
  }

  private static IReadOnlyList<PlanEntry> FoldEdit(
    List<PlanEntry> others,
    PlanEntry? existing,
    PlanItemRef key,
    IReadOnlyDictionary<string, string?> fields,
    SoftwareSystem actual)
  {
    if (existing?.Change == PlanEntryChange.Removed)
    {
      throw new DomainRuleException(RemovedItemReason);
    }

    if (existing?.Change == PlanEntryChange.Added)
    {
      return FoldEditOfAdded(others, key, fields);
    }

    // An item the actual state doesn't have keeps every field, and the merge flags it.
    IReadOnlyDictionary<string, string?>? actualFields = PlanEntry.For(key, PlanEntryChange.Changed, NoFields).FieldsIn(actual, key);
    Dictionary<string, string?> differing = fields
      .Where(field => actualFields is null || !actualFields.TryGetValue(field.Key, out string? value) || value != field.Value)
      .ToDictionary(field => field.Key, field => field.Value);
    if (differing.Count > 0)
    {
      others.Add(PlanEntry.For(key, PlanEntryChange.Changed, differing));
    }

    return others;
  }

  // An added item's ID is its key, so a new ID re-keys it and every entry inside it, and so does a
  // build unit's new component. A code item's children name it by key in their parent field, so
  // they follow it there too.
  private static IReadOnlyList<PlanEntry> FoldEditOfAdded(List<PlanEntry> others, PlanItemRef key, IReadOnlyDictionary<string, string?> fields)
  {
    PlanItemRef newKey = key;
    if (fields.TryGetValue(PlanFields.Id, out string? idText) && idText is not null)
    {
      newKey = key.WithKeyText(idText);
    }

    if (key.Kind == ItemKind.BuildUnit && !key.IsLink && fields.TryGetValue(PlanFields.ComponentId, out string? componentText) && componentText is not null)
    {
      newKey = PlanItemRef.ForBuildUnit(ItemId.Parse(componentText), newKey.Id!);
    }

    List<PlanEntry> folded = others
      .Select(entry => entry with { Item = entry.Item.Rekeyed(key, newKey) })
      .Select(entry => WithCodeParentRekeyed(entry, key, newKey))
      .ToList();
    folded.Add(PlanEntry.For(newKey, PlanEntryChange.Added, WithoutId(fields)));
    return folded;
  }

  private static IReadOnlyList<PlanEntry> FoldRemove(List<PlanEntry> others, PlanEntry? existing, PlanItemRef key)
  {
    if (existing?.Change == PlanEntryChange.Added)
    {
      return others
        .Where(entry => !entry.Item.IsUnder(key) && !IsCodeInside(entry, key, others))
        .Where(entry => key.Kind != ItemKind.PackageGroup || !IsMembershipOf(entry, key.Id!.Value))
        .ToList();
    }

    others.Add(PlanEntry.For(key, PlanEntryChange.Removed, NoFields));
    return others;
  }

  // A membership names its group by the ID the plan shows, so a group's new ID carries its
  // memberships along.
  private static IReadOnlyList<PlanEntry> WithMembershipsFollowingGroupId(IReadOnlyList<PlanEntry> entries, PlanEdit edit)
  {
    bool isGroupIdChange = edit.Kind == PlanEditKind.Edit
      && edit.Item.Kind == ItemKind.PackageGroup
      && edit.Fields.TryGetValue(PlanFields.Id, out string? newIdText)
      && newIdText is not null
      && newIdText != edit.Item.Id!.Value;
    if (!isGroupIdChange)
    {
      return entries;
    }

    string oldIdText = edit.Item.Id!.Value;
    string newId = edit.Fields[PlanFields.Id]!;
    return entries
      .Select(entry => IsMembershipOf(entry, oldIdText) ? entry with { Fields = WithGroupId(entry.Fields, newId) } : entry)
      .ToList();
  }

  private static bool IsMembershipOf(PlanEntry entry, string groupIdText)
  {
    return entry.Item.Kind == ItemKind.PackageGroupMember
      && entry.Fields.TryGetValue(PlanFields.GroupId, out string? value)
      && value == groupIdText;
  }

  private static Dictionary<string, string?> WithGroupId(IReadOnlyDictionary<string, string?> fields, string groupIdText)
  {
    Dictionary<string, string?> changed = fields.ToDictionary(field => field.Key, field => field.Value);
    changed[PlanFields.GroupId] = groupIdText;
    return changed;
  }

  private static PlanEntry WithCodeParentRekeyed(PlanEntry entry, PlanItemRef key, PlanItemRef newKey)
  {
    if (!IsCodeChildOf(entry, key))
    {
      return entry;
    }

    Dictionary<string, string?> fields = entry.Fields.ToDictionary(field => field.Key, field => field.Value);
    fields[PlanFields.Parent] = newKey.CodeKey!.Value;
    return entry with { Fields = fields };
  }

  // Whether an entry is for a code item that sits, through the parent fields of the entries, inside
  // the code item at key.
  private static bool IsCodeInside(PlanEntry entry, PlanItemRef key, IReadOnlyList<PlanEntry> entries)
  {
    HashSet<PlanEntry> seen = new HashSet<PlanEntry>();
    PlanEntry? current = entry;
    while (current is not null && seen.Add(current))
    {
      if (IsCodeChildOf(current, key))
      {
        return true;
      }

      current = entries.FirstOrDefault(candidate => IsCodeChildOf(current, candidate.Item));
    }

    return false;
  }

  private static bool IsCodeChildOf(PlanEntry entry, PlanItemRef parent)
  {
    if (!entry.Item.IsCodeNode || !parent.IsCodeNode || entry.Item.CodeOwner != parent.CodeOwner)
    {
      return false;
    }

    return entry.Fields.TryGetValue(PlanFields.Parent, out string? parentText) && parentText == parent.CodeKey!.Value;
  }

  private static IReadOnlyDictionary<string, string?> WithoutId(IReadOnlyDictionary<string, string?> fields)
  {
    return fields
      .Where(field => field.Key != PlanFields.Id && field.Key != PlanFields.ComponentId)
      .ToDictionary(field => field.Key, field => field.Value);
  }
}
