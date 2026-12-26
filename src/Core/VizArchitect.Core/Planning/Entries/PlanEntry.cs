using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// One item a plan touches: added with its fields, removed, or changed in the fields that differ
/// from the actual state. Its item is named the way the actual state names it; an added item, by
/// its new place.
/// </summary>
/// <param name="Item">The item.</param>
/// <param name="Change">What the plan does to it.</param>
/// <param name="Fields">Its fields, by the names in <see cref="PlanFields"/>.</param>
public abstract record PlanEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
{
  /// <summary>
  /// How far apart the ranks of changes, removals and additions are: changes first, then removals,
  /// then additions; within each, parents before what's inside them.
  /// </summary>
  protected const int RanksPerChange = 100;

  /// <summary>
  /// The order entries are applied in: lower first.
  /// </summary>
  public virtual int Rank => (ChangeOrder() * RanksPerChange) + Depth;

  /// <summary>
  /// How deep the item sits: the system is 0, and anything inside an item is deeper than it.
  /// </summary>
  protected abstract int Depth { get; }

  /// <summary>
  /// Whether the entry changes its item. One that only holds fields that don't count as a change
  /// (<see cref="PlanFields.IsChange"/>) is saved and shown, but isn't listed or marked.
  /// </summary>
  public bool IsChange => Change != PlanEntryChange.Changed || Fields.Count == 0 || Fields.Keys.Any(PlanFields.IsChange);

  /// <summary>
  /// The entry for an item of any kind.
  /// </summary>
  public static PlanEntry For(PlanItemRef item, PlanEntryChange change, IReadOnlyDictionary<string, string?> fields)
  {
    if (item.IsLink)
    {
      return new LinkEntry(item, change, fields);
    }

    if (item.IsFlowStep)
    {
      return new FlowStepEntry(item, change, fields);
    }

    if (item.IsCodeNode)
    {
      return new CodeNodeEntry(item, change, fields);
    }

    return item.Kind switch
    {
      ItemKind.System => new SystemDetailsEntry(item, change, fields),
      ItemKind.Component => new ComponentEntry(item, change, fields),
      ItemKind.BuildUnit => new BuildUnitEntry(item, change, fields),
      ItemKind.ExternalSystem => new ExternalSystemEntry(item, change, fields),
      ItemKind.ExternalPackage => new ExternalPackageEntry(item, change, fields),
      ItemKind.PackageGroup => new PackageGroupEntry(item, change, fields),
      ItemKind.PackageGroupMember => new PackageMembershipEntry(item, change, fields),
      ItemKind.Region => new RegionEntry(item, change, fields),
      ItemKind.RegionPlacement => new RegionPlacementEntry(item, change, fields),
      _ => throw new ArgumentException($"A plan can't hold a {item.Kind} yet.", nameof(item)),
    };
  }

  /// <summary>
  /// Applies the entry to the shown system and notes where its item ends up.
  /// </summary>
  /// <returns>The item's place in the shown system.</returns>
  /// <exception cref="DomainRuleException">The entry no longer lines up: a rule refuses it, or its item is gone.</exception>
  public PlanItemRef ApplyTo(SoftwareSystem shown, ShownPlaces places)
  {
    PlanItemRef place = places.ShownOf(Item);
    PlanEntry resolved = ResolvedThrough(places);
    if (Change == PlanEntryChange.Added)
    {
      resolved.Add(shown, place);
      return place;
    }

    if (Change == PlanEntryChange.Removed)
    {
      shown.MarkRemoved(place);
      return place;
    }

    PlanItemRef changedPlace = resolved.Edit(shown, place);
    foreach ((PlanItemRef before, PlanItemRef after) in MovedAlong(shown, place, changedPlace))
    {
      PlanItemRef actualPlace = places.ActualOf(before);
      places.Moved(actualPlace, after);
    }

    places.Moved(Item, changedPlace);
    return changedPlace;
  }

  /// <summary>
  /// The entry with the items its fields name found in the shown system, where the plan's earlier
  /// changes may have moved them. Most entries name none, so they're the same.
  /// </summary>
  protected virtual PlanEntry ResolvedThrough(ShownPlaces places) => this;

  /// <summary>
  /// The entry with each item its fields name put through <paramref name="map"/>. Most entries name none,
  /// so they're the same.
  /// </summary>
  public virtual PlanEntry WithItemsNamed(Func<PlanItemRef, PlanItemRef> map) => this;

  /// <summary>
  /// The items inside the entry's item that moved along with it, from where they were to where
  /// they are now. None for most entries.
  /// </summary>
  /// <param name="shown">The shown system, after the entry's change.</param>
  /// <param name="place">The entry's item's place before the change.</param>
  /// <param name="newPlace">Its place after the change.</param>
  protected virtual IEnumerable<(PlanItemRef Before, PlanItemRef After)> MovedAlong(SoftwareSystem shown, PlanItemRef place, PlanItemRef newPlace)
  {
    return Array.Empty<(PlanItemRef Before, PlanItemRef After)>();
  }

  /// <summary>
  /// The fields the item at <paramref name="place"/> has in <paramref name="system"/>, or null when
  /// there's no such item.
  /// </summary>
  public abstract IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place);

  /// <summary>
  /// Adds the item at <paramref name="place"/> with the entry's fields.
  /// </summary>
  protected abstract void Add(SoftwareSystem shown, PlanItemRef place);

  /// <summary>
  /// Changes the item at <paramref name="place"/>, keeping the fields the entry doesn't hold.
  /// </summary>
  /// <returns>The item's place afterwards.</returns>
  protected abstract PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place);

  /// <summary>
  /// The entry's value for a field, or <paramref name="current"/> when it doesn't hold it.
  /// </summary>
  protected string? FieldOr(string name, string? current)
  {
    if (Fields.TryGetValue(name, out string? value))
    {
      return value;
    }

    return current;
  }

  /// <summary>
  /// The entry's new ID, or <paramref name="current"/> when it doesn't change it.
  /// </summary>
  protected ItemId IdOr(ItemId current)
  {
    string? idText = FieldOr(PlanFields.Id, null);
    if (idText is null)
    {
      return current;
    }

    return ItemId.Parse(idText);
  }

  /// <summary>
  /// The entry's name; blank when it has none, which the name rule refuses.
  /// </summary>
  protected string NameOr(string current) => FieldOr(PlanFields.Name, current) ?? string.Empty;

  private int ChangeOrder()
  {
    return Change switch
    {
      PlanEntryChange.Changed => 0,
      PlanEntryChange.Removed => 1,
      _ => 2,
    };
  }
}
