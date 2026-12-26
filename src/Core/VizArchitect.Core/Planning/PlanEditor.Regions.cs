using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Folding edits to regions and their nodes, and taking a plan's changes back.
/// </summary>
public static partial class PlanEditor
{
  /// <summary>
  /// The entries left once a plan's change to an item, and every change inside it, is taken back. The links
  /// a reverted move brought go too. A region keeps its place among its parent's sub-regions, and when it
  /// went in or out of a middle, both regions go back. Reverting the system leaves nothing.
  /// </summary>
  /// <param name="entries">The plan's entries.</param>
  /// <param name="shownPlace">The item, at its place in the shown system.</param>
  /// <param name="planned">The system as planned now.</param>
  /// <returns>The entries left; the same ones when there was nothing to take back.</returns>
  public static IReadOnlyList<PlanEntry> Revert(IReadOnlyList<PlanEntry> entries, PlanItemRef shownPlace, PlannedSystem planned)
  {
    bool isEverything = shownPlace.Kind == ItemKind.System && !shownPlace.IsLink;
    HashSet<PlanEntry> reverted = planned.EntriesInside(shownPlace).Where(entry => isEverything || entry.IsChange).ToHashSet();
    List<PlanItemRef> revertedCode = reverted.Where(entry => entry.Item.IsCodeNode).Select(entry => entry.Item).ToList();
    reverted.UnionWith(entries.Where(entry => revertedCode.Any(item => TaggedWith(entry, item))));
    if (isEverything)
    {
      return entries.Where(entry => !reverted.Contains(entry)).ToList();
    }

    HashSet<ItemId> regionIds = reverted.Select(entry => entry.Item).Append(planned.ActualPlaceOf(shownPlace)).Where(IsRegion).Select(item => item.Id!).ToHashSet();
    HashSet<ItemId> middleIds = reverted.Where(entry => IsRegion(entry.Item)).SelectMany(entry => MiddlesChangedBy(entry, planned)).ToHashSet();

    List<PlanEntry> left = new List<PlanEntry>();
    foreach (PlanEntry entry in entries)
    {
      PlanEntry? kept = entry;
      if (reverted.Contains(entry))
      {
        kept = PlaceOnly(entry);
      }
      else if (IsRegion(entry.Item) && entry.Change != PlanEntryChange.Removed)
      {
        kept = PutBack(entry, regionIds, middleIds, planned);
      }

      if (kept is not null)
      {
        left.Add(kept);
      }
    }

    return left;
  }

  private static bool IsRegion(PlanItemRef item) => item.Kind == ItemKind.Region && !item.IsLink;

  // The regions an entry puts in its region's middle or takes out of it, as the actual state names them.
  internal static IEnumerable<ItemId> MiddlesChangedBy(PlanEntry entry, PlannedSystem planned)
  {
    if (!entry.Fields.TryGetValue(PlanFields.Middle, out string? middleText))
    {
      return Array.Empty<ItemId>();
    }

    ItemId? now = middleText is null ? null : ItemId.Parse(middleText);
    ItemId? before = planned.Actual.Regions.FirstOrDefault(region => region.Id == entry.Item.Id)?.MiddleRegionId;
    return new[] { now, before }.OfType<ItemId>().Where(id => now != before);
  }

  // What's left of a reverted region's entry: its place in the order, unless the plan moved it to that parent.
  private static PlanEntry? PlaceOnly(PlanEntry entry)
  {
    bool isInItsOwnParent = entry.Change == PlanEntryChange.Changed
      && !entry.Fields.ContainsKey(PlanFields.Parent)
      && !entry.Fields.ContainsKey(PlanFields.SubRegionNumber);
    return isInItsOwnParent ? Keeping(entry, IsPlace) : null;
  }

  // The other region of a middle whose change is reverted. The inner one goes back to where it was, and
  // the outer one gets its old middle back.
  private static PlanEntry? PutBack(PlanEntry entry, HashSet<ItemId> regionIds, HashSet<ItemId> middleIds, PlannedSystem planned)
  {
    PlanEntry? kept = entry;
    if (entry.Change == PlanEntryChange.Changed && middleIds.Contains(entry.Item.Id!))
    {
      bool wasSubRegion = entry.Fields.ContainsKey(PlanFields.SubRegionNumber);
      kept = Keeping(kept, field => !IsWhereItWas(field) && !(wasSubRegion && field == PlanFields.Shape));
    }

    bool isAroundReverted = kept is not null && MiddlesChangedBy(kept, planned).Any(regionIds.Contains);
    return isAroundReverted ? Keeping(kept!, field => field != PlanFields.Middle && !RegionFields.IsMiddleSize(field)) : kept;
  }

  private static bool IsPlace(string field) => field.StartsWith(PlanFields.PlacePrefix, StringComparison.Ordinal);

  private static bool IsWhereItWas(string field)
  {
    bool isArrangement = field.StartsWith(PlanFields.ArrangementPrefix, StringComparison.Ordinal);
    return isArrangement || field is PlanFields.Parent or PlanFields.SubRegionNumber or PlanFields.Home;
  }

  // The entry with only the fields to keep, or null when a changed one has none left.
  private static PlanEntry? Keeping(PlanEntry entry, Func<string, bool> isKept)
  {
    Dictionary<string, string?> fields = entry.Fields.Where(field => isKept(field.Key)).ToDictionary(field => field.Key, field => field.Value);
    if (fields.Count == entry.Fields.Count)
    {
      return entry;
    }

    bool isEmpty = fields.Count == 0 && entry.Change == PlanEntryChange.Changed;
    return isEmpty ? null : entry with { Fields = fields };
  }

  // A region's entry names regions and levels as the actual state does, so a new ID doesn't touch the
  // entries of the regions and nodes in it.
  private static PlanEdit WithRegionsAsActual(PlanEdit edit, PlannedSystem planned)
  {
    PlanEntry named = PlanEntry.For(edit.Item, PlanEntryChange.Changed, edit.Fields).WithItemsNamed(planned.ActualPlaceOf);
    return edit with { Fields = named.Fields };
  }

  // An edit gives the parts of an arrangement that are set. The others are automatic, so one the actual
  // state has was cleared.
  private static IReadOnlyDictionary<string, string?> WithClearedArrangements(
    IReadOnlyDictionary<string, string?> fields,
    IReadOnlyDictionary<string, string?>? actualFields)
  {
    Dictionary<string, string?> all = fields.ToDictionary(field => field.Key, field => field.Value);
    IEnumerable<string> cleared = actualFields?.Keys.Where(name => name.StartsWith(PlanFields.ArrangementPrefix, StringComparison.Ordinal)) ?? Array.Empty<string>();
    foreach (string name in cleared)
    {
      all.TryAdd(name, null);
    }

    return all;
  }

  // An item the plan no longer adds isn't in a region either.
  private static IReadOnlyList<PlanEntry> WithoutPlacementsOf(IReadOnlyList<PlanEntry> dropped, IReadOnlyList<PlanEntry> kept)
  {
    return kept.Where(entry => !dropped.Any(gone => entry.Item.IsPlacementOf(gone.Item))).ToList();
  }
}
