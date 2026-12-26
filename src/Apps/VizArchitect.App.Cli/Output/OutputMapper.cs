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
  /// The open system's details, with the open plan's, if a plan is open.
  /// </summary>
  public static SystemOutput SystemOf(IOpenSystem openSystem)
  {
    SystemDto system = openSystem.Current;
    return new SystemOutput(
      system.Id.Value,
      system.Name,
      system.Description,
      system.LastRefreshedAt,
      openSystem.CodeLocation,
      NameOf(system.CodeArtifacts),
      system.CodeArtifactsFolder,
      PlanStatusText.Of(system.PlanStatus),
      PlanProblem: PlanStatusText.ProblemOf(system.PlanStatus));
  }

  /// <summary>
  /// The system's plans for <c>plan list</c>: those in the plans folder, then this machine's recent
  /// plan files, as Core lists them.
  /// </summary>
  public static List<PlanListOutput> PlanListOf(IOpenSystem openSystem)
  {
    return openSystem.Plans
      .Select(plan => new PlanListOutput(plan.Id.Value, plan.Title, plan.FilePath, plan.IsRecent))
      .ToList();
  }

  /// <summary>
  /// The open plan's details and change tree, for <c>plan show</c> and the <c>plan</c> commands
  /// that change it.
  /// </summary>
  public static PlanShowOutput PlanShowOf(IOpenSystem openSystem)
  {
    PlanDto plan = openSystem.Plans.First(candidate => candidate.Ref == openSystem.OpenPlanRef);
    List<PlanChangeOutput> changes = openSystem.PlanChanges.Select(PlanChangeOf).ToList();
    return new PlanShowOutput(
      plan.Id.Value,
      plan.Title,
      plan.Description,
      plan.Links,
      plan.CreatedAt,
      plan.UpdatedAt,
      plan.FilePath,
      plan.IsRecent,
      changes);
  }

  /// <summary>
  /// An entry in a plan's change tree, with the entries inside it.
  /// </summary>
  public static PlanChangeOutput PlanChangeOf(PlanChangeDto change)
  {
    string? level = change.Level is CodeScopeRef scope ? ScopeText.Format(scope) : null;
    List<PlanChangeOutput> children = change.Children.Select(PlanChangeOf).ToList();
    return new PlanChangeOutput(
      ScopeText.Format(change.Item),
      change.KindLabel,
      change.Name,
      PlanStatusText.Of(change.Status)!,
      change.What,
      change.Status.Problem,
      level,
      children);
  }

  /// <summary>
  /// The plan <c>plan remove</c> deletes, read before it's gone.
  /// </summary>
  public static RemovedPlanOutput RemovedPlanOf(PlanDto plan)
  {
    return new RemovedPlanOutput(plan.Id.Value, plan.FilePath);
  }

  /// <summary>
  /// The copy <c>plan copy</c> made of a plan file, at <paramref name="copyFilePath"/>.
  /// </summary>
  public static CopiedPlanOutput CopiedPlanOf(PlanFileDto planFile, string copyFilePath)
  {
    return new CopiedPlanOutput(planFile.PlanId.Value, planFile.Title, copyFilePath, planFile.SystemFilePath);
  }

  /// <summary>
  /// A component.
  /// </summary>
  public static ComponentOutput ComponentOf(ComponentDto component)
  {
    return new ComponentOutput(component.Id.Value, component.Name, component.Description, PlanStatusText.Of(component.PlanStatus), PlanStatusText.ProblemOf(component.PlanStatus));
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
      buildUnit.CodeProblem,
      PlanStatusText.Of(buildUnit.PlanStatus),
      PlanStatusText.ProblemOf(buildUnit.PlanStatus));
  }

  /// <summary>
  /// An external system.
  /// </summary>
  public static ExternalSystemOutput ExternalSystemOf(ExternalSystemDto externalSystem)
  {
    return new ExternalSystemOutput(externalSystem.Id.Value, externalSystem.Name, externalSystem.Description, PlanStatusText.Of(externalSystem.PlanStatus), PlanStatusText.ProblemOf(externalSystem.PlanStatus));
  }

  /// <summary>
  /// What <c>code move</c> answers: the item's box in its new place, the links the move added and
  /// left unused, and whether those were removed.
  /// </summary>
  /// <param name="box">The moved item's box; null if no level shows it.</param>
  /// <param name="check">What Core said the move does to the links, asked before the move.</param>
  /// <param name="removesUnusedLinks">Whether the move was asked to remove the links it leaves unused.</param>
  /// <param name="dropped">The nodes the move took out of their regions.</param>
  public static MovedOutput Moved(CodeBoxDto? box, CodeMoveCheckDto check, bool removesUnusedLinks, IReadOnlyList<DroppedPlacementOutput> dropped)
  {
    BoxOutput? boxOutput = box is null ? null : BoxOf(box);
    List<LinkOutput> added = check.LinksAdded.Select(link => LinkOf(link.Link)).ToList();
    List<LinkOutput> unused = check.LinksLeftUnused.Select(link => LinkOf(link.Link)).ToList();
    return new MovedOutput(boxOutput, added, unused, removesUnusedLinks && unused.Count > 0, dropped);
  }

  /// <summary>
  /// What a move into or out of a region drops. Whether any left a middle is only known afterwards.
  /// </summary>
  public static DroppedOutput DroppedOf(MoveToRegionCheckDto check)
  {
    List<DroppedPlacementOutput> placements = check.PlacementsDropped.Select(DroppedPlacementOf).ToList();
    List<LinkOutput> links = check.ConnectionsDropped.Select(LinkOf).ToList();
    return new DroppedOutput(placements, links, Array.Empty<DroppedSurroundingOutput>());
  }

  /// <summary>
  /// A node a move takes out of its region.
  /// </summary>
  public static DroppedPlacementOutput DroppedPlacementOf(PlacementDto placement)
  {
    return new DroppedPlacementOutput(ScopeText.Format(placement.Node), placement.Name, placement.RegionId.Value);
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
      integration.IsFromCode,
      PlanStatusText.Of(integration.PlanStatus),
      PlanStatusText.ProblemOf(integration.PlanStatus));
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
  /// <param name="scope">The level read.</param>
  /// <param name="map">The level as Core gave it.</param>
  /// <param name="isDiffsOnly">Whether it was read with <c>--diffs-only</c>, so each box says whether it has neighbors left out.</param>
  public static CodeMapOutput CodeMapOf(CodeScopeRef scope, CodeMapDto map, bool isDiffsOnly = false)
  {
    string scopeText = ScopeText.Format(scope);
    List<CrumbOutput> path = map.Path.Select(CrumbOf).ToList();
    List<BoxOutput> boxes = map.Boxes.Select(box => BoxOf(box, isDiffsOnly)).ToList();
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

    return new FoundItemOutput(item.Name, item.KindLabel, item.Context, place, level, PlanStatusText.Of(item.PlanStatus), PlanStatusText.ProblemOf(item.PlanStatus));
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

  /// <summary>
  /// Maps one package group.
  /// </summary>
  public static PackageGroupOutput PackageGroupOf(PackageGroupDto group)
  {
    return new PackageGroupOutput(
      group.Id.Value,
      group.Name,
      group.Description,
      group.PackageNames,
      PlanStatusText.Of(group.PlanStatus),
      PlanStatusText.ProblemOf(group.PlanStatus));
  }

  /// <summary>
  /// Maps one region.
  /// </summary>
  /// <param name="region">The region.</param>
  /// <param name="system">The system it's in, for the regions right inside it and its links.</param>
  public static RegionOutput RegionOf(RegionDto region, SystemDto system)
  {
    string? shape = region.Shape is RegionShape regionShape ? NameOf(regionShape) : null;

    List<string> regionIds = system.Regions
      .Where(candidate => candidate.ParentId == region.Id)
      .Select(candidate => candidate.Id.Value)
      .ToList();

    List<RegionNodeOutput> nodes = region.Placements
      .Select(placement => new RegionNodeOutput(ScopeText.Format(placement.Node), placement.Name, placement.IsOnThisMachine))
      .ToList();

    List<RegionLevelOutput> levels = region.Levels.Select(RegionLevelOf).ToList();

    LinkEndRef end = LinkEndRef.ForRegion(region.Id);
    List<LinkOutput> links = system.Integrations
      .Where(integration => integration.Link.Source == end || integration.Link.Target == end)
      .Select(LinkOf)
      .ToList();

    return new RegionOutput(
      region.Id.Value,
      region.Name,
      region.Description,
      shape,
      region.IsHollow,
      region.Color.Value,
      region.ParentId?.Value,
      region.IsSubRegion,
      region.SurroundedById?.Value,
      region.MiddleRegionId?.Value,
      regionIds,
      nodes,
      levels,
      links,
      PlanStatusText.Of(region.PlanStatus),
      PlanStatusText.ProblemOf(region.PlanStatus));
  }

  private static RegionLevelOutput RegionLevelOf(RegionPlacementOnLevelDto placement)
  {
    RegionArrangementDto arrangement = placement.Arrangement;
    return new RegionLevelOutput(
      ScopeText.Format(placement.Level),
      arrangement.X,
      arrangement.Y,
      arrangement.Rotation,
      arrangement.Width,
      arrangement.Height,
      arrangement.MiddleWidth,
      arrangement.MiddleHeight,
      placement.Order,
      arrangement.Share);
  }

  /// <summary>
  /// Maps one external package.
  /// </summary>
  public static PackageOutput PackageOf(ExternalPackageDto package)
  {
    return new PackageOutput(
      package.Key,
      package.Name,
      package.Version,
      PlanStatusText.Of(package.PlanStatus),
      PlanStatusText.ProblemOf(package.PlanStatus),
      package.GroupId?.Value);
  }

  /// <summary>
  /// Maps one kind of code item a plan can add.
  /// </summary>
  public static PlanningKindOutput PlanningKindOf(PlanningKindDto kind)
  {
    List<PlanningDetailOutput> details = kind.Details
      .Select(detail => new PlanningDetailOutput(detail.Name, detail.Label, detail.IsList))
      .ToList();

    return new PlanningKindOutput(NameOf(kind.Kind), kind.Labels, details);
  }

  /// <summary>
  /// A member's method flow, as <c>flow show</c> prints it.
  /// </summary>
  /// <param name="member">The member whose flow it is.</param>
  /// <param name="flow">The flow as Core gave it.</param>
  /// <param name="isDiffsOnly">Whether it was read with <c>--diffs-only</c>, so each node says whether it has neighbors left out.</param>
  public static FlowOutput FlowOf(CodeBoxRef member, MethodFlowDto flow, bool isDiffsOnly = false)
  {
    List<CrumbOutput> path = flow.Path.Select(CrumbOf).ToList();
    List<FlowClassBoxOutput> classBoxes = flow.ClassBoxes
      .Select(box => new FlowClassBoxOutput(box.Id, box.Label, ScopeText.Format(box.Type), PlanStatusText.Of(box.PlanStatus)))
      .ToList();
    return new FlowOutput(ScopeText.Format(member), path, FlowNodeOf(flow.Root, isDiffsOnly), classBoxes);
  }

  private static FlowNodeOutput FlowNodeOf(FlowNodeDto node, bool isDiffsOnly)
  {
    List<FlowBranchOutput> branches = node.Branches
      .Select(branch => new FlowBranchOutput(branch.Label, branch.Nodes.Select(child => FlowNodeOf(child, isDiffsOnly)).ToList()))
      .ToList();
    string? uses = node.Kind == FlowNodeKind.Method || node.Box is not CodeBoxRef box ? null : ScopeText.Format(box);
    return new FlowNodeOutput(
      node.Path,
      node.CopyKey,
      FlowKindText.Of(node.Kind),
      node.Name,
      node.Text,
      uses,
      node.ClassBoxId,
      branches,
      node.LoopsBackTo,
      node.IsCollapsed,
      CodeOf(node.Spot),
      node.Step?.Key,
      PlanStatusText.Of(node.PlanStatus),
      PlanStatusText.ProblemOf(node.PlanStatus),
      LeftOutNeighborsOf(node.HasLeftOutNeighbors, isDiffsOnly));
  }

  private static CrumbOutput CrumbOf(CodeCrumbDto crumb)
  {
    string scope = ScopeText.Format(crumb.Scope);
    return new CrumbOutput(crumb.Name, scope);
  }

  /// <summary>
  /// Maps one box on a code level.
  /// </summary>
  /// <param name="box">The box as Core gave it.</param>
  /// <param name="isDiffsOnly">Whether it was read with <c>--diffs-only</c>, so it says whether it has neighbors left out.</param>
  public static BoxOutput BoxOf(CodeBoxDto box, bool isDiffsOnly = false)
  {
    string key = ScopeText.Format(box.Ref);
    string ownership = NameOf(box.Ownership);
    List<BoxOutput> children = box.Children.Select(child => BoxOf(child, isDiffsOnly)).ToList();
    CodeOutput? code = CodeOf(box.Spot);
    bool? hasLeftOutNeighbors = LeftOutNeighborsOf(box.HasLeftOutNeighbors, isDiffsOnly);

    return new BoxOutput(
      key,
      box.KindLabel,
      box.Name,
      ownership,
      box.CanExpand,
      box.IsExpanded,
      children,
      code,
      PlanStatusText.Of(box.PlanStatus),
      PlanStatusText.ProblemOf(box.PlanStatus),
      hasLeftOutNeighbors,
      RegionLookOf(box.Region));
  }

  private static RegionLookOutput? RegionLookOf(RegionLookDto? look)
  {
    if (look is null)
    {
      return null;
    }

    string? shape = look.Shape is RegionShape known ? NameOf(known) : null;
    RegionArrangementDto arrangement = look.Arrangement;
    return new RegionLookOutput(
      shape,
      look.IsHollow,
      look.Color.Value,
      look.MiddleRegionId?.Value,
      look.SubRegionOrder,
      arrangement.Share,
      arrangement.X,
      arrangement.Y,
      arrangement.Rotation,
      arrangement.Width,
      arrangement.Height,
      arrangement.MiddleWidth,
      arrangement.MiddleHeight);
  }

  // Whether an item has neighbors left out, printed only for a diffs-only read.
  private static bool? LeftOutNeighborsOf(bool hasLeftOutNeighbors, bool isDiffsOnly)
  {
    if (!isDiffsOnly)
    {
      return null;
    }

    return hasLeftOutNeighbors;
  }

  private static CodeOutput? CodeOf(CodeSpotDto? spot)
  {
    if (spot is null)
    {
      return null;
    }

    return new CodeOutput(spot.FilePath, spot.Path?.Value, spot.Line, spot.Problem);
  }

  /// <summary>
  /// One thread for <c>comment show</c>: every note, comment first.
  /// </summary>
  public static SingleThreadOutput ThreadOf(ThreadDto thread)
  {
    List<NoteOutput> notes = new[] { thread.Comment }.Concat(thread.Replies).Select(NoteOf).ToList();
    List<string> on = OnOf(thread.Place);
    string? inside = InsideOf(thread.Place);
    bool? insideWorld = InsideWorldOf(thread.Place);
    ThreadOutput output = new ThreadOutput(thread.Id, on, inside, insideWorld, notes);
    return new SingleThreadOutput(output);
  }

  /// <summary>
  /// The threads for <c>comment list</c>: where each is and who's talking, without their text.
  /// </summary>
  public static ThreadListOutput ThreadListOf(IReadOnlyList<ThreadDto> threads)
  {
    List<ThreadSummaryOutput> summaries = threads.Select(ThreadSummaryOf).ToList();
    return new ThreadListOutput(summaries);
  }

  /// <summary>
  /// Who wrote a note.
  /// </summary>
  public static AuthorOutput AuthorOf(NoteAuthorDto author) => new AuthorOutput(author.Name, author.IsAgent);

  private static ThreadSummaryOutput ThreadSummaryOf(ThreadDto thread)
  {
    List<string> on = OnOf(thread.Place);
    string? inside = InsideOf(thread.Place);
    bool? insideWorld = InsideWorldOf(thread.Place);
    AuthorOutput author = AuthorOf(thread.Comment.Author);
    AuthorOutput? lastReplyBy = thread.Replies.Count == 0 ? null : AuthorOf(thread.Replies[^1].Author);
    return new ThreadSummaryOutput(thread.Id, on, inside, insideWorld, author, thread.Replies.Count, lastReplyBy);
  }

  // Each box and line a thread is on, as comment add takes them.
  private static List<string> OnOf(ThreadPlaceDto place) => place.Targets.Select(ScopeText.Format).ToList();

  private static string? InsideOf(ThreadPlaceDto place) => place.Inside is PlanItemRef scope ? ScopeText.Format(scope) : null;

  // Left out unless true, as the answer shows it.
  private static bool? InsideWorldOf(ThreadPlaceDto place) => place.IsInsideWorld ? true : null;

  private static NoteOutput NoteOf(NoteDto note)
  {
    AuthorOutput author = AuthorOf(note.Author);
    return new NoteOutput(note.Id, author, note.WrittenAt, note.EditedAt, note.Text);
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

    return new LineOutput(from, to, line.PatternName, line.Count, line.IsRollUp, breakdown, mismatch, line.IsMissingReference, PlanStatusText.Of(line.PlanStatus), PlanStatusText.ProblemOf(line.PlanStatus));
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
