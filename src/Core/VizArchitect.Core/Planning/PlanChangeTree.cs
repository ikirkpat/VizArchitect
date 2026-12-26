using System.Globalization;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Builds a plan's change tree, which follows the map: the system, its components, build units,
/// namespaces or folders, and types. A member's change shows on its type, a removed box shows
/// without what's inside it, and a link sits under the box its source is drawn in. A change to a
/// method's flow shows under the method, under its type, with the method's calls links beside it.
/// A code link a move took along shows under its new source, though it has no entry of its own.
/// Each entry says whether the plan changes it itself: an entry the tree starts from, as opposed to
/// one listed only for holding those.
/// </summary>
public static class PlanChangeTree
{
  /// <summary>The kind label of the system's entry.</summary>
  public const string SystemKindLabel = "«system»";

  /// <summary>The kind label of an external system's entry.</summary>
  public const string ExternalSystemKindLabel = "«external system»";

  /// <summary>The kind label of a link's entry.</summary>
  public const string LinkKindLabel = "«link»";

  private const string MemberUseKindLabel = "«member use»";
  private const string DecisionKindLabel = "«decision»";
  private const string LoopKindLabel = "«loop»";
  private const string TryBlockKindLabel = "«try block»";
  private const string ExitKindLabel = "«exit»";
  private const string InnerFunctionKindLabel = "«inner function»";
  private const string MemberKindLabel = "«member»";
  private const string RenamedFormat = "renamed from {0}";
  private const string MovedFormat = "moved from {0}";
  private const string TakenOutFormat = "taken out of {0}";
  private const string InOwnerFormat = "{0} in {1}";
  private const string WhatSeparator = ", ";

  /// <summary>The kind label of a flow step's entry, such as «decision».</summary>
  public static string FlowStepKindLabelOf(FlowNodeKind kind)
  {
    return kind switch
    {
      FlowNodeKind.MemberUse => MemberUseKindLabel,
      FlowNodeKind.Decision => DecisionKindLabel,
      FlowNodeKind.Loop => LoopKindLabel,
      FlowNodeKind.TryBlock => TryBlockKindLabel,
      FlowNodeKind.Exit => ExitKindLabel,
      FlowNodeKind.InnerFunction => InnerFunctionKindLabel,
      _ => MemberKindLabel,
    };
  }

  /// <summary>
  /// The tree: the system's entry holding every other, or none when the plan changes nothing.
  /// </summary>
  /// <param name="planned">The system as planned.</param>
  /// <param name="actual">The actual state, for what renamed and moved items were before.</param>
  public static IReadOnlyList<PlanChangeNode> Build(PlannedSystem planned, SoftwareSystem actual)
  {
    SoftwareSystem shown = planned.Shown;
    Dictionary<PlanItemRef, PlanItemRef?> parents = new Dictionary<PlanItemRef, PlanItemRef?>();
    HashSet<PlanItemRef> ownChanges = new HashSet<PlanItemRef>();
    foreach (PlanItemRef changed in planned.ChangedPlaces.Concat(planned.FollowedLinkPlaces()))
    {
      PlanItemRef? place = ShownEntryOf(changed, shown);
      ownChanges.Add(place);
      while (place is not null && !parents.ContainsKey(place))
      {
        PlanItemRef? parent = TreeParentOf(place, planned);
        parents[place] = parent;
        place = parent;
      }
    }

    foreach (PlanItemRef link in parents.Keys.Where(place => place.Link is not null).ToList())
    {
      PlanItemRef source = PlanItemRef.ForEnd(link.Link!.Source);
      if (parents.ContainsKey(source))
      {
        parents[link] = source;
      }
    }

    ILookup<PlanItemRef?, PlanItemRef> children = parents.ToLookup(pair => pair.Value, pair => pair.Key);
    TreeParts parts = new TreeParts(children, ownChanges, planned, actual);
    IEnumerable<PlanItemRef> topPlaces = children[null];
    return NodesFor(topPlaces, parts);
  }

  private static List<PlanChangeNode> NodesFor(IEnumerable<PlanItemRef> places, TreeParts parts)
  {
    return places
      .Select(place => NodeFor(place, parts))
      .OrderBy(node => node.Item.IsLink)
      .ThenBy(node => node.Item.Kind)
      .ThenBy(node => node.Name, StringComparer.Ordinal)
      .ToList();
  }

  private static PlanChangeNode NodeFor(PlanItemRef place, TreeParts parts)
  {
    PlannedSystem planned = parts.Planned;
    SoftwareSystem shown = planned.Shown;
    IReadOnlyDictionary<string, string?>? flaggedFields = planned.FlaggedAdditionAt(place)?.Fields;
    string name = flaggedFields?.GetValueOrDefault(PlanFields.Name) ?? PlanItemNames.Of(place, shown);
    string kindLabel = flaggedFields?.GetValueOrDefault(PlanFields.KindLabel) ?? KindLabelOf(place, shown);
    PlanStatusSet status = planned.StatusOf(place);
    string? what = WhatOf(place, planned, parts.Actual);
    IEnumerable<PlanItemRef> childPlaces = parts.Children[place];
    List<PlanChangeNode> children = NodesFor(childPlaces, parts);
    bool isOwnChange = parts.OwnChanges.Contains(place);
    PlanItemRef? follows = FollowsOf(place, planned);
    return new PlanChangeNode(place, name, kindLabel, status, what, children, isOwnChange, follows);
  }

  // What every node of one tree is built from. The own changes are the places the tree starts
  // from: each changed or flagged item as it shows (a member as its type), and each followed link.
  private sealed record TreeParts(
    ILookup<PlanItemRef?, PlanItemRef> Children,
    IReadOnlySet<PlanItemRef> OwnChanges,
    PlannedSystem Planned,
    SoftwareSystem Actual);

  // The entry a change shows as: the outermost removed box it's inside, else its type for a
  // member, else itself.
  private static PlanItemRef ShownEntryOf(PlanItemRef place, SoftwareSystem shown)
  {
    PlanItemRef? outermostRemoved = null;
    PlanItemRef? parent = place.ParentOf(shown);
    while (parent is not null)
    {
      if (shown.IsRemoved(parent))
      {
        outermostRemoved = parent;
      }

      parent = parent.ParentOf(shown);
    }

    return outermostRemoved ?? TypeOfMember(place, shown);
  }

  // A link sits under the box its source is drawn in (the system, when that's the source);
  // everything else under what holds it, so a package's place in a group sits under the group it's
  // in, or under the system when it's in none. A node taken out of its region sits under that one.
  private static PlanItemRef? TreeParentOf(PlanItemRef place, PlannedSystem planned)
  {
    SoftwareSystem shown = planned.Shown;
    if (place.Node is not null && shown.RegionOf(place.Node) is null && planned.RegionLeftBy(place) is PlanItemRef left)
    {
      return left;
    }

    if (place.Link is not null)
    {
      PlanItemRef source = PlanItemRef.ForEnd(place.Link.Source);
      return source.ParentOf(shown) ?? source;
    }

    return place.ParentOf(shown);
  }

  private static PlanItemRef TypeOfMember(PlanItemRef place, SoftwareSystem shown)
  {
    PlanItemRef current = place;
    while (current.IsCodeNode && current.Kind == ItemKind.Member && current.ParentOf(shown) is PlanItemRef parent)
    {
      current = parent;
    }

    return current;
  }

  /// <summary>
  /// The label shown above an item's name, such as «component»; empty for code that isn't here.
  /// </summary>
  public static string KindLabelOf(PlanItemRef place, SoftwareSystem system)
  {
    if (place.Link is not null)
    {
      return LinkKindLabel;
    }

    if (place.IsCodeNode)
    {
      return system.CodeNodeOf(place.CodeOwner!, place.CodeKey!)?.KindLabel ?? string.Empty;
    }

    if (place.IsFlowStep)
    {
      FlowStep? step = system.FlowStepOf(place.CodeOwner!, place.CodeKey!, place.StepKey!);
      return step is null ? string.Empty : FlowStepKindLabelOf(step.Kind);
    }

    if (place.Node is not null)
    {
      return KindLabelOf(place.PlacedItem, system);
    }

    return place.Kind switch
    {
      ItemKind.Region => CodeMapBuilder.RegionKindLabel,
      ItemKind.System => SystemKindLabel,
      ItemKind.Component => CodeMapBuilder.ComponentKindLabel,
      ItemKind.BuildUnit => CodeMapBuilder.BuildUnitKindLabel,
      ItemKind.ExternalSystem => ExternalSystemKindLabel,
      ItemKind.PackageGroup => CodeMapBuilder.PackageGroupKindLabel,
      _ => CodeMapBuilder.PackageKindLabel,
    };
  }

  // What a rename or move was from, from the item's change; null for anything else.
  // The moved code item a link change came with, at its place in the shown system; null for the rest.
  private static PlanItemRef? FollowsOf(PlanItemRef place, PlannedSystem planned)
  {
    PlanEntry? entry = planned.EntryAt(place);
    PlanItemRef? follows = entry is null ? null : PlanEditor.FollowsOf(entry);
    return follows is null ? null : planned.ShownPlaceOf(follows);
  }

  // Where an item was before the plan moved it: its old parent, and for a move to another build
  // unit or package, the one it left.
  private static string MovedFromOf(PlanItemRef actualPlace, SoftwareSystem actual, bool isOwnerMove)
  {
    PlanItemRef? actualParent = actualPlace.ParentOf(actual);
    string parentName = actualParent is null ? string.Empty : PlanItemNames.Of(actualParent, actual);
    if (!isOwnerMove)
    {
      return parentName;
    }

    string ownerName = CodePaths.OwnerNameOf(actual, actualPlace.CodeOwner!);
    bool isInsideACodeItem = actualParent?.IsCodeNode == true;
    return isInsideACodeItem ? string.Format(CultureInfo.InvariantCulture, InOwnerFormat, parentName, ownerName) : ownerName;
  }

  private static string? WhatOf(PlanItemRef place, PlannedSystem planned, SoftwareSystem actual)
  {
    PlanEntry? entry = planned.EntryAt(place);
    if (entry?.Change != PlanEntryChange.Changed)
    {
      return null;
    }

    PlanItemRef actualPlace = planned.ActualPlaceOf(place);
    if (place.Node is not null)
    {
      Region? from = actual.RegionOf(actualPlace.Node!);
      string format = planned.Shown.RegionOf(place.Node) is null ? TakenOutFormat : MovedFormat;
      return from is null ? null : string.Format(CultureInfo.InvariantCulture, format, from.Name);
    }

    List<string> notes = new List<string>();
    if (entry.Fields.ContainsKey(PlanFields.Name) || entry.Fields.ContainsKey(PlanFields.Id))
    {
      notes.Add(string.Format(CultureInfo.InvariantCulture, RenamedFormat, PlanItemNames.Of(actualPlace, actual)));
    }

    bool isOwnerMove = PlanFields.OwnerFields.Any(entry.Fields.ContainsKey);
    if (entry.Fields.ContainsKey(PlanFields.ComponentId) || entry.Fields.ContainsKey(PlanFields.Parent) || isOwnerMove)
    {
      string from = MovedFromOf(actualPlace, actual, isOwnerMove);
      notes.Add(string.Format(CultureInfo.InvariantCulture, MovedFormat, from));
    }

    return notes.Count == 0 ? null : string.Join(WhatSeparator, notes);
  }
}
