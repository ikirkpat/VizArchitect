using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Planning;

/// <summary>
/// What follows a plan's changes without an entry of its own. A removal takes with it the links
/// into the removed item (or into anything inside it) and the flow steps that use a removed member.
/// A change to a member's signature marks every link ending at the member, each such link's source
/// (its caller) and each flow step that uses the member. Followers are never saved; they're worked
/// out from the planned system's entries each time it's built, so they come and go with the change
/// that caused them. A link or step with an entry of its own isn't a follower: its own change wins.
/// </summary>
public sealed class ChangeFollowers
{
  private readonly PlannedSystem planned;
  private readonly HashSet<PlanItemRef> signatureChanged;
  private readonly List<PlanItemRef> removed = new List<PlanItemRef>();
  private readonly HashSet<PlanItemRef> marked = new HashSet<PlanItemRef>();

  /// <summary>
  /// Finds what follows the planned system's changes, in one pass over its links and one over its
  /// flows' steps.
  /// </summary>
  /// <param name="planned">The planned system whose changes are followed.</param>
  /// <param name="signature">What counts as a member's signature change.</param>
  public ChangeFollowers(PlannedSystem planned, SignatureRule signature)
  {
    this.planned = planned;
    signatureChanged = planned.EntriesByShownPlace
      .Where(pair => signature.IsSignatureChange(pair.Key, pair.Value, planned.Shown))
      .Select(pair => pair.Key)
      .ToHashSet();
    FollowLinks();
    FollowSteps();
  }

  /// <summary>
  /// Whether a signature change marks the item at this place in the shown system: a link ending
  /// at a re-signed member, the link's source, or a flow step that uses the member.
  /// </summary>
  /// <param name="shownPlace">The item, at its place in the shown system.</param>
  public bool IsMarked(PlanItemRef shownPlace) => marked.Contains(shownPlace);

  /// <summary>
  /// The items holding a follower, each at its place in the shown system: a link's source, and the
  /// member a flow step is in. They show as modified, as does everything holding them.
  /// </summary>
  public IReadOnlyCollection<PlanItemRef> HoldingPlaces()
  {
    return removed
      .Concat(marked)
      .Select(place => place.ParentOf(planned.Shown))
      .OfType<PlanItemRef>()
      .ToHashSet();
  }

  private void FollowLinks()
  {
    foreach (Integration link in planned.Shown.AllLinks())
    {
      PlanItemRef place = PlanItemRef.ForLink(link);
      if (planned.EntryAt(place) is not null)
      {
        continue;
      }

      PlanItemRef target = PlanItemRef.ForEnd(link.Target);
      Follow(place, target);
      if (signatureChanged.Contains(target))
      {
        marked.Add(PlanItemRef.ForEnd(link.Source));
      }
    }
  }

  private void FollowSteps()
  {
    foreach ((PlanItemRef stepPlace, FlowStep step) in AllSteps())
    {
      if (planned.EntryAt(stepPlace) is not null)
      {
        continue;
      }

      PlanItemRef? used = planned.UsedMemberOf(step);
      if (used is not null)
      {
        Follow(stepPlace, used);
      }
    }
  }

  // A link or step whose far end (a link's target, the member a step uses) is removed follows the
  // removal; one whose far end is re-signed is marked.
  private void Follow(PlanItemRef place, PlanItemRef farEnd)
  {
    if (planned.IsRemovedOrInsideRemoved(farEnd))
    {
      removed.Add(place);
      return;
    }

    if (signatureChanged.Contains(farEnd))
    {
      marked.Add(place);
    }
  }

  // Every step of every member's flow in the shown system, with the steps inside branches, each
  // with its place.
  private IEnumerable<(PlanItemRef Place, FlowStep Step)> AllSteps()
  {
    SoftwareSystem shown = planned.Shown;
    IEnumerable<CodeOwner> buildUnits = shown.Components
      .SelectMany(component => component.BuildUnits.Select(buildUnit => (component, buildUnit)))
      .Where(pair => pair.buildUnit.Code is not null)
      .Select(pair => CodeOwner.ForBuildUnit(pair.component.Id, pair.buildUnit.Id));
    IEnumerable<CodeOwner> packages = shown.ExternalPackages.Select(package => CodeOwner.ForPackage(package.Key));

    foreach (CodeOwner owner in buildUnits.Concat(packages))
    {
      foreach (CodeNode member in shown.CodeNodesOf(owner).Where(node => node.Flow is not null))
      {
        foreach (FlowStep step in StepsIn(member.Flow!.Steps))
        {
          PlanItemRef place = PlanItemRef.ForFlowStep(owner, member.Key, step.Key);
          yield return (place, step);
        }
      }
    }
  }

  private static IEnumerable<FlowStep> StepsIn(IReadOnlyList<FlowStep> steps)
  {
    foreach (FlowStep step in steps)
    {
      yield return step;

      foreach (FlowStep inside in step.Branches.SelectMany(branch => StepsIn(branch.Steps)))
      {
        yield return inside;
      }
    }
  }
}
