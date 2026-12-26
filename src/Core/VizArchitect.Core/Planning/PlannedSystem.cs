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
  private readonly Lazy<ChangeFollowers> followers;
  private readonly Lazy<Dictionary<PlanItemRef, string>> problemsByShownPlace;
  private readonly Dictionary<PlanItemRef, PlanEntry> flaggedAdditions;
  private readonly ConcurrentDictionary<PlanItemRef, PlanStatusSet> statuses = new ConcurrentDictionary<PlanItemRef, PlanStatusSet>();
  private readonly ConcurrentDictionary<PlanItemRef, bool> removedChains = new ConcurrentDictionary<PlanItemRef, bool>();

  /// <summary>
  /// Creates the planned system.
  /// </summary>
  /// <param name="actual">The actual state the plan is laid over.</param>
  /// <param name="shown">The shown system.</param>
  /// <param name="places">Where actual items are in the shown system.</param>
  /// <param name="entriesByShownPlace">Each applied entry, by its item's place in the shown system.</param>
  /// <param name="flags">The entries that couldn't be applied.</param>
  /// <param name="signature">What counts as a member's signature change.</param>
  public PlannedSystem(
    SoftwareSystem actual,
    SoftwareSystem shown,
    ShownPlaces places,
    IReadOnlyDictionary<PlanItemRef, PlanEntry> entriesByShownPlace,
    IReadOnlyList<PlanFlag> flags,
    SignatureRule signature)
  {
    this.actual = actual;
    Shown = shown;
    this.places = places;
    this.entriesByShownPlace = entriesByShownPlace;
    Flags = flags;
    placesHoldingChanges = new Lazy<HashSet<PlanItemRef>>(FindPlacesHoldingChanges);
    followers = new Lazy<ChangeFollowers>(() => new ChangeFollowers(this, signature));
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
  /// The places in the shown system of every item the plan changes, or whose change is flagged. A new
  /// place among sub-regions isn't a change, so an item with only that isn't among them.
  /// </summary>
  public IEnumerable<PlanItemRef> ChangedPlaces
  {
    get
    {
      IEnumerable<PlanItemRef> changed = entriesByShownPlace.Where(pair => pair.Value.IsChange).Select(pair => pair.Key);
      return changed.Concat(problemsByShownPlace.Value.Keys).Distinct();
    }
  }

  /// <summary>
  /// The actual state the plan is laid over.
  /// </summary>
  internal SoftwareSystem Actual => actual;

  /// <summary>
  /// Each applied entry, by its item's place in the shown system.
  /// </summary>
  internal IReadOnlyDictionary<PlanItemRef, PlanEntry> EntriesByShownPlace => entriesByShownPlace;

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
  /// everything inside it; every entry for the system itself. For a region, the nodes the plan takes out of
  /// it count too.
  /// </summary>
  /// <param name="shownPlace">The item, at its place in the shown system.</param>
  public IReadOnlyList<PlanEntry> EntriesInside(PlanItemRef shownPlace)
  {
    IEnumerable<(PlanItemRef Place, PlanEntry Entry)> applied = entriesByShownPlace.Select(pair => (pair.Key, pair.Value));
    IEnumerable<(PlanItemRef Place, PlanEntry Entry)> flagged = Flags.Select(flag => (FlaggedPlaceOf(flag.Entry), flag.Entry));
    return applied
      .Concat(flagged)
      .Where(pair => shownPlace.Kind == ItemKind.System || pair.Place == shownPlace || pair.Place.IsInside(shownPlace, Shown) || RegionLeftBy(pair.Place) == shownPlace)
      .Select(pair => pair.Entry)
      .Distinct()
      .ToList();
  }

  /// <summary>
  /// The region the plan takes a node out of, at its place in the shown system; null when the node was in
  /// none, stays in it, or the place isn't a node's place in a region.
  /// </summary>
  public PlanItemRef? RegionLeftBy(PlanItemRef shownPlace)
  {
    if (shownPlace.Node is null || actual.RegionOf(ActualPlaceOf(shownPlace).Node!) is not Region region)
    {
      return null;
    }

    PlanItemRef left = ShownPlaceOf(PlanItemRef.ForRegion(region.Id));
    return Shown.RegionOf(shownPlace.Node)?.Id == left.Id ? null : left;
  }

  /// <summary>
  /// The item's statuses: <see cref="PlanStatus.New"/> or <see cref="PlanStatus.Removed"/> for an
  /// added or removed item and everything inside it; <see cref="PlanStatus.Removed"/> too for a link
  /// whose source or target is removed, and a flow step whose member or the member it uses is (each
  /// with what holds it), unless the plan adds that link or step; <see cref="PlanStatus.Renamed"/>,
  /// <see cref="PlanStatus.Moved"/> and <see cref="PlanStatus.Modified"/> for the fields its change
  /// holds; <see cref="PlanStatus.Modified"/> too for an item holding a change at any depth, and for
  /// a link ending at a member whose signature the plan changes, its source and each flow step using
  /// that member (see <see cref="ChangeFollowers"/>); else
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
      statuses.AddRange(entry.Fields.Keys.Where(PlanFields.IsChange).Select(StatusOfField));
    }

    bool isHoldingOrMarked = placesHoldingChanges.Value.Contains(shownPlace) || followers.Value.IsMarked(shownPlace);
    if (isHoldingOrMarked)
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

  // New or removed, from the item's own entry or an added or removed item it's inside (a link is
  // inside its source, a step inside its member); then removed when a link's target, or the member
  // a step uses, is removed or inside a removed item. The item's own chain goes first, so a link or
  // step the plan adds stays new.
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

    if (shownPlace.Link is Integration link && IsRemovedOrInsideRemoved(PlanItemRef.ForEnd(link.Target)))
    {
      return PlanStatus.Removed;
    }

    if (shownPlace.IsFlowStep && UsedMemberOf(shownPlace) is PlanItemRef used && IsRemovedOrInsideRemoved(used))
    {
      return PlanStatus.Removed;
    }

    return null;
  }

  /// <summary>
  /// The member a flow step uses, at its place in the shown system; null for a step that uses none.
  /// </summary>
  /// <param name="stepPlace">The step, at its place in the shown system.</param>
  internal PlanItemRef? UsedMemberOf(PlanItemRef stepPlace)
  {
    FlowStep? step = Shown.FlowStepOf(stepPlace.CodeOwner!, stepPlace.CodeKey!, stepPlace.StepKey!);
    return step is null ? null : UsedMemberOf(step);
  }

  /// <summary>
  /// The member a flow step of the shown system uses, at its place in the shown system; null for a
  /// step that uses none.
  /// </summary>
  /// <param name="step">The step, as the shown system holds it.</param>
  internal PlanItemRef? UsedMemberOf(FlowStep step)
  {
    if (step.Uses is not LinkEnd uses)
    {
      return null;
    }

    return ShownPlaceOf(PlanItemRef.ForEnd(uses));
  }

  /// <summary>
  /// Whether the item at a place in the shown system, or anything holding it, is removed. Each
  /// place's answer is kept, so items sharing holders walk them once.
  /// </summary>
  internal bool IsRemovedOrInsideRemoved(PlanItemRef shownPlace) => removedChains.GetOrAdd(shownPlace, FindIsRemovedOrInsideRemoved);

  private bool FindIsRemovedOrInsideRemoved(PlanItemRef shownPlace)
  {
    if (Shown.IsRemoved(shownPlace))
    {
      return true;
    }

    PlanItemRef? parent = shownPlace.ParentOf(Shown);
    return parent is not null && IsRemovedOrInsideRemoved(parent);
  }

  private static PlanStatus StatusOfField(string field)
  {
    return field switch
    {
      PlanFields.Id or PlanFields.Name => PlanStatus.Renamed,
      PlanFields.ComponentId or PlanFields.Parent or PlanFields.Branch or PlanFields.After => PlanStatus.Moved,
      PlanFields.OwnerComponentId or PlanFields.OwnerBuildUnitId or PlanFields.OwnerPackage => PlanStatus.Moved,
      PlanFields.RegionId => PlanStatus.Moved,
      _ => PlanStatus.Modified,
    };
  }

  // Every item that holds an applied change, or something that follows one, at any depth, up to
  // the system.
  private HashSet<PlanItemRef> FindPlacesHoldingChanges()
  {
    HashSet<PlanItemRef> holding = new HashSet<PlanItemRef>();
    foreach ((PlanItemRef changedPlace, PlanEntry entry) in entriesByShownPlace.Where(pair => pair.Value.IsChange))
    {
      AddWithParents(holding, changedPlace.ParentOf(Shown));

      // A region is changed by what leaves it, and by going in or out of a middle.
      AddWithParents(holding, RegionLeftBy(changedPlace));
      foreach (ItemId middleId in PlanEditor.MiddlesChangedBy(entry, this))
      {
        AddWithParents(holding, ShownPlaceOf(PlanItemRef.ForRegion(middleId)));
      }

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

    foreach (PlanItemRef followerHolder in followers.Value.HoldingPlaces())
    {
      AddWithParents(holding, followerHolder);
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
