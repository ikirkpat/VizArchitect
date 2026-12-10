using System.Collections.Concurrent;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// The system as planned: the actual state with a plan's entries applied, removed items kept and
/// marked, and the entries that no longer line up flagged. It never changes once built, so each
/// item's statuses are worked out once and kept, and it's safe to read from several threads.
/// </summary>
public sealed class PlannedSystem
{
  private readonly SoftwareSystem actual;
  private readonly ShownPlaces places;
  private readonly IReadOnlyDictionary<PlanItemRef, PlanEntry> entriesByShownPlace;
  private readonly Lazy<HashSet<PlanItemRef>> placesHoldingChanges;
  private readonly Lazy<Dictionary<PlanItemRef, string>> problemsByShownPlace;
  private readonly Dictionary<PlanItemRef, PlanEntry> flaggedAdditions;
  private readonly ConcurrentDictionary<PlanItemRef, PlanStatusSet> statuses = new ConcurrentDictionary<PlanItemRef, PlanStatusSet>();

  /// <summary>
  /// Creates the planned system.
  /// </summary>
  /// <param name="actual">The actual state the plan is laid over.</param>
  /// <param name="shown">The shown system.</param>
  /// <param name="places">Where actual items are in the shown system.</param>
  /// <param name="entriesByShownPlace">Each applied entry, by its item's place in the shown system.</param>
  /// <param name="flags">The entries that couldn't be applied.</param>
  public PlannedSystem(
    SoftwareSystem actual,
    SoftwareSystem shown,
    ShownPlaces places,
    IReadOnlyDictionary<PlanItemRef, PlanEntry> entriesByShownPlace,
    IReadOnlyList<PlanFlag> flags)
  {
    this.actual = actual;
    Shown = shown;
    this.places = places;
    this.entriesByShownPlace = entriesByShownPlace;
    Flags = flags;
    placesHoldingChanges = new Lazy<HashSet<PlanItemRef>>(FindPlacesHoldingChanges);
    problemsByShownPlace = new Lazy<Dictionary<PlanItemRef, string>>(FindProblems);
    flaggedAdditions = flags
      .Where(flag => flag.Entry.Change == PlanEntryChange.Added)
      .GroupBy(flag => flag.Entry.Item)
      .ToDictionary(group => group.Key, group => group.First().Entry);
  }

  /// <summary>
  /// The system as if the plan were built, with removed items still in it, marked removed.
  /// </summary>
  public SoftwareSystem Shown { get; }

  /// <summary>
  /// The entries that no longer line up, and why.
  /// </summary>
  public IReadOnlyList<PlanFlag> Flags { get; }

  /// <summary>
  /// The places in the shown system of every item the plan changes, or whose change is flagged.
  /// </summary>
  public IEnumerable<PlanItemRef> ChangedPlaces => entriesByShownPlace.Keys.Concat(problemsByShownPlace.Value.Keys).Distinct();

  /// <summary>
  /// The code links with no entry of their own whose ends a move to another owner took along, at
  /// their places in the shown system. None when the plan moves nothing to another owner.
  /// </summary>
  public IEnumerable<PlanItemRef> FollowedLinkPlaces()
  {
    bool movesToAnotherOwner = entriesByShownPlace.Any(pair => pair.Key.IsCodeNode && pair.Key.CodeOwner != pair.Value.Item.CodeOwner);
    if (!movesToAnotherOwner)
    {
      return Array.Empty<PlanItemRef>();
    }

    return Shown.AllLinks()
      .Where(link => link.Source.IsCode)
      .Select(PlanItemRef.ForLink)
      .Where(place => !entriesByShownPlace.ContainsKey(place) && ActualPlaceOf(place) != place)
      .ToList();
  }

  /// <summary>
  /// The plan's change tree, which follows the map: see <see cref="PlanChangeTree"/>.
  /// </summary>
  public IReadOnlyList<PlanChangeNode> ChangeTree() => PlanChangeTree.Build(this, actual);

  /// <summary>
  /// Where an item named the way the actual state names it is in the shown system.
  /// </summary>
  public PlanItemRef ShownPlaceOf(PlanItemRef actualPlace) => places.ShownOf(actualPlace);

  /// <summary>
  /// How the actual state names an item in the shown system; for an added item, how its entry
  /// names it.
  /// </summary>
  public PlanItemRef ActualPlaceOf(PlanItemRef shownPlace) => places.ActualOf(shownPlace);

  /// <summary>
  /// The applied entry for the item at a place in the shown system, or null when the plan doesn't
  /// touch it.
  /// </summary>
  public PlanEntry? EntryAt(PlanItemRef shownPlace) => entriesByShownPlace.GetValueOrDefault(shownPlace);

  /// <summary>
  /// The flagged entry that would add the item at this place, or null. Its item isn't in the shown
  /// system, so its name and kind come from the entry.
  /// </summary>
  public PlanEntry? FlaggedAdditionAt(PlanItemRef place) => flaggedAdditions.GetValueOrDefault(place);

  /// <summary>
  /// The entries, applied or flagged, for the item at a place in the shown system and for
  /// everything inside it; every entry for the system itself.
  /// </summary>
  /// <param name="shownPlace">The item, at its place in the shown system.</param>
  public IReadOnlyList<PlanEntry> EntriesInside(PlanItemRef shownPlace)
  {
    IEnumerable<(PlanItemRef Place, PlanEntry Entry)> applied = entriesByShownPlace.Select(pair => (pair.Key, pair.Value));
    IEnumerable<(PlanItemRef Place, PlanEntry Entry)> flagged = Flags.Select(flag => (FlaggedPlaceOf(flag.Entry), flag.Entry));
    return applied
      .Concat(flagged)
      .Where(pair => shownPlace.Kind == ItemKind.System || pair.Place == shownPlace || pair.Place.IsInside(shownPlace, Shown))
      .Select(pair => pair.Entry)
      .Distinct()
      .ToList();
  }

  /// <summary>
  /// The item's statuses: <see cref="PlanStatus.New"/> or <see cref="PlanStatus.Removed"/> for an
  /// added or removed item and everything inside it; <see cref="PlanStatus.Renamed"/>,
  /// <see cref="PlanStatus.Moved"/> and <see cref="PlanStatus.Modified"/> for the fields its change
  /// holds; <see cref="PlanStatus.Modified"/> too for an item holding a change at any depth; else
  /// <see cref="PlanStatus.Unchanged"/>. A flagged change's reason is the problem.
  /// </summary>
  /// <param name="shownPlace">The item, at its place in the shown system.</param>
  public PlanStatusSet StatusOf(PlanItemRef shownPlace) => statuses.GetOrAdd(shownPlace, FindStatusOf);

  private PlanStatusSet FindStatusOf(PlanItemRef shownPlace)
  {
    string? problem = problemsByShownPlace.Value.GetValueOrDefault(shownPlace);
    if (FlaggedAdditionAt(shownPlace) is not null)
    {
      return new PlanStatusSet(new[] { PlanStatus.New }, problem);
    }

    PlanStatus? whole = WholeStatusOf(shownPlace);
    if (whole is PlanStatus wholeStatus)
    {
      return new PlanStatusSet(new[] { wholeStatus }, problem);
    }

    List<PlanStatus> statuses = new List<PlanStatus>();
    PlanEntry? entry = EntryAt(shownPlace);
    if (entry?.Change == PlanEntryChange.Changed)
    {
      statuses.AddRange(entry.Fields.Keys.Select(StatusOfField));
    }

    if (placesHoldingChanges.Value.Contains(shownPlace))
    {
      statuses.Add(PlanStatus.Modified);
    }

    // A code link with no entry of its own whose ends a move took along.
    if (entry is null && shownPlace.IsLink && ActualPlaceOf(shownPlace) != shownPlace)
    {
      statuses.Add(PlanStatus.Moved);
    }

    if (statuses.Count == 0)
    {
      return PlanStatusSet.Unchanged.WithProblem(problem);
    }

    return new PlanStatusSet(statuses, problem);
  }

  // New or removed, from the item's own entry or an added or removed item it's inside.
  private PlanStatus? WholeStatusOf(PlanItemRef shownPlace)
  {
    PlanItemRef? place = shownPlace;
    while (place is not null)
    {
      if (Shown.IsRemoved(place))
      {
        return PlanStatus.Removed;
      }

      if (EntryAt(place)?.Change == PlanEntryChange.Added)
      {
        return PlanStatus.New;
      }

      place = place.ParentOf(Shown);
    }

    return null;
  }

  private static PlanStatus StatusOfField(string field)
  {
    return field switch
    {
      PlanFields.Id or PlanFields.Name => PlanStatus.Renamed,
      PlanFields.ComponentId or PlanFields.Parent or PlanFields.Branch or PlanFields.After => PlanStatus.Moved,
      PlanFields.OwnerComponentId or PlanFields.OwnerBuildUnitId or PlanFields.OwnerPackage => PlanStatus.Moved,
      _ => PlanStatus.Modified,
    };
  }

  // Every item that holds an applied change at any depth, up to the system.
  private HashSet<PlanItemRef> FindPlacesHoldingChanges()
  {
    HashSet<PlanItemRef> holding = new HashSet<PlanItemRef>();
    foreach ((PlanItemRef changedPlace, PlanEntry entry) in entriesByShownPlace)
    {
      AddWithParents(holding, changedPlace.ParentOf(Shown));

      // A code item moved to another owner changes the one it left, too.
      if (changedPlace.IsCodeNode)
      {
        PlanItemRef oldOwnerPlace = ShownPlaceOf(OwnerPlaceOf(entry.Item.CodeOwner!));
        PlanItemRef newOwnerPlace = OwnerPlaceOf(changedPlace.CodeOwner!);
        if (oldOwnerPlace != newOwnerPlace)
        {
          AddWithParents(holding, oldOwnerPlace);
        }
      }
    }

    return holding;
  }

  private static PlanItemRef OwnerPlaceOf(CodeOwner owner)
  {
    if (owner.PackageKey is not null)
    {
      return PlanItemRef.ForPackage(owner.PackageKey);
    }

    return PlanItemRef.ForBuildUnit(owner.ComponentId!, owner.BuildUnitId!);
  }

  private void AddWithParents(HashSet<PlanItemRef> holding, PlanItemRef? place)
  {
    while (place is not null && holding.Add(place))
    {
      place = place.ParentOf(Shown);
    }
  }

  // An added entry's item isn't in the shown system, so it's named as its entry names it.
  private PlanItemRef FlaggedPlaceOf(PlanEntry entry)
  {
    return entry.Change == PlanEntryChange.Added ? entry.Item : ShownPlaceOf(entry.Item);
  }

  // A flagged change or removal names an item the shown system still has; an added one is named
  // as its entry names it.
  private Dictionary<PlanItemRef, string> FindProblems()
  {
    Dictionary<PlanItemRef, string> problems = new Dictionary<PlanItemRef, string>();
    foreach (PlanFlag flag in Flags)
    {
      problems[FlaggedPlaceOf(flag.Entry)] = flag.Reason;
    }

    return problems;
  }
}
