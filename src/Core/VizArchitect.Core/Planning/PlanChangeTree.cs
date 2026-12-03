using System.Globalization;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Builds a plan's change tree, which follows the map: the system, its components, build units,
/// namespaces or folders, and types. A member's change shows on its type, a removed box shows
/// without what's inside it, and a link sits under the box its source is drawn in.
/// </summary>
public static class PlanChangeTree
{
  /// <summary>The kind label of the system's entry.</summary>
  public const string SystemKindLabel = "«system»";

  /// <summary>The kind label of an external system's entry.</summary>
  public const string ExternalSystemKindLabel = "«external system»";

  /// <summary>The kind label of a link's entry.</summary>
  public const string LinkKindLabel = "«link»";

  private const string RenamedFormat = "renamed from {0}";
  private const string MovedFormat = "moved from {0}";
  private const string WhatSeparator = ", ";

  /// <summary>
  /// The tree: the system's entry holding every other, or none when the plan changes nothing.
  /// </summary>
  /// <param name="planned">The system as planned.</param>
  /// <param name="actual">The actual state, for what renamed and moved items were before.</param>
  public static IReadOnlyList<PlanChangeNode> Build(PlannedSystem planned, SoftwareSystem actual)
  {
    SoftwareSystem shown = planned.Shown;
    Dictionary<PlanItemRef, PlanItemRef?> parents = new Dictionary<PlanItemRef, PlanItemRef?>();
    foreach (PlanItemRef changed in planned.ChangedPlaces)
    {
      PlanItemRef? place = ShownEntryOf(changed, shown);
      while (place is not null && !parents.ContainsKey(place))
      {
        PlanItemRef? parent = TreeParentOf(place, shown, actual);
        parents[place] = parent;
        place = parent;
      }
    }

    ILookup<PlanItemRef?, PlanItemRef> children = parents.ToLookup(pair => pair.Value, pair => pair.Key);
    return NodesFor(children[null], children, planned, actual);
  }

  private static List<PlanChangeNode> NodesFor(
    IEnumerable<PlanItemRef> places,
    ILookup<PlanItemRef?, PlanItemRef> children,
    PlannedSystem planned,
    SoftwareSystem actual)
  {
    return places
      .Select(place => NodeFor(place, children, planned, actual))
      .OrderBy(node => node.Item.IsLink)
      .ThenBy(node => node.Item.Kind)
      .ThenBy(node => node.Name, StringComparer.Ordinal)
      .ToList();
  }

  private static PlanChangeNode NodeFor(
    PlanItemRef place,
    ILookup<PlanItemRef?, PlanItemRef> children,
    PlannedSystem planned,
    SoftwareSystem actual)
  {
    SoftwareSystem shown = planned.Shown;
    IReadOnlyDictionary<string, string?>? flaggedFields = planned.FlaggedAdditionAt(place)?.Fields;
    return new PlanChangeNode(
      place,
      flaggedFields?.GetValueOrDefault(PlanFields.Name) ?? PlanItemNames.Of(place, shown),
      flaggedFields?.GetValueOrDefault(PlanFields.KindLabel) ?? KindLabelOf(place, shown),
      planned.StatusOf(place),
      WhatOf(place, planned, actual),
      NodesFor(children[place], children, planned, actual));
  }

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

  // A link sits under the box its source is drawn in (the system, when that's the source); a
  // package's place in a group under the group it joins, or else the group it leaves; everything
  // else under what holds it.
  private static PlanItemRef? TreeParentOf(PlanItemRef place, SoftwareSystem shown, SoftwareSystem actual)
  {
    if (place.Link is not null)
    {
      PlanItemRef source = PlanItemRef.ForEnd(place.Link.Source);
      return source.ParentOf(shown) ?? source;
    }

    if (place.Kind == ItemKind.PackageGroupMember
      && shown.GroupOfPackage(place.PackageName!) is null
      && actual.GroupOfPackage(place.PackageName!) is PackageGroup left
      && shown.PackageGroups.Any(group => group.Id == left.Id))
    {
      return PlanItemRef.ForPackageGroup(left.Id);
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

  private static string KindLabelOf(PlanItemRef place, SoftwareSystem system)
  {
    if (place.Link is not null)
    {
      return LinkKindLabel;
    }

    if (place.IsCodeNode)
    {
      return system.CodeNodeOf(place.CodeOwner!, place.CodeKey!)?.KindLabel ?? string.Empty;
    }

    return place.Kind switch
    {
      ItemKind.System => SystemKindLabel,
      ItemKind.Component => CodeMapBuilder.ComponentKindLabel,
      ItemKind.BuildUnit => CodeMapBuilder.BuildUnitKindLabel,
      ItemKind.ExternalSystem => ExternalSystemKindLabel,
      ItemKind.PackageGroup => CodeMapBuilder.PackageGroupKindLabel,
      _ => CodeMapBuilder.PackageKindLabel,
    };
  }

  // What a rename or move was from, from the item's change; null for anything else.
  private static string? WhatOf(PlanItemRef place, PlannedSystem planned, SoftwareSystem actual)
  {
    PlanEntry? entry = planned.EntryAt(place);
    if (entry?.Change != PlanEntryChange.Changed)
    {
      return null;
    }

    PlanItemRef actualPlace = planned.ActualPlaceOf(place);
    List<string> notes = new List<string>();
    if (entry.Fields.ContainsKey(PlanFields.Name) || entry.Fields.ContainsKey(PlanFields.Id))
    {
      notes.Add(string.Format(CultureInfo.InvariantCulture, RenamedFormat, PlanItemNames.Of(actualPlace, actual)));
    }

    if (entry.Fields.ContainsKey(PlanFields.ComponentId) || entry.Fields.ContainsKey(PlanFields.Parent))
    {
      PlanItemRef? actualParent = actualPlace.ParentOf(actual);
      string from = actualParent is null ? string.Empty : PlanItemNames.Of(actualParent, actual);
      notes.Add(string.Format(CultureInfo.InvariantCulture, MovedFormat, from));
    }

    return notes.Count == 0 ? null : string.Join(WhatSeparator, notes);
  }
}
