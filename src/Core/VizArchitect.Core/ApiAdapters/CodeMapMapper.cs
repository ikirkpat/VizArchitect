using VizArchitect.Core.Api;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Finding;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Turns code level requests into Core's terms, and code levels into the DTOs front ends draw.
/// </summary>
public static class CodeMapMapper
{
  /// <summary>
  /// What a request asks for, in Core's terms.
  /// </summary>
  public static CodeMapQuery ToQuery(CodeMapRequest request)
  {
    CodeScope scope = ToDomain(request.Scope);
    List<CodeBoxKey> expanded = request.Expanded.Select(ToDomain).ToList();
    IReadOnlyCollection<CodeBoxRef> collapsedRefs = request.Collapsed ?? Array.Empty<CodeBoxRef>();
    List<CodeBoxKey> collapsed = collapsedRefs.Select(ToDomain).ToList();

    return new CodeMapQuery(
      scope,
      expanded,
      request.ShowsPlatformLibraries,
      request.Grouping,
      request.ShowsExternalPackages,
      request.ShowsOtherBuildUnits,
      collapsed,
      request.ShowsRegions);
  }

  /// <summary>
  /// A code level, as a DTO.
  /// </summary>
  /// <param name="map">The level.</param>
  /// <param name="focus">Which boxes Diffs Only hides under the open plan; null with no plan open.</param>
  /// <param name="isDiffsOnly">Whether to leave out the boxes <paramref name="focus"/> hides, and every line to them.</param>
  /// <param name="openedDiffs">The boxes an opening of diffs opened, outermost first; null when none was asked.</param>
  /// <param name="callStack">The boxes an opening of diffs found on the call stack; null when none was asked.</param>
  public static CodeMapDto ToDto(
    CodeMap map,
    DiffFocusResult<CodeBoxKey>? focus = null,
    bool isDiffsOnly = false,
    IReadOnlyList<CodeBoxKey>? openedDiffs = null,
    IReadOnlyList<CodeBoxKey>? callStack = null)
  {
    IEnumerable<CodeMapLine> shownLines = map.Lines;
    if (focus is not null && isDiffsOnly)
    {
      shownLines = shownLines.Where(line => !focus.IsOutside(line.From) && !focus.IsOutside(line.To));
    }

    List<CodeBoxDto> boxes = ShownBoxes(map.Boxes, focus, isDiffsOnly).Select(box => ToDto(box, focus, isDiffsOnly)).ToList();
    List<CodeLineDto> lines = shownLines.Select(ToDto).ToList();
    List<CodeCrumbDto> path = map.Path.Select(ToDto).ToList();
    List<CodeBoxRef>? opened = openedDiffs?.Select(ToRef).ToList();
    List<CodeBoxRef>? onCallStack = callStack?.Select(ToRef).ToList();
    return new CodeMapDto(boxes, lines, path, opened, onCallStack);
  }

  /// <summary>A box an Api ref names, in Core's terms.</summary>
  public static CodeBoxKey ToDomain(CodeBoxRef box)
  {
    CodeOwner owner = SystemMapper.ToDomain(box.Owner);
    return new CodeBoxKey(owner, box.Key);
  }

  /// <summary>A box, as the Api names it.</summary>
  public static CodeBoxRef ToRef(CodeBoxKey box)
  {
    CodeOwnerRef owner = SystemMapper.ToRef(box.Owner);
    return new CodeBoxRef(owner, box.Key);
  }

  /// <summary>An item Find turned up, as a DTO.</summary>
  /// <param name="item">The item.</param>
  /// <param name="planned">The open plan's view of the system, or null with no plan open.</param>
  public static FoundItemDto ToDto(FoundItem item, PlannedSystem? planned = null)
  {
    CodeScopeRef? level = item.Level is null ? null : ToRef(item.Level);
    CodeBoxRef? box = item.Box is null ? null : ToRef(item.Box);
    PlanStatusDto? status = planned is null ? null : PlanMapper.StatusOf(planned, PlanItemOf(item));
    return new FoundItemDto(item.Name, item.KindLabel, item.Context, item.Place, level, item.ItemId, box, status);
  }

  /// <summary>A level an Api ref names, in Core's terms.</summary>
  public static CodeScope ToDomain(CodeScopeRef scope)
  {
    if (scope.IsWorld)
    {
      return CodeScope.ForWorld();
    }

    if (scope.Box is CodeBoxRef box)
    {
      return CodeScope.ForBox(ToDomain(box));
    }

    if (scope.ComponentId is ItemId componentId)
    {
      return CodeScope.ForComponent(componentId);
    }

    return CodeScope.ForSystem();
  }

  private static CodeScopeRef ToRef(CodeScope scope)
  {
    if (scope.IsWorld)
    {
      return CodeScopeRef.ForWorld();
    }

    if (scope.Box is not null)
    {
      return CodeScopeRef.ForBox(ToRef(scope.Box));
    }

    if (scope.ComponentId is ItemId componentId)
    {
      return CodeScopeRef.ForComponent(componentId);
    }

    return CodeScopeRef.ForSystem();
  }

  // The boxes, without the ones a diffs-only read leaves out.
  private static IEnumerable<CodeMapBox> ShownBoxes(IEnumerable<CodeMapBox> boxes, DiffFocusResult<CodeBoxKey>? focus, bool isDiffsOnly)
  {
    if (focus is null || !isDiffsOnly)
    {
      return boxes;
    }

    return boxes.Where(box => !focus.IsOutside(box.Key));
  }

  private static CodeBoxDto ToDto(CodeMapBox box, DiffFocusResult<CodeBoxKey>? focus, bool isDiffsOnly)
  {
    List<CodeBoxDto> children = ShownBoxes(box.Children, focus, isDiffsOnly).Select(child => ToDto(child, focus, isDiffsOnly)).ToList();
    bool isMarkedNew = box.Status?.IsMarkedNew == true;
    BaseTypesDto? baseTypes = ToDto(box.BaseTypes);
    DiffMarksDto diffMarks = focus?.MarksOf(box.Key) ?? default;
    bool hasLeftOutNeighbors = isDiffsOnly && focus?.HasLeftOutNeighbors(box.Key) == true;

    return new CodeBoxDto(
      ToRef(box.Key),
      box.Name,
      box.KindLabel,
      box.Kind,
      box.Ownership,
      box.CanExpand,
      box.IsExpanded,
      box.IsAtEdge,
      children,
      box.Status?.LastGeneratedAt,
      box.Status?.CodeProblem,
      isMarkedNew,
      baseTypes,
      box.Distance,
      Description: box.Description,
      Details: box.Details,
      PlanStatus: PlanMapper.ToDto(box.PlanStatus),
      HasFlow: box.HasFlow,
      DiffMarks: diffMarks,
      HasLeftOutNeighbors: hasLeftOutNeighbors,
      Region: ToDto(box.Region));
  }

  private static RegionLookDto? ToDto(RegionLook? look)
  {
    if (look is null)
    {
      return null;
    }

    RegionArrangementDto arrangement = look.Arrangement is null ? new RegionArrangementDto() : RegionMapper.ToDto(look.Arrangement);
    return new RegionLookDto(look.Shape, look.IsHollow, look.Color, arrangement, look.SubRegionOrder, look.MiddleRegionId);
  }

  private static BaseTypesDto? ToDto(CodeBaseTypes? baseTypes)
  {
    if (baseTypes is null)
    {
      return null;
    }

    return new BaseTypesDto(baseTypes.Inherits, baseTypes.Implements);
  }

  private static CodeLineDto ToDto(CodeMapLine line)
  {
    CodeBoxRef from = ToRef(line.From);
    CodeBoxRef to = ToRef(line.To);
    MismatchDto? mismatch = line.Mismatch is null ? null : ToDto(line.Mismatch);
    List<PatternCountDto> breakdown = line.Breakdown.Select(ToDto).ToList();
    IntegrationRef? link = line.SavedLink is null ? null : SystemMapper.ToRef(line.SavedLink);
    LinkPointNamesDto? linkPoints = line.SavedLink is null ? null : PointNamesOf(line.SavedLink);
    PlanStatusDto? status = PlanMapper.ToDto(line.PlanStatus);
    if (line.PatternId is null)
    {
      return new CodeLineDto(from, to, null, line.Count, mismatch, ArrowHeadStyle.Open, breakdown, line.IsRollUp, link, line.IsMissingReference, linkPoints, status, line.IsWhollyRemoved);
    }

    IntegrationPattern pattern = IntegrationCatalog.BuiltIn.Pattern(line.PatternId);
    return new CodeLineDto(from, to, pattern.Name, line.Count, mismatch, pattern.ArrowHead, breakdown, line.IsRollUp, link, line.IsMissingReference, linkPoints, status, line.IsWhollyRemoved);
  }

  private static LinkPointNamesDto PointNamesOf(Integration link)
  {
    string sourcePointName = IntegrationCatalog.BuiltIn.SourcePoint(link.SourcePointId).Name;
    string targetPointName = IntegrationCatalog.BuiltIn.TargetPoint(link.TargetPointId).Name;
    return new LinkPointNamesDto(sourcePointName, targetPointName);
  }

  private static PatternCountDto ToDto(CodePatternCount count)
  {
    string patternName = IntegrationCatalog.BuiltIn.Pattern(count.PatternId).Name;
    if (count.Parts.Count == 0)
    {
      return new PatternCountDto(patternName, count.Count);
    }

    List<PatternCountDto> parts = count.Parts.Select(ToDto).ToList();
    return new PatternCountDto(patternName, count.Count, parts);
  }

  private static MismatchDto ToDto(CodeMismatch mismatch)
  {
    BuildUnitRef buildUnit = new BuildUnitRef(mismatch.BuildUnit.ComponentId, mismatch.BuildUnit.Id);
    return new MismatchDto(buildUnit, mismatch.BuildUnitName, mismatch.LastGeneratedAt, mismatch.CanRefresh);
  }

  /// <summary>Maps one step of the way down to a scope.</summary>
  public static CodeCrumbDto ToDto(CodeCrumb crumb)
  {
    return new CodeCrumbDto(crumb.Name, ToRef(crumb.Scope));
  }

  // A found item's place in the plan: a code node, else a build unit (found on its component's
  // level), else a component.
  private static Planning.PlanItemRef PlanItemOf(FoundItem item)
  {
    if (item.Box is CodeBoxKey box && box.Key is CodeKey key && item.Kind is CodeNodeKind kind)
    {
      return Planning.PlanItemRef.ForCode(SoftwareSystem.ItemKindOf(kind), box.Owner, key);
    }

    if (item.Box?.Owner.RegionId is ItemId regionId)
    {
      return Planning.PlanItemRef.ForRegion(regionId);
    }

    if (item.ComponentId is not null)
    {
      return Planning.PlanItemRef.ForBuildUnit(item.ComponentId, item.ItemId!);
    }

    return Planning.PlanItemRef.ForComponent(item.ItemId!);
  }
}
