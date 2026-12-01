using System.Text.Json;
using VizArchitect.App.Cli.Running;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Output;

/// <summary>
/// Turns what Core.Api gives back into the app's output records: plain strings, numbers and lists,
/// so the printed shape is the app's own and changes only on purpose. Scopes, boxes and link ends
/// are written with <see cref="ScopeText"/>, the way commands take them.
/// </summary>
public static class OutputMapper
{
  /// <summary>
  /// The open system's details.
  /// </summary>
  public static SystemOutput SystemOf(IOpenSystem openSystem)
  {
    SystemDto system = openSystem.Current;
    string codeGrouping = NameOf(system.CodeGrouping);
    return new SystemOutput(
      system.Id.Value,
      system.Name,
      system.Description,
      codeGrouping,
      system.LastRefreshedAt,
      openSystem.CodeLocation);
  }

  /// <summary>
  /// A component.
  /// </summary>
  public static ComponentOutput ComponentOf(ComponentDto component)
  {
    return new ComponentOutput(component.Id.Value, component.Name, component.Description);
  }

  /// <summary>
  /// A build unit, with when its code was last read and why it couldn't be.
  /// </summary>
  public static BuildUnitOutput BuildUnitOf(BuildUnitDto buildUnit)
  {
    return new BuildUnitOutput(
      buildUnit.ComponentId.Value,
      buildUnit.Id.Value,
      buildUnit.Name,
      buildUnit.Description,
      buildUnit.CodePath?.Value,
      buildUnit.LanguageAdapterId?.Value,
      buildUnit.LastGeneratedAt,
      buildUnit.CodeProblem);
  }

  /// <summary>
  /// An external system.
  /// </summary>
  public static ExternalSystemOutput ExternalSystemOf(ExternalSystemDto externalSystem)
  {
    return new ExternalSystemOutput(externalSystem.Id.Value, externalSystem.Name, externalSystem.Description);
  }

  /// <summary>
  /// A saved link.
  /// </summary>
  public static LinkOutput LinkOf(IntegrationDto integration)
  {
    IntegrationRef link = integration.Link;
    string source = ScopeText.Format(link.Source);
    string target = ScopeText.Format(link.Target);
    return new LinkOutput(
      source,
      link.SourcePointId.Value,
      target,
      link.TargetPointId.Value,
      integration.PatternName,
      link.PatternId.Value,
      integration.IsFromCode);
  }

  /// <summary>
  /// Whether one item can be a link's target, and through which pairs.
  /// </summary>
  /// <param name="item">The item, written as <c>link add</c> takes it.</param>
  /// <param name="target">Core's verdict for it.</param>
  public static LinkTargetOutput LinkTargetOf(string item, LinkTargetDto target)
  {
    List<LinkPairOutput> pairs = new List<LinkPairOutput>();
    if (target.Pair is LinkPairDto pair)
    {
      pairs.Add(new LinkPairOutput(pair.TargetPointId.Value, pair.PatternId.Value));
    }

    return new LinkTargetOutput(item, pairs, target.RefusedReason);
  }

  /// <summary>
  /// One map level.
  /// </summary>
  public static CodeMapOutput CodeMapOf(CodeScopeRef scope, CodeMapDto map)
  {
    string scopeText = ScopeText.Format(scope);
    List<CrumbOutput> path = map.Path.Select(CrumbOf).ToList();
    List<BoxOutput> boxes = map.Boxes.Select(BoxOf).ToList();
    List<LineOutput> lines = map.Lines.Select(LineOf).ToList();
    return new CodeMapOutput(scopeText, path, boxes, lines);
  }

  /// <summary>
  /// One item <c>find</c> found.
  /// </summary>
  public static FoundItemOutput FoundItemOf(FoundItemDto item)
  {
    string place = NameOf(item.Place);
    string? level = null;
    if (item.Level is CodeScopeRef levelScope)
    {
      level = ScopeText.Format(levelScope);
    }

    return new FoundItemOutput(item.Name, item.KindLabel, item.Context, place, level);
  }

  /// <summary>
  /// One integration pattern.
  /// </summary>
  public static PatternOutput PatternOf(IntegrationPatternDto pattern)
  {
    return new PatternOutput(pattern.Id.Value, pattern.Name);
  }

  /// <summary>
  /// The source points on one kind of item.
  /// </summary>
  public static PointsOutput PointsOf(ItemKind kind, IReadOnlyList<SourcePointDto> sourcePoints)
  {
    string itemKind = NameOf(kind);
    List<PointOutput> points = sourcePoints
      .Select(point => new PointOutput(point.Id.Value, point.Name))
      .ToList();

    return new PointsOutput(itemKind, points);
  }

  /// <summary>
  /// Both code locations, which one is picked, and the one in use.
  /// </summary>
  public static CodeLocationOutput CodeLocationOf(IOpenSystem openSystem)
  {
    CodeLocationsDto codeLocations = openSystem.CodeLocations;
    string? picked = null;
    if (codeLocations.PickedSource is CodeLocationSource pickedSource)
    {
      picked = NameOf(pickedSource);
    }

    return new CodeLocationOutput(openSystem.CodeLocation, codeLocations.MachinePath, codeLocations.SharedPath, picked);
  }

  /// <summary>
  /// An enum value as it's printed: its name in camelCase, such as <c>namespace</c>.
  /// </summary>
  public static string NameOf<TEnum>(TEnum value)
    where TEnum : struct, Enum
  {
    string name = value.ToString();
    return JsonNamingPolicy.CamelCase.ConvertName(name);
  }

  private static CrumbOutput CrumbOf(CodeCrumbDto crumb)
  {
    string scope = ScopeText.Format(crumb.Scope);
    return new CrumbOutput(crumb.Name, scope);
  }

  private static BoxOutput BoxOf(CodeBoxDto box)
  {
    string key = ScopeText.Format(box.Ref);
    string ownership = NameOf(box.Ownership);
    List<BoxOutput> children = box.Children.Select(BoxOf).ToList();
    CodeOutput? code = CodeOf(box.Spot);
    return new BoxOutput(key, box.KindLabel, box.Name, ownership, box.CanExpand, box.IsExpanded, children, code);
  }

  private static CodeOutput? CodeOf(CodeSpotDto? spot)
  {
    if (spot is null)
    {
      return null;
    }

    return new CodeOutput(spot.FilePath, spot.Path?.Value, spot.Line, spot.Problem);
  }

  private static LineOutput LineOf(CodeLineDto line)
  {
    string from = ScopeText.Format(line.From);
    string to = ScopeText.Format(line.To);
    IReadOnlyList<PatternCountDto> breakdownParts = line.Breakdown ?? Array.Empty<PatternCountDto>();
    List<BreakdownOutput> breakdown = breakdownParts.Select(BreakdownOf).ToList();

    MismatchOutput? mismatch = null;
    if (line.Mismatch is MismatchDto lineMismatch)
    {
      mismatch = MismatchOf(lineMismatch);
    }

    return new LineOutput(from, to, line.PatternName, line.Count, line.IsRollUp, breakdown, mismatch, line.IsMissingReference);
  }

  private static BreakdownOutput BreakdownOf(PatternCountDto count)
  {
    List<BreakdownOutput> below = count.Parts.Select(BreakdownOf).ToList();
    return new BreakdownOutput(count.PatternName, count.Count, below);
  }

  private static MismatchOutput MismatchOf(MismatchDto mismatch)
  {
    string buildUnit = ScopeText.Format(mismatch.BuildUnit);
    return new MismatchOutput(buildUnit, mismatch.BuildUnitName, mismatch.LastGeneratedAt);
  }
}
