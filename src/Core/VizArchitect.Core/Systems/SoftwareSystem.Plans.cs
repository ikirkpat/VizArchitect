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

  /// <summary>The reason a plan whose ID another plan has is refused; <c>{0}</c> is the ID.</summary>
  public const string PlanIdTakenReasonFormat = "There's already a plan with the ID \"{0}\".";

  /// <summary>The reason given when there's no plan with an ID; <c>{0}</c> is the ID.</summary>
  public const string NoSuchPlanReasonFormat = "There's no plan with the ID \"{0}\".";

  private const string NoSuchSystemReasonFormat = "There's no system with the ID \"{0}\".";

  private readonly List<Plan> plans = new List<Plan>();
  private readonly HashSet<PlanItemRef> removedItems = new HashSet<PlanItemRef>();

  /// <summary>
  /// The system's plans, in the order they were started.
  /// </summary>
  public IReadOnlyList<Plan> Plans => plans;

  /// <summary>
  /// The plan with this ID.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no plan with that ID.</exception>
  public Plan PlanWithId(ItemId id) => plans[IndexOfPlan(id)];

  /// <summary>
  /// Starts a plan, created and updated now.
  /// </summary>
  /// <exception cref="DomainRuleException">Another plan has the ID, or the title is blank.</exception>
  public void AddPlan(ItemId id, string title, string? description, IReadOnlyList<string> links, DateTimeOffset now)
  {
    RequirePlanIsValid(null, id, title);

    Plan plan = new Plan(id, title, description, links, now, now);
    plans.Add(plan);
  }

  /// <summary>
  /// Changes a plan's ID, title, description and links. It keeps when it was created, and is
  /// updated now.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no plan with <paramref name="currentId"/>, another plan has the new ID, or the title is
  /// blank.
  /// </exception>
  public void EditPlan(
    ItemId currentId,
    ItemId id,
    string title,
    string? description,
    IReadOnlyList<string> links,
    DateTimeOffset now)
  {
    int index = IndexOfPlan(currentId);
    RequirePlanIsValid(currentId, id, title);

    Plan current = plans[index];
    plans[index] = new Plan(id, title, description, links, current.CreatedAt, now, current.Entries);
  }

  /// <summary>
  /// Removes a plan.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no plan with that ID.</exception>
  public void RemovePlan(ItemId id)
  {
    int index = IndexOfPlan(id);
    plans.RemoveAt(index);
  }

  /// <summary>
  /// Replaces a plan's entries; it's updated now.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no plan with that ID.</exception>
  public void SetPlanEntries(ItemId planId, IReadOnlyList<PlanEntry> entries, DateTimeOffset now)
  {
    int index = IndexOfPlan(planId);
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
    copy.CodeGrouping = CodeGrouping;
    copy.components.AddRange(components);
    copy.integrations.AddRange(integrations);
    copy.externalSystems.AddRange(externalSystems);
    copy.externalPackages.AddRange(externalPackages);
    copy.packageGroups.AddRange(packageGroups);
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
    RequirePlanIsValid(null, plan.Id, plan.Title);
    plans.Add(plan);
  }

  private void RequirePlanIsValid(ItemId? currentId, ItemId id, string title)
  {
    if (string.IsNullOrWhiteSpace(title))
    {
      throw new DomainRuleException(BlankPlanTitleReason);
    }

    bool isTaken = plans.Any(plan => plan.Id == id && plan.Id != currentId);
    if (isTaken)
    {
      throw new DomainRuleException(string.Format(PlanIdTakenReasonFormat, id));
    }
  }

  private int IndexOfPlan(ItemId id)
  {
    int index = plans.FindIndex(plan => plan.Id == id);
    if (index < 0)
    {
      throw new DomainRuleException(string.Format(NoSuchPlanReasonFormat, id));
    }

    return index;
  }
}
