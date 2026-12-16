using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Lays a plan over the actual state: copies it and applies each entry through
/// <see cref="SoftwareSystem"/>'s own methods, so the domain rules are checked in one place. An
/// added item the code now has is flagged with <see cref="AlreadyInCodeReason"/>; any other entry
/// a rule refuses is flagged with Core's message. Flagged entries are left out.
/// </summary>
public static class OverlayMerge
{
  /// <summary>Why an added item the code now has is flagged.</summary>
  public const string AlreadyInCodeReason = "This already exists in the code.";

  /// <summary>
  /// The system as planned. Entries are applied in <see cref="PlanEntry.Rank"/> order: changes,
  /// then removals, then additions, parents before what's inside them. An entry a rule refuses is
  /// tried again once the others are in, in rounds, since a change can rely on a later addition
  /// (a code item moved into a namespace the plan adds); one that still doesn't fit is flagged with
  /// its last reason. Flow steps go last, once
  /// every member is in place: added and changed ones in rounds, since a step can be placed after
  /// or inside another planned step, then removed ones.
  /// </summary>
  /// <param name="actual">The actual state.</param>
  /// <param name="plan">The plan laid over it.</param>
  /// <param name="signature">
  /// What counts as a member's signature change, whose links, callers and flow steps the planned
  /// system marks; <see cref="SignatureRule.NamesOnly"/> when not given.
  /// </param>
  public static PlannedSystem Build(SoftwareSystem actual, Plan plan, SignatureRule? signature = null)
  {
    SoftwareSystem shown = actual.Copy();
    ShownPlaces places = new ShownPlaces();
    Dictionary<PlanItemRef, PlanEntry> entriesByShownPlace = new Dictionary<PlanItemRef, PlanEntry>();
    List<PlanFlag> flags = new List<PlanFlag>();

    foreach (PlanEntry entry in plan.Entries.Where(entry => !entry.Item.IsFlowStep).OrderBy(entry => entry.Rank))
    {
      Apply(entry, actual, shown, places, entriesByShownPlace, flags);
    }

    RetryRefused(shown, places, entriesByShownPlace, flags);

    List<PlanEntry> steps = plan.Entries.Where(entry => entry.Item.IsFlowStep).ToList();
    List<PlanEntry> waiting = steps.Where(entry => entry.Change != PlanEntryChange.Removed).ToList();
    while (waiting.Count > 0)
    {
      List<PlanEntry> applied = waiting.Where(entry => TryApply(entry, shown, places, entriesByShownPlace)).ToList();
      if (applied.Count == 0)
      {
        break;
      }

      waiting = waiting.Except(applied).ToList();
    }

    foreach (PlanEntry entry in waiting.Concat(steps.Where(entry => entry.Change == PlanEntryChange.Removed)))
    {
      Apply(entry, actual, shown, places, entriesByShownPlace, flags);
    }

    SignatureRule rule = signature ?? SignatureRule.NamesOnly;
    return new PlannedSystem(actual, shown, places, entriesByShownPlace, flags, rule);
  }

  private static void Apply(
    PlanEntry entry,
    SoftwareSystem actual,
    SoftwareSystem shown,
    ShownPlaces places,
    Dictionary<PlanItemRef, PlanEntry> entriesByShownPlace,
    List<PlanFlag> flags)
  {
    try
    {
      if (IsAlreadyInCode(entry, actual))
      {
        flags.Add(new PlanFlag(entry, AlreadyInCodeReason));
        return;
      }

      PlanItemRef shownPlace = entry.ApplyTo(shown, places);
      entriesByShownPlace[shownPlace] = entry;
    }
    catch (DomainRuleException exception)
    {
      flags.Add(new PlanFlag(entry, exception.Message));
    }
  }

  // Tries the entries a rule refused again, in rounds, while any round fits one more; each that
  // fits loses its flag. An entry already in the code stays flagged.
  private static void RetryRefused(
    SoftwareSystem shown,
    ShownPlaces places,
    Dictionary<PlanItemRef, PlanEntry> entriesByShownPlace,
    List<PlanFlag> flags)
  {
    bool isAnyApplied = true;
    while (isAnyApplied)
    {
      List<PlanFlag> refused = flags.Where(flag => flag.Reason != AlreadyInCodeReason).ToList();
      List<PlanFlag> applied = refused.Where(flag => TryApply(flag.Entry, shown, places, entriesByShownPlace)).ToList();
      flags.RemoveAll(applied.Contains);
      isAnyApplied = applied.Count > 0;
    }
  }

  // Applies a flow step entry if it fits yet; one that doesn't waits for the next round.
  private static bool TryApply(PlanEntry entry, SoftwareSystem shown, ShownPlaces places, Dictionary<PlanItemRef, PlanEntry> entriesByShownPlace)
  {
    try
    {
      entriesByShownPlace[entry.ApplyTo(shown, places)] = entry;
      return true;
    }
    catch (DomainRuleException)
    {
      return false;
    }
  }

  // Checked before the rules, so the planner reads good news rather than "already in use": an
  // added code node, package or code link generation has read, or a build unit on a taken code path.
  // A code node counts when its key matches, or when its owner has one of the same kind and name
  // under the same parent (by namespace or by folder), since a planned key can't always guess the
  // one the language will make.
  private static bool IsAlreadyInCode(PlanEntry entry, SoftwareSystem actual)
  {
    if (entry.Change != PlanEntryChange.Added)
    {
      return false;
    }

    PlanItemRef item = entry.Item;
    if (item.Link is Integration link)
    {
      return CodeLinksOf(actual).Contains(link);
    }

    if (item.IsCodeNode)
    {
      return actual.CodeNodeOf(item.CodeOwner!, item.CodeKey!) is not null || HasNodeNamedLike(entry, actual);
    }

    if (item.Kind == ItemKind.ExternalPackage)
    {
      return actual.ExternalPackages.Any(package => package.Key == item.CodeOwner!.PackageKey);
    }

    if (item.Kind == ItemKind.BuildUnit && entry.Fields.GetValueOrDefault(PlanFields.CodePath) is string pathText)
    {
      CodePath codePath = CodePath.Parse(pathText);
      return actual.Components.SelectMany(component => component.BuildUnits).Any(buildUnit => buildUnit.CodePath == codePath);
    }

    return false;
  }

  private static bool HasNodeNamedLike(PlanEntry entry, SoftwareSystem actual)
  {
    PlanItemRef item = entry.Item;
    CodeNodeKind kind = SoftwareSystem.CodeNodeKindOf(item.Kind);
    string? name = entry.Fields.GetValueOrDefault(PlanFields.Name);
    string? parentText = entry.Fields.GetValueOrDefault(PlanFields.Parent);
    CodeKey? parent = parentText is null ? null : CodeKey.Parse(parentText);

    return actual.CodeNodesOf(item.CodeOwner!).Any(node => node.Kind == kind
      && node.Name == name
      && (node.ParentIn(CodeGrouping.Namespace) == parent || node.ParentIn(CodeGrouping.Folder) == parent));
  }

  private static IEnumerable<Integration> CodeLinksOf(SoftwareSystem actual)
  {
    return actual.Components
      .SelectMany(component => component.BuildUnits)
      .Where(buildUnit => buildUnit.Code is not null)
      .SelectMany(buildUnit => buildUnit.Code!.Links);
  }
}
