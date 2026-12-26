using VizArchitect.Core.Flows;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Folds an edit into a plan's entries, so each item keeps one entry that reads as its end result:
/// an edit after an add stays an add, a remove after an add drops it, and an edit back to the actual
/// state's values drops the change. An edit to a method flow that makes its member start or stop
/// using another member also adds or removes the "calls" link between them.
/// </summary>
public static partial class PlanEditor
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
    edit = WithRegionsAsActual(edit, planned);
    PlanItemRef key = planned.ActualPlaceOf(edit.Item);
    PlanEntry? existing = entries.FirstOrDefault(entry => entry.Item == key);
    List<PlanEntry> others = entries.Where(entry => !ReferenceEquals(entry, existing)).ToList();

    IReadOnlyList<PlanEntry> folded = edit.Kind switch
    {
      PlanEditKind.Add => FoldAdd(others, key, edit.Fields),
      PlanEditKind.Edit => FoldEdit(others, existing, key, edit.Fields, actual),
      _ => FoldRemove(others, existing, key),
    };

    folded = WithMembershipsFollowingGroupId(folded, edit);
    folded = WithMoveLinksFollowing(folded, edit, key);
    if (!edit.Item.IsFlowStep)
    {
      return folded;
    }

    return FollowCallsLinks(folded, edit.Item.CodeOwner!, edit.Item.CodeKey!, CountsChangedBy(edit, planned.Shown), planned);
  }

  /// <summary>
  /// The entries with the "calls" links of a member's flow following a change to its uses: a
  /// member it starts using gets a planned link, and one it stops using loses its link. A link the
  /// plan added or removed earlier just has that entry dropped.
  /// </summary>
  /// <param name="entries">The plan's entries with the flow change made.</param>
  /// <param name="owner">The build unit holding the member whose flow changed.</param>
  /// <param name="member">The member's key.</param>
  /// <param name="counts">How often the flow uses each member it used or uses, before and after.</param>
  /// <param name="planned">The system as planned, for where links are and which there are.</param>
  public static IReadOnlyList<PlanEntry> FollowCallsLinks(
    IReadOnlyList<PlanEntry> entries,
    CodeOwner owner,
    CodeKey member,
    IEnumerable<FlowUseCount> counts,
    PlannedSystem planned)
  {
    LinkEnd source = LinkEnd.ForCode(ItemKind.Member, owner, member);
    IReadOnlyList<PlanEntry> result = entries;
    foreach (FlowUseCount count in counts)
    {
      Integration link = new Integration(source, IntegrationCatalog.ReferenceId, count.Used, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
      if (count.Before == 0 && count.After > 0)
      {
        result = WithCallsLink(result, link, PlanEntryChange.Added, planned);
      }
      else if (count.Before > 0 && count.After == 0)
      {
        result = WithCallsLink(result, link, PlanEntryChange.Removed, planned);
      }
    }

    return result;
  }

  /// <summary>
  /// How often a member's flow, as planned, uses another member, leaving out the steps the plan
  /// removes.
  /// </summary>
  public static int UsesIn(SoftwareSystem shown, CodeOwner owner, CodeKey member, LinkEnd used)
  {
    MethodFlow? flow = shown.FlowOf(owner, member);
    if (flow is null)
    {
      return 0;
    }

    return FlowUses.Count(flow, used, step => shown.IsRemoved(PlanItemRef.ForFlowStep(owner, member, step.Key)));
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
    Dictionary<string, string?> differing = WithClearedArrangements(fields, actualFields)
      .Where(field => actualFields is null || DiffersFromActual(field.Key, field.Value, actualFields))
      .ToDictionary(field => field.Key, field => field.Value);
    if (differing.Count > 0)
    {
      others.Add(PlanEntry.For(key, PlanEntryChange.Changed, differing));
    }

    return others;
  }

  // A detail or part of an arrangement the actual item doesn't have is the same as an empty one, so
  // clearing it is no change.
  private static bool DiffersFromActual(string field, string? value, IReadOnlyDictionary<string, string?> actualFields)
  {
    if (actualFields.TryGetValue(field, out string? actualValue))
    {
      return actualValue != value;
    }

    bool isOptional = field.StartsWith(PlanFields.DetailPrefix, StringComparison.Ordinal)
      || field.StartsWith(PlanFields.ArrangementPrefix, StringComparison.Ordinal);
    return !isOptional || value is not null;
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
      .Select(entry => entry.WithItemsNamed(item => item.Rekeyed(key, newKey)))
      .ToList();
    folded.Add(PlanEntry.For(newKey, PlanEntryChange.Added, WithoutId(fields)));
    return folded;
  }

  private static IReadOnlyList<PlanEntry> FoldRemove(List<PlanEntry> others, PlanEntry? existing, PlanItemRef key)
  {
    if (existing?.Change == PlanEntryChange.Added)
    {
      List<PlanEntry> kept = others
        .Where(entry => !entry.Item.IsUnder(key) && !IsCodeInside(entry, key, others))
        .Where(entry => key.Kind != ItemKind.PackageGroup || !IsMembershipOf(entry, key.Id!.Value))
        .ToList();
      return WithoutPlacementsOf(others.Except(kept).ToList(), kept);
    }

    others.Add(PlanEntry.For(key, PlanEntryChange.Removed, NoFields));
    return others;
  }

  /// <summary>
  /// The entries with the "package reference" links a code item's move adds and takes away, each
  /// tagged with the moved item so they go when the move does. The links an earlier move of the
  /// same item tagged are replaced. A link the plan already changed the other way just loses that
  /// entry.
  /// </summary>
  /// <param name="entries">The plan's entries with the move made.</param>
  /// <param name="moved">The moved item, as the actual state names it.</param>
  /// <param name="added">The links the move adds.</param>
  /// <param name="removed">The saved links it takes away.</param>
  public static IReadOnlyList<PlanEntry> FollowMoveLinks(
    IReadOnlyList<PlanEntry> entries,
    PlanItemRef moved,
    IReadOnlyList<Integration> added,
    IReadOnlyList<Integration> removed)
  {
    List<PlanEntry> earlier = entries.Where(entry => IsTaggedWith(entry, moved)).ToList();
    List<PlanEntry> result = entries.Where(entry => !IsTaggedWith(entry, moved)).ToList();
    IReadOnlyDictionary<string, string?> tags = FollowsFieldsOf(moved);
    IEnumerable<(Integration Link, PlanEntryChange Change)> changes = added
      .Select(link => (link, PlanEntryChange.Added))
      .Concat(removed.Select(link => (link, PlanEntryChange.Removed)));

    foreach ((Integration link, PlanEntryChange change) in changes)
    {
      PlanItemRef item = PlanItemRef.ForLink(link);
      PlanEntry? existing = result.FirstOrDefault(entry => entry.Item == item);
      if (existing is not null)
      {
        if (existing.Change != change)
        {
          result.Remove(existing);
        }

        continue;
      }

      bool undoesEarlier = earlier.Any(entry => entry.Item == item && entry.Change != change);
      if (!undoesEarlier)
      {
        result.Add(PlanEntry.For(item, change, tags));
      }
    }

    return result;
  }

  /// <summary>
  /// Whether an entry is a link a code item's move added or took away, for this item or for one
  /// inside it.
  /// </summary>
  public static bool TaggedWith(PlanEntry entry, PlanItemRef item)
  {
    PlanItemRef? follows = FollowsOf(entry);
    return follows is not null && (follows == item || follows.IsUnder(item));
  }

  // A code item's edit carries the links its move to another owner adds and takes away. With
  // none, and no move to another owner left in its entry, the links it tagged earlier go.
  private static IReadOnlyList<PlanEntry> WithMoveLinksFollowing(IReadOnlyList<PlanEntry> entries, PlanEdit edit, PlanItemRef key)
  {
    bool isCodeEdit = edit.Kind == PlanEditKind.Edit && edit.Item.CodeKey is not null && !edit.Item.IsFlowStep && !edit.Item.IsLink;
    if (!isCodeEdit)
    {
      return entries;
    }

    if (edit.LinksAdded is not null || edit.LinksRemoved is not null)
    {
      IReadOnlyList<Integration> added = edit.LinksAdded ?? Array.Empty<Integration>();
      IReadOnlyList<Integration> removed = edit.LinksRemoved ?? Array.Empty<Integration>();
      return FollowMoveLinks(entries, key, added, removed);
    }

    PlanEntry? entry = entries.FirstOrDefault(candidate => candidate.Item == key);
    bool isStillMoved = entry is not null && PlanFields.OwnerFields.Any(entry.Fields.ContainsKey);
    if (isStillMoved)
    {
      return entries;
    }

    return entries.Where(candidate => !IsTaggedWith(candidate, key)).ToList();
  }

  private static bool IsTaggedWith(PlanEntry entry, PlanItemRef item) => FollowsOf(entry) == item;

  /// <summary>
  /// The moved code item a link entry came with, as the actual state names it, or null for an
  /// entry that didn't come with a move.
  /// </summary>
  public static PlanItemRef? FollowsOf(PlanEntry entry)
  {
    string? key = entry.Fields.GetValueOrDefault(PlanFields.FollowsKey);
    string? kind = entry.Fields.GetValueOrDefault(PlanFields.FollowsKind);
    if (key is null || kind is null)
    {
      return null;
    }

    string? package = entry.Fields.GetValueOrDefault(PlanFields.FollowsPackage);
    CodeOwner owner = package is not null
      ? CodeOwner.ForPackage(package)
      : CodeOwner.ForBuildUnit(ItemId.Parse(entry.Fields[PlanFields.FollowsComponentId]!), ItemId.Parse(entry.Fields[PlanFields.FollowsBuildUnitId]!));
    return PlanItemRef.ForCode(Enum.Parse<ItemKind>(kind), owner, CodeKey.Parse(key));
  }

  private static IReadOnlyDictionary<string, string?> FollowsFieldsOf(PlanItemRef moved)
  {
    return new Dictionary<string, string?>
    {
      [PlanFields.FollowsKind] = moved.Kind.ToString(),
      [PlanFields.FollowsComponentId] = moved.CodeOwner!.ComponentId?.Value,
      [PlanFields.FollowsBuildUnitId] = moved.CodeOwner.BuildUnitId?.Value,
      [PlanFields.FollowsPackage] = moved.CodeOwner.PackageKey,
      [PlanFields.FollowsKey] = moved.CodeKey!.Value,
    };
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

  // How often the flow uses each member the edit touches, before and after it.
  private static IEnumerable<FlowUseCount> CountsChangedBy(PlanEdit edit, SoftwareSystem shown)
  {
    PlanItemRef item = edit.Item;
    (IReadOnlyList<LinkEnd> usesBefore, IReadOnlyList<LinkEnd> usesAfter) = UsesChangedBy(edit, shown);
    foreach (LinkEnd used in usesBefore.Concat(usesAfter).Distinct())
    {
      int before = UsesIn(shown, item.CodeOwner!, item.CodeKey!, used);
      int after = before - usesBefore.Count(end => end == used) + usesAfter.Count(end => end == used);
      yield return new FlowUseCount(used, before, after);
    }
  }

  // The members the step the edit changes, and the steps inside it, use before and after it. An
  // edit changes only the step's own use; a move changes none.
  private static (IReadOnlyList<LinkEnd> Before, IReadOnlyList<LinkEnd> After) UsesChangedBy(PlanEdit edit, SoftwareSystem shown)
  {
    PlanItemRef item = edit.Item;
    FlowStep? step = shown.FlowStepOf(item.CodeOwner!, item.CodeKey!, item.StepKey!);
    LinkEnd[] none = Array.Empty<LinkEnd>();
    return edit.Kind switch
    {
      PlanEditKind.Add => (none, UsesOf(FlowStepEntry.UsesIn(edit.Fields))),
      PlanEditKind.Edit => (UsesOf(step?.Uses), UsesOf(edit.Fields.ContainsKey(PlanFields.Uses) ? FlowStepEntry.UsesIn(edit.Fields) : step?.Uses)),
      _ => (step is null ? none : UsesInside(step, item, shown), none),
    };
  }

  private static LinkEnd[] UsesOf(LinkEnd? uses) => uses is null ? Array.Empty<LinkEnd>() : new[] { uses };

  // Every use in a step and the steps inside it, but those the plan already removes.
  private static IReadOnlyList<LinkEnd> UsesInside(FlowStep step, PlanItemRef item, SoftwareSystem shown)
  {
    if (shown.IsRemoved(PlanItemRef.ForFlowStep(item.CodeOwner!, item.CodeKey!, step.Key)))
    {
      return Array.Empty<LinkEnd>();
    }

    IEnumerable<LinkEnd> inside = step.Branches.SelectMany(branch => branch.Steps).SelectMany(inner => UsesInside(inner, item, shown));
    return UsesOf(step.Uses).Concat(inside).ToList();
  }

  // The entries with a calls link added or removed. Undoing what the plan did to the link drops
  // its entry; a link already as wanted needs none.
  private static IReadOnlyList<PlanEntry> WithCallsLink(IReadOnlyList<PlanEntry> entries, Integration link, PlanEntryChange change, PlannedSystem planned)
  {
    PlanItemRef item = planned.ActualPlaceOf(PlanItemRef.ForLink(link));
    PlanEntry? existing = entries.FirstOrDefault(entry => entry.Item == item);
    if (existing is not null)
    {
      return existing.Change == change ? entries : entries.Where(entry => !ReferenceEquals(entry, existing)).ToList();
    }

    bool exists = planned.Shown.AllLinks().Any(candidate => candidate.IsSameLinkAs(link));
    if (exists == (change == PlanEntryChange.Added))
    {
      return entries;
    }

    return entries.Append(PlanEntry.For(item, change, NoFields)).ToList();
  }

  private static IReadOnlyDictionary<string, string?> WithoutId(IReadOnlyDictionary<string, string?> fields)
  {
    return fields
      .Where(field => field.Key != PlanFields.Id && field.Key != PlanFields.ComponentId)
      .ToDictionary(field => field.Key, field => field.Value);
  }
}
