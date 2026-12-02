namespace VizArchitect.Core.Planning;

/// <summary>
/// Where items of the actual state are in the shown system, once a plan's changes have renamed or
/// moved them, and back. An item a plan doesn't move is where its parents are, with its own ID.
/// </summary>
public sealed class ShownPlaces
{
  private readonly Dictionary<PlanItemRef, PlanItemRef> shownByActual = new Dictionary<PlanItemRef, PlanItemRef>();
  private readonly Dictionary<PlanItemRef, PlanItemRef> actualByShown = new Dictionary<PlanItemRef, PlanItemRef>();

  /// <summary>
  /// Notes that the item at <paramref name="actualPlace"/> is now at <paramref name="shownPlace"/>.
  /// </summary>
  public void Moved(PlanItemRef actualPlace, PlanItemRef shownPlace)
  {
    if (actualPlace == shownPlace)
    {
      return;
    }

    shownByActual[actualPlace] = shownPlace;
    actualByShown[shownPlace] = actualPlace;
  }

  /// <summary>
  /// Where an item named the way the actual state names it is in the shown system.
  /// </summary>
  public PlanItemRef ShownOf(PlanItemRef actualPlace)
  {
    if (shownByActual.TryGetValue(actualPlace, out PlanItemRef? shownPlace))
    {
      return shownPlace;
    }

    return actualPlace.WithParents(ShownOf);
  }

  /// <summary>
  /// How the actual state names an item in the shown system: its place before the plan.
  /// </summary>
  public PlanItemRef ActualOf(PlanItemRef shownPlace)
  {
    if (actualByShown.TryGetValue(shownPlace, out PlanItemRef? actualPlace))
    {
      return actualPlace;
    }

    return shownPlace.WithParents(ActualOf);
  }
}
