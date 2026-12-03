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
  private const string LinkNameFormat = "{0} → {1}";
  private const string RenamedFormat = "renamed from {0}";
  private const string MovedFormat = "moved from {0}";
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
    foreach (PlanItemRef changed in planned.ChangedPlaces)
    {
      PlanItemRef? place = ShownEntryOf(changed, shown);
      while (place is not null && !parents.ContainsKey(place))
      {
        PlanItemRef? parent = TreeParentOf(place, shown);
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
      flaggedFields?.GetValueOrDefault(PlanFields.Name) ?? NameOf(place, shown),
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

  // A link sits under the box its source is drawn in (the system, when that's the source);
  // everything else under what holds it.
  private static PlanItemRef? TreeParentOf(PlanItemRef place, SoftwareSystem shown)
  {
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

  private static string NameOf(PlanItemRef place, SoftwareSystem system)
  {
    if (place.Link is not null)
    {
      string source = NameOf(PlanItemRef.ForEnd(place.Link.Source), system);
      string target = NameOf(PlanItemRef.ForEnd(place.Link.Target), system);
      return string.Format(CultureInfo.InvariantCulture, LinkNameFormat, source, target);
    }

    if (place.IsCodeNode)
    {
      return system.CodeNodeOf(place.CodeOwner!, place.CodeKey!)?.Name ?? place.CodeKey!.Value;
    }

    if (place.IsFlowStep)
    {
      return StepNameOf(place, system);
    }

    return place.Kind switch
    {
      ItemKind.System => system.Name,
      ItemKind.Component => system.Components.FirstOrDefault(component => component.Id == place.Id)?.Name ?? place.Id!.Value,
      ItemKind.BuildUnit => BuildUnitOf(place, system)?.Name ?? place.Id!.Value,
      ItemKind.ExternalSystem => system.ExternalSystems.FirstOrDefault(external => external.Id == place.Id)?.Name ?? place.Id!.Value,
      _ => system.ExternalPackages.FirstOrDefault(package => package.Key == place.CodeOwner!.PackageKey)?.Name ?? place.CodeOwner!.PackageKey!,
    };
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

    if (place.IsFlowStep)
    {
      FlowStep? step = system.FlowStepOf(place.CodeOwner!, place.CodeKey!, place.StepKey!);
      return step is null ? string.Empty : FlowStepKindLabelOf(step.Kind);
    }

    return place.Kind switch
    {
      ItemKind.System => SystemKindLabel,
      ItemKind.Component => CodeMapBuilder.ComponentKindLabel,
      ItemKind.BuildUnit => CodeMapBuilder.BuildUnitKindLabel,
      ItemKind.ExternalSystem => ExternalSystemKindLabel,
      _ => CodeMapBuilder.PackageKindLabel,
    };
  }

  // A step reads as the member it uses, its name, or its text, as its node on the flow does.
  private static string StepNameOf(PlanItemRef place, SoftwareSystem system)
  {
    FlowStep? step = system.FlowStepOf(place.CodeOwner!, place.CodeKey!, place.StepKey!);
    if (step?.Uses is LinkEnd uses)
    {
      return NameOf(PlanItemRef.ForEnd(uses), system);
    }

    return step?.Name ?? step?.Text ?? place.StepKey!;
  }

  private static BuildUnit? BuildUnitOf(PlanItemRef place, SoftwareSystem system)
  {
    return system.Components
      .Where(component => component.Id == place.ComponentId)
      .SelectMany(component => component.BuildUnits)
      .FirstOrDefault(buildUnit => buildUnit.Id == place.Id);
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
      notes.Add(string.Format(CultureInfo.InvariantCulture, RenamedFormat, NameOf(actualPlace, actual)));
    }

    if (entry.Fields.ContainsKey(PlanFields.ComponentId) || entry.Fields.ContainsKey(PlanFields.Parent))
    {
      PlanItemRef? actualParent = actualPlace.ParentOf(actual);
      string from = actualParent is null ? string.Empty : NameOf(actualParent, actual);
      notes.Add(string.Format(CultureInfo.InvariantCulture, MovedFormat, from));
    }

    return notes.Count == 0 ? null : string.Join(WhatSeparator, notes);
  }
}
