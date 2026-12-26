using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The system's plans: each a proposed set of changes kept apart from the actual state.
/// </summary>
public sealed partial class SoftwareSystem
{
  /// <summary>The reason a plan with a blank title is refused.</summary>
  public const string BlankPlanTitleReason = "A plan needs a title.";

  /// <summary>
  /// The reason a plan whose ID another plan in the plans folder has is refused; <c>{0}</c> is the
  /// ID and <c>{1}</c> the other plan's file.
  /// </summary>
  public const string PlanIdTakenReasonFormat = "There's already a plan with the ID \"{0}\" in the plans folder ({1}).";

  /// <summary>The reason a plan whose file another plan has is refused; <c>{0}</c> is the place.</summary>
  public const string PlanPlaceTakenReasonFormat = "There's already a plan at \"{0}\".";

  /// <summary>The reason given when there's no plan at a place; <c>{0}</c> is the place.</summary>
  public const string NoSuchPlanReasonFormat = "There's no plan at \"{0}\".";

  private const string NoSuchSystemReasonFormat = "There's no system with the ID \"{0}\".";

  private readonly List<Plan> plans = new List<Plan>();
  private readonly HashSet<PlanItemRef> removedItems = new HashSet<PlanItemRef>();

  /// <summary>
  /// The system's plans, in the order they were started or attached.
  /// </summary>
  public IReadOnlyList<Plan> Plans => plans;

  /// <summary>
  /// The plan whose file is at this place.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no plan at that place.</exception>
  public Plan PlanAt(PlanPlace place) => plans[IndexOfPlan(place)];

  /// <summary>
  /// Whether a plan's file is at this place.
  /// </summary>
  public bool HasPlanAt(PlanPlace place) => plans.Any(plan => plan.Place == place);

  /// <summary>
  /// Starts a plan, created and updated now, with its file at <paramref name="place"/>
  /// (<c>&lt;id&gt;.vap</c> in the plans folder when null).
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// Another plan in the plans folder has the ID, a plan is at that place already, or the title is
  /// blank.
  /// </exception>
  public void AddPlan(
    ItemId id,
    string title,
    string? description,
    IReadOnlyList<string> links,
    DateTimeOffset now,
    PlanPlace? place = null)
  {
    Plan plan = new Plan(id, title, description, links, now, now, null, place);
    RequirePlanIsValid(null, plan);

    plans.Add(plan);
  }

  /// <summary>
  /// Adds a plan read from a file outside the plans folder. Its ID isn't checked: IDs are unique
  /// only among the plans in the plans folder.
  /// </summary>
  /// <exception cref="DomainRuleException">A plan is at its place already, or its title is blank.</exception>
  /// <exception cref="ArgumentException">The plan is in the plans folder.</exception>
  public void AttachPlan(Plan plan)
  {
    if (plan.Place.IsInPlansFolder)
    {
      throw new ArgumentException("Only a plan outside the plans folder is attached.", nameof(plan));
    }

    RequirePlanIsValid(null, plan);
    plans.Add(plan);
  }

  /// <summary>
  /// Changes a plan's ID, title, description and links, and moves its file to
  /// <paramref name="newPlace"/>. It keeps when it was created, and is updated now.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no plan at <paramref name="place"/>, another plan in the plans folder has the new ID,
  /// or the title is blank.
  /// </exception>
  public void EditPlan(
    PlanPlace place,
    ItemId id,
    string title,
    string? description,
    IReadOnlyList<string> links,
    DateTimeOffset now,
    PlanPlace newPlace)
  {
    int index = IndexOfPlan(place);
    Plan current = plans[index];
    Plan edited = new Plan(id, title, description, links, current.CreatedAt, now, current.Entries, newPlace);
    RequirePlanIsValid(place, edited);

    plans[index] = edited;
  }

  /// <summary>
  /// Moves a plan to another file. Nothing else about it changes.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no plan at that place, another plan is at the new place, or the new place is in the
  /// plans folder and a plan there has the same ID.
  /// </exception>
  public void MovePlan(PlanPlace place, PlanPlace newPlace)
  {
    int index = IndexOfPlan(place);
    Plan moved = plans[index].WithPlace(newPlace);
    RequirePlanIsValid(place, moved);

    plans[index] = moved;
  }

  /// <summary>
  /// Removes a plan.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no plan at that place.</exception>
  public void RemovePlan(PlanPlace place)
  {
    int index = IndexOfPlan(place);
    plans.RemoveAt(index);
  }

  /// <summary>
  /// Replaces a plan's entries; it's updated now.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no plan at that place.</exception>
  public void SetPlanEntries(PlanPlace place, IReadOnlyList<PlanEntry> entries, DateTimeOffset now)
  {
    int index = IndexOfPlan(place);
    plans[index] = plans[index].WithEntries(entries, now);
  }

  /// <summary>
  /// A copy of the system without its plans, to lay a plan over. Changing the copy leaves this
  /// system as it was.
  /// </summary>
  public SoftwareSystem Copy()
  {
    SoftwareSystem copy = new SoftwareSystem(Id, Name, Description);
    copy.SharedCodeLocation = SharedCodeLocation;
    copy.LastRefreshedAt = LastRefreshedAt;
    copy.CodeArtifactsStorage = CodeArtifactsStorage;

    foreach (Component component in components)
    {
      copy.AppendComponent(component);
    }

    copy.integrations.AddRange(integrations);
    copy.externalSystems.AddRange(externalSystems);
    copy.ReplacePackages(externalPackages);
    copy.packageGroups.AddRange(packageGroups);
    copy.regions.AddRange(regions);
    copy.removedItems.UnionWith(removedItems);
    return copy;
  }

  /// <summary>
  /// A copy of the system as it is now, plans included, for reads that mustn't see later edits.
  /// Changing this system leaves the copy as it was.
  /// </summary>
  public SoftwareSystem Snapshot()
  {
    SoftwareSystem snapshot = Copy();
    snapshot.plans.AddRange(plans);
    return snapshot;
  }

  /// <summary>
  /// Marks an item removed by a plan. Only ever called on a plan's shown copy: the item stays, so
  /// it's still drawn, and its ID and name stay taken.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such item.</exception>
  public void MarkRemoved(PlanItemRef item)
  {
    RequireItem(item);
    removedItems.Add(item);
  }

  /// <summary>
  /// Whether the system has the item at this place.
  /// </summary>
  public bool HasItem(PlanItemRef item)
  {
    try
    {
      RequireItem(item);
      return true;
    }
    catch (DomainRuleException)
    {
      return false;
    }
  }

  /// <summary>
  /// Whether a plan removes the item at this place.
  /// </summary>
  public bool IsRemoved(PlanItemRef item) => removedItems.Contains(item);

  /// <summary>
  /// The component with this ID.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no component with that ID.</exception>
  public Component ComponentWithId(ItemId id) => components[IndexOfComponent(id)];

  /// <summary>
  /// The build unit with this ID in this component.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such component or build unit.</exception>
  public BuildUnit BuildUnitWithId(ItemId componentId, ItemId id)
  {
    Component component = ComponentWithId(componentId);
    return component.BuildUnits[IndexOfBuildUnit(component, id)];
  }

  /// <summary>
  /// The external system with this ID.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no external system with that ID.</exception>
  public ExternalSystem ExternalSystemWithId(ItemId id) => externalSystems[IndexOfExternalSystem(id)];

  private void RequireItem(PlanItemRef item)
  {
    if (item.IsLink)
    {
      bool exists = AllLinks().Any(link => link.IsSameLinkAs(item.Link!));
      if (!exists)
      {
        throw new DomainRuleException(NoSuchLinkReason);
      }

      return;
    }

    if (item.IsFlowStep)
    {
      RequireFlowStep(item.CodeOwner!, item.CodeKey!, item.StepKey!);
      return;
    }

    if (item.CodeKey is not null)
    {
      if (CodeNodeOf(item.CodeOwner!, item.CodeKey) is null)
      {
        throw new DomainRuleException(string.Format(NoSuchCodeItemReasonFormat, item.CodeKey));
      }

      return;
    }

    switch (item.Kind)
    {
      case ItemKind.ExternalPackage:
        IndexOfPackage(item.CodeOwner!.PackageKey!);
        break;
      case ItemKind.PackageGroup:
      case ItemKind.PackageGroupMember:
        RequirePackageGroupItem(item);
        break;
      case ItemKind.System:
        RequireSystemId(item.Id!);
        break;
      case ItemKind.Component:
        ComponentWithId(item.Id!);
        break;
      case ItemKind.BuildUnit:
        BuildUnitWithId(item.ComponentId!, item.Id!);
        break;
      case ItemKind.ExternalSystem:
        ExternalSystemWithId(item.Id!);
        break;
      case ItemKind.Region:
        IndexOfRegion(item.Id!);
        break;
      case ItemKind.RegionPlacement:
        RequireNodeExists(item.Node!);
        break;
      default:
        throw new ArgumentException($"A plan can't remove a {item.Kind} yet.", nameof(item));
    }
  }

  private void RequireSystemId(ItemId id)
  {
    if (id != Id)
    {
      throw new DomainRuleException(string.Format(NoSuchSystemReasonFormat, id));
    }
  }

  // A saved plan goes through the same rules as a new one, keeping its saved times.
  private void RestorePlan(Plan plan)
  {
    RequirePlanIsValid(null, plan);
    plans.Add(plan);
  }

  // Plan IDs are unique only among the plans in the plans folder: a copy kept anywhere else may
  // share its ID.
  private void RequirePlanIsValid(PlanPlace? currentPlace, Plan plan)
  {
    if (string.IsNullOrWhiteSpace(plan.Title))
    {
      throw new DomainRuleException(BlankPlanTitleReason);
    }

    Plan? atPlace = plans.FirstOrDefault(other => other.Place == plan.Place && other.Place != currentPlace);
    if (atPlace is not null)
    {
      throw new DomainRuleException(string.Format(PlanPlaceTakenReasonFormat, atPlace.Place));
    }

    if (!plan.Place.IsInPlansFolder)
    {
      return;
    }

    Plan? sameId = plans.FirstOrDefault(other => other.Place.IsInPlansFolder && other.Id == plan.Id && other.Place != currentPlace);
    if (sameId is not null)
    {
      throw new DomainRuleException(string.Format(PlanIdTakenReasonFormat, plan.Id, sameId.Place));
    }
  }

  private int IndexOfPlan(PlanPlace place)
  {
    int index = plans.FindIndex(plan => plan.Place == place);
    if (index < 0)
    {
      throw new DomainRuleException(string.Format(NoSuchPlanReasonFormat, place));
    }

    return index;
  }
}
