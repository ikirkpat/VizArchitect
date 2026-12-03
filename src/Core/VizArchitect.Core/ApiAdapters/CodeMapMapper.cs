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
  /// What a request asks for, in Core's terms, with the system's grouping.
  /// </summary>
  public static CodeMapQuery ToQuery(CodeMapRequest request, CodeGrouping grouping)
  {
    CodeScope scope = ToDomain(request.Scope);
    List<CodeBoxKey> expanded = request.Expanded.Select(ToDomain).ToList();
    IReadOnlyCollection<CodeBoxRef> collapsedRefs = request.Collapsed ?? Array.Empty<CodeBoxRef>();
    List<CodeBoxKey> collapsed = collapsedRefs.Select(ToDomain).ToList();

    return new CodeMapQuery(
      scope,
      expanded,
      request.ShowsPlatformLibraries,
      grouping,
      request.ShowsExternalPackages,
      request.ShowsOtherBuildUnits,
      collapsed);
  }

  /// <summary>
  /// A code level, as a DTO.
  /// </summary>
  public static CodeMapDto ToDto(CodeMap map)
  {
    List<CodeBoxDto> boxes = map.Boxes.Select(ToDto).ToList();
    List<CodeLineDto> lines = map.Lines.Select(ToDto).ToList();
    List<CodeCrumbDto> path = map.Path.Select(ToDto).ToList();
    return new CodeMapDto(boxes, lines, path);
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

  private static CodeBoxDto ToDto(CodeMapBox box)
  {
    List<CodeBoxDto> children = box.Children.Select(ToDto).ToList();
    bool isMarkedNew = box.Status?.IsMarkedNew == true;
    BaseTypesDto? baseTypes = ToDto(box.BaseTypes);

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
      PlanStatus: PlanMapper.ToDto(box.PlanStatus),
      HasFlow: box.HasFlow);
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
      return new CodeLineDto(from, to, null, line.Count, mismatch, ArrowHeadStyle.Open, breakdown, line.IsRollUp, link, line.IsMissingReference, linkPoints, status);
    }

    IntegrationPattern pattern = IntegrationCatalog.BuiltIn.Pattern(line.PatternId);
    return new CodeLineDto(from, to, pattern.Name, line.Count, mismatch, pattern.ArrowHead, breakdown, line.IsRollUp, link, line.IsMissingReference, linkPoints, status);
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

    if (item.Level?.ComponentId is ItemId componentId)
    {
      return Planning.PlanItemRef.ForBuildUnit(componentId, item.ItemId!);
    }

    return Planning.PlanItemRef.ForComponent(item.ItemId!);
  }
}
