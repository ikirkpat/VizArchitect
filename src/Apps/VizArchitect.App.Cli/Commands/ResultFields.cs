using VizArchitect.App.Cli.Text;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The fields of each result shape and what they mean, for <c>describe</c> to list. A field
/// inside a list or object is named by its path, such as <c>components.id</c>.
/// </summary>
public static class ResultFields
{
  private const string PathSeparator = ".";

  private static readonly IReadOnlyList<ResultField> ComponentItem = new[]
  {
    new ResultField("id", CliText.IdField),
    new ResultField("name", CliText.NameField),
    new ResultField("description", CliText.DescriptionField),
  };

  private static readonly IReadOnlyList<ResultField> ExternalSystemItem = ComponentItem;

  private static readonly IReadOnlyList<ResultField> BuildUnitItem = new[]
  {
    new ResultField("componentId", CliText.ComponentIdField),
    new ResultField("id", CliText.BuildUnitIdField),
    new ResultField("name", CliText.NameField),
    new ResultField("description", CliText.DescriptionField),
    new ResultField("codePath", CliText.CodePathField),
    new ResultField("languageAdapter", CliText.LanguageAdapterField),
    new ResultField("lastGeneratedAt", CliText.LastGeneratedAtField),
    new ResultField("codeProblem", CliText.CodeProblemField),
  };

  private static readonly IReadOnlyList<ResultField> LinkItem = new[]
  {
    new ResultField("source", CliText.LinkSourceField),
    new ResultField("sourcePoint", CliText.LinkSourcePointField),
    new ResultField("target", CliText.LinkTargetField),
    new ResultField("targetPoint", CliText.LinkTargetPointField),
    new ResultField("pattern", CliText.LinkPatternField),
    new ResultField("patternId", CliText.LinkPatternIdField),
    new ResultField("isFromCode", CliText.LinkIsFromCodeField),
  };

  private static readonly IReadOnlyList<ResultField> DroppedPlacementItem = new[]
  {
    new ResultField("box", CliText.RegionNodeBoxField),
    new ResultField("name", CliText.NameField),
    new ResultField("region", CliText.DroppedPlacementRegionField),
  };

  private static readonly IReadOnlyList<ResultField> RegionItem = new[]
  {
    new ResultField("id", CliText.IdField),
    new ResultField("name", CliText.NameField),
    new ResultField("description", CliText.DescriptionField),
    new ResultField("shape", CliText.RegionShapeField),
    new ResultField("hollow", CliText.RegionHollowField),
    new ResultField("color", CliText.RegionColorField),
    new ResultField("parent", CliText.RegionParentField),
    new ResultField("isSubRegion", CliText.RegionIsSubRegionField),
    new ResultField("surroundedBy", CliText.RegionSurroundedByField),
    new ResultField("middle", CliText.RegionMiddleField),
    new ResultField("regions", CliText.RegionRegionsField),
    new ResultField("nodes", CliText.RegionNodesField),
    new ResultField("nodes.box", CliText.RegionNodeBoxField),
    new ResultField("nodes.name", CliText.NameField),
    new ResultField("nodes.isOnThisMachine", CliText.RegionNodeIsOnThisMachineField),
    new ResultField("levels", CliText.RegionLevelsField),
    new ResultField("levels.level", CliText.RegionLevelField),
    new ResultField("levels.x", CliText.RegionXField),
    new ResultField("levels.y", CliText.RegionYField),
    new ResultField("levels.rotation", CliText.RegionRotationField),
    new ResultField("levels.width", CliText.RegionWidthField),
    new ResultField("levels.height", CliText.RegionHeightField),
    new ResultField("levels.middleWidth", CliText.RegionMiddleWidthField),
    new ResultField("levels.middleHeight", CliText.RegionMiddleHeightField),
    new ResultField("levels.order", CliText.RegionOrderField),
    new ResultField("levels.share", CliText.RegionShareField),
    new ResultField("links", CliText.RegionLinksField),
  };

  /// <summary>A command with nothing to report: <c>{}</c>.</summary>
  public static readonly IReadOnlyList<ResultField> Empty = Array.Empty<ResultField>();

  /// <summary><c>describe</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> Describe = new[]
  {
    new ResultField("commands", CliText.CommandsField),
    new ResultField("commands.path", CliText.CommandPathField),
    new ResultField("commands.description", CliText.CommandDescriptionField),
    new ResultField("commands.arguments", CliText.CommandArgumentsField),
    new ResultField("commands.options", CliText.CommandOptionsField),
    new ResultField("commands.result", CliText.CommandResultField),
    new ResultField("commands.resultFields", CliText.CommandResultFieldsField),
    new ResultField("commands.failures", CliText.CommandFailuresField),
    new ResultField("docs", CliText.DocsField),
    new ResultField("docs.manPage", CliText.DocsManPageField),
    new ResultField("docs.folder", CliText.DocsFolderField),
    new ResultField("planFields", CliText.PlanFieldsField),
  };

  /// <summary>The fields any answer can carry when a command runs under a plan.</summary>
  public static readonly IReadOnlyList<ResultField> PlanFields = new[]
  {
    new ResultField("planId", CliText.PlanIdAnswerField),
    new ResultField("planFile", CliText.PlanFileAnswerField),
    new ResultField("planStatus", CliText.PlanStatusAnswerField),
    new ResultField("planProblem", CliText.PlanProblemAnswerField),
  };

  /// <summary>The system's plans, as <c>plan list</c> gives them.</summary>
  public static readonly IReadOnlyList<ResultField> PlanList = new[]
  {
    new ResultField("id", CliText.IdField),
    new ResultField("title", CliText.PlanTitleField),
    new ResultField("file", CliText.PlanFileField),
    new ResultField("recent", CliText.PlanRecentField),
  };

  /// <summary>The plan <c>plan remove</c> deleted.</summary>
  public static readonly IReadOnlyList<ResultField> RemovedPlan = new[]
  {
    new ResultField("id", CliText.IdField),
    new ResultField("file", CliText.PlanFileField),
  };

  /// <summary>The copy <c>plan copy</c> made.</summary>
  public static readonly IReadOnlyList<ResultField> CopiedPlan = new[]
  {
    new ResultField("id", CliText.IdField),
    new ResultField("title", CliText.PlanTitleField),
    new ResultField("file", CliText.PlanFileField),
    new ResultField("systemFile", CliText.PlanSystemFileField),
  };

  /// <summary>A plan's details and change tree, as <c>plan show</c> gives them.</summary>
  public static readonly IReadOnlyList<ResultField> PlanShow = new[]
  {
    new ResultField("id", CliText.IdField),
    new ResultField("title", CliText.PlanTitleField),
    new ResultField("description", CliText.DescriptionField),
    new ResultField("links", CliText.PlanLinksField),
    new ResultField("createdAt", CliText.PlanCreatedAtField),
    new ResultField("updatedAt", CliText.PlanUpdatedAtField),
    new ResultField("file", CliText.PlanFileField),
    new ResultField("recent", CliText.PlanRecentField),
    new ResultField("changes", CliText.PlanChangesField),
  };

  /// <summary>A system's details.</summary>
  public static readonly IReadOnlyList<ResultField> System = new[]
  {
    new ResultField("id", CliText.IdField),
    new ResultField("name", CliText.NameField),
    new ResultField("description", CliText.DescriptionField),
    new ResultField("lastRefreshedAt", CliText.LastRefreshedAtField),
    new ResultField("codeLocation", CliText.SystemCodeLocationField),
    new ResultField("codeArtifacts", CliText.CodeArtifactsField),
    new ResultField("codeArtifactsFolder", CliText.CodeArtifactsFolderField),
  };

  /// <summary>A list of components.</summary>
  public static readonly IReadOnlyList<ResultField> Components =
    With(new ResultField("components", CliText.ComponentsField), Under("components", ComponentItem));

  /// <summary>One component.</summary>
  public static readonly IReadOnlyList<ResultField> Component =
    With(new ResultField("component", CliText.ComponentField), Under("component", ComponentItem));

  /// <summary>A list of external systems.</summary>
  public static readonly IReadOnlyList<ResultField> ExternalSystems =
    With(new ResultField("externalSystems", CliText.ExternalSystemsField), Under("externalSystems", ExternalSystemItem));

  /// <summary>One external system.</summary>
  public static readonly IReadOnlyList<ResultField> ExternalSystem =
    With(new ResultField("externalSystem", CliText.ExternalSystemField), Under("externalSystem", ExternalSystemItem));

  /// <summary>A list of build units.</summary>
  public static readonly IReadOnlyList<ResultField> BuildUnits =
    With(new ResultField("buildUnits", CliText.BuildUnitsField), Under("buildUnits", BuildUnitItem));

  /// <summary>One build unit.</summary>
  public static readonly IReadOnlyList<ResultField> BuildUnit =
    With(new ResultField("buildUnit", CliText.BuildUnitField), Under("buildUnit", BuildUnitItem));

  /// <summary>A list of links.</summary>
  public static readonly IReadOnlyList<ResultField> Links =
    With(new ResultField("links", CliText.LinksField), Under("links", LinkItem));

  /// <summary>One link.</summary>
  public static readonly IReadOnlyList<ResultField> Link =
    With(new ResultField("link", CliText.LinkField), Under("link", LinkItem));

  /// <summary><c>link targets</c>' result.</summary>
  public static readonly IReadOnlyList<ResultField> LinkTargets = new[]
  {
    new ResultField("targets", CliText.TargetsField),
    new ResultField("targets.item", CliText.TargetItemField),
    new ResultField("targets.pairs", CliText.TargetPairsField),
    new ResultField("targets.pairs.targetPoint", CliText.TargetPairPointField),
    new ResultField("targets.pairs.pattern", CliText.TargetPairPatternField),
    new ResultField("targets.refusedReason", CliText.TargetRefusedReasonField),
  };

  /// <summary><c>flow show</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> Flow = new[]
  {
    new ResultField("member", CliText.FlowMemberField),
    new ResultField("path", CliText.MapPathField),
    new ResultField("path.name", CliText.MapPathNameField),
    new ResultField("path.scope", CliText.MapPathScopeField),
    new ResultField("root", CliText.FlowRootField),
    new ResultField("root.path", CliText.FlowNodePathField),
    new ResultField("root.copyKey", CliText.FlowNodeCopyKeyField),
    new ResultField("root.kind", CliText.FlowNodeKindField),
    new ResultField("root.name", CliText.NameField),
    new ResultField("root.text", CliText.FlowNodeTextField),
    new ResultField("root.uses", CliText.FlowNodeUsesField),
    new ResultField("root.classBox", CliText.FlowNodeClassBoxField),
    new ResultField("root.branches", CliText.FlowNodeBranchesField),
    new ResultField("root.branches.label", CliText.FlowBranchLabelField),
    new ResultField("root.branches.nodes", CliText.FlowBranchNodesField),
    new ResultField("root.loopsBackTo", CliText.FlowNodeLoopsBackToField),
    new ResultField("root.isCollapsed", CliText.FlowNodeIsCollapsedField),
    new ResultField("root.code", CliText.BoxCodeField),
    new ResultField("root.step", CliText.FlowNodeStepField),
    new ResultField("root.hasLeftOutNeighbors", CliText.HasLeftOutNeighborsField),
    new ResultField("classBoxes", CliText.FlowClassBoxesField),
    new ResultField("classBoxes.id", CliText.FlowClassBoxIdField),
    new ResultField("classBoxes.label", CliText.FlowClassBoxLabelField),
    new ResultField("classBoxes.type", CliText.FlowClassBoxTypeField),
  };

  /// <summary><c>map show</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> Map = new[]
  {
    new ResultField("scope", CliText.MapScopeField),
    new ResultField("path", CliText.MapPathField),
    new ResultField("path.name", CliText.MapPathNameField),
    new ResultField("path.scope", CliText.MapPathScopeField),
    new ResultField("boxes", CliText.BoxesField),
    new ResultField("boxes.key", CliText.BoxKeyField),
    new ResultField("boxes.kind", CliText.BoxKindField),
    new ResultField("boxes.name", CliText.NameField),
    new ResultField("boxes.ownership", CliText.BoxOwnershipField),
    new ResultField("boxes.canOpen", CliText.BoxCanOpenField),
    new ResultField("boxes.isOpen", CliText.BoxIsOpenField),
    new ResultField("boxes.children", CliText.BoxChildrenField),
    new ResultField("boxes.code", CliText.BoxCodeField),
    new ResultField("boxes.code.file", CliText.BoxCodeFileField),
    new ResultField("boxes.code.path", CliText.BoxCodePathField),
    new ResultField("boxes.code.line", CliText.BoxCodeLineField),
    new ResultField("boxes.code.problem", CliText.BoxCodeProblemField),
    new ResultField("boxes.hasLeftOutNeighbors", CliText.HasLeftOutNeighborsField),
    new ResultField("boxes.region", CliText.BoxRegionField),
    new ResultField("boxes.region.shape", CliText.RegionShapeField),
    new ResultField("boxes.region.hollow", CliText.RegionHollowField),
    new ResultField("boxes.region.color", CliText.RegionColorField),
    new ResultField("boxes.region.middle", CliText.RegionMiddleField),
    new ResultField("boxes.region.order", CliText.RegionOrderField),
    new ResultField("boxes.region.share", CliText.RegionShareField),
    new ResultField("boxes.region.x", CliText.RegionXField),
    new ResultField("boxes.region.y", CliText.RegionYField),
    new ResultField("boxes.region.rotation", CliText.RegionRotationField),
    new ResultField("boxes.region.width", CliText.RegionWidthField),
    new ResultField("boxes.region.height", CliText.RegionHeightField),
    new ResultField("boxes.region.middleWidth", CliText.RegionMiddleWidthField),
    new ResultField("boxes.region.middleHeight", CliText.RegionMiddleHeightField),
    new ResultField("lines", CliText.LinesField),
    new ResultField("lines.from", CliText.LineFromField),
    new ResultField("lines.to", CliText.LineToField),
    new ResultField("lines.pattern", CliText.LinePatternField),
    new ResultField("lines.count", CliText.LineCountField),
    new ResultField("lines.isRollUp", CliText.LineIsRollUpField),
    new ResultField("lines.breakdown", CliText.LineBreakdownField),
    new ResultField("lines.breakdown.pattern", CliText.BreakdownPatternField),
    new ResultField("lines.breakdown.count", CliText.BreakdownCountField),
    new ResultField("lines.breakdown.below", CliText.BreakdownBelowField),
    new ResultField("lines.mismatch", CliText.LineMismatchField),
    new ResultField("lines.isMissingReference", CliText.LineIsMissingReferenceField),
  };

  /// <summary><c>find</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> Find = new[]
  {
    new ResultField("items", CliText.FoundItemsField),
    new ResultField("items.name", CliText.NameField),
    new ResultField("items.kind", CliText.FoundKindField),
    new ResultField("items.context", CliText.FoundContextField),
    new ResultField("items.place", CliText.FoundPlaceField),
    new ResultField("items.level", CliText.FoundLevelField),
  };

  /// <summary><c>patterns list</c>' result.</summary>
  public static readonly IReadOnlyList<ResultField> Patterns = new[]
  {
    new ResultField("patterns", CliText.PatternsField),
    new ResultField("patterns.id", CliText.PatternIdField),
    new ResultField("patterns.name", CliText.NameField),
    new ResultField("points", CliText.PointsField),
    new ResultField("points.itemKind", CliText.PointsItemKindField),
    new ResultField("points.sourcePoints", CliText.SourcePointsField),
    new ResultField("points.sourcePoints.id", CliText.SourcePointIdField),
    new ResultField("points.sourcePoints.name", CliText.NameField),
  };

  /// <summary>The code locations.</summary>
  public static readonly IReadOnlyList<ResultField> CodeLocation = new[]
  {
    new ResultField("inUse", CliText.CodeLocationInUseField),
    new ResultField("machine", CliText.CodeLocationMachineField),
    new ResultField("shared", CliText.CodeLocationSharedField),
    new ResultField("picked", CliText.CodeLocationPickedField),
  };

  /// <summary><c>package add</c> and <c>package edit</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> Package = new[]
  {
    new ResultField("package.key", CliText.PackageKeyField),
    new ResultField("package.name", CliText.NameField),
    new ResultField("package.version", CliText.PackageVersionField),
  };

  /// <summary><c>package-group list</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> PackageGroups = new[]
  {
    new ResultField("packageGroups", CliText.PackageGroupsListField),
    new ResultField("packageGroups.id", CliText.IdField),
    new ResultField("packageGroups.name", CliText.NameField),
    new ResultField("packageGroups.description", CliText.DescriptionField),
    new ResultField("packageGroups.packages", CliText.PackageGroupsPackagesField),
  };

  /// <summary>The result of the <c>package-group</c> commands that print one group.</summary>
  public static readonly IReadOnlyList<ResultField> PackageGroup = new[]
  {
    new ResultField("packageGroup", CliText.PackageGroupsField),
    new ResultField("packageGroup.id", CliText.IdField),
    new ResultField("packageGroup.name", CliText.NameField),
    new ResultField("packageGroup.description", CliText.DescriptionField),
    new ResultField("packageGroup.packages", CliText.PackageGroupsPackagesField),
  };

  /// <summary><c>region list</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> Regions =
    With(new ResultField("regions", CliText.RegionsListField), Under("regions", RegionItem));

  /// <summary>The result of the <c>region</c> commands that print one region.</summary>
  public static readonly IReadOnlyList<ResultField> Region =
    With(new ResultField("region", CliText.RegionsField), Under("region", RegionItem));

  /// <summary>The result of the <c>region</c> commands that may drop something.</summary>
  public static readonly IReadOnlyList<ResultField> ChangedRegion = Region
    .Append(new ResultField("dropped", CliText.DroppedField))
    .Concat(With(new ResultField("dropped.placements", CliText.DroppedPlacementsField), Under("dropped.placements", DroppedPlacementItem)))
    .Append(new ResultField("dropped.links", CliText.DroppedLinksField))
    .Append(new ResultField("dropped.surroundings", CliText.DroppedSurroundingsField))
    .Append(new ResultField("dropped.surroundings.outer", CliText.DroppedSurroundingOuterField))
    .Append(new ResultField("dropped.surroundings.inner", CliText.DroppedSurroundingInnerField))
    .ToList();

  /// <summary><c>region remove</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> RemovedRegions = new[]
  {
    new ResultField("removedRegions", CliText.RemovedRegionsField),
    new ResultField("removedLinks", CliText.RemovedLinksField),
  };

  /// <summary><c>build-unit move</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> MovedBuildUnit = WithDroppedPlacements(BuildUnit);

  /// <summary><c>package-group join</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> JoinedPackageGroup = WithDroppedPlacements(PackageGroup);

  /// <summary><c>code kinds</c>' result.</summary>
  public static readonly IReadOnlyList<ResultField> PlanningKinds = new[]
  {
    new ResultField("kinds", CliText.PlanningKindsField),
    new ResultField("kinds.kind", CliText.PlanningKindField),
    new ResultField("kinds.labels", CliText.PlanningLabelsField),
    new ResultField("kinds.details", CliText.PlanningDetailsField),
    new ResultField("kinds.details.name", CliText.PlanningDetailNameField),
    new ResultField("kinds.details.label", CliText.PlanningDetailLabelField),
    new ResultField("kinds.details.isList", CliText.PlanningDetailIsListField),
  };

  /// <summary>The result of a command that changes one code item.</summary>
  public static readonly IReadOnlyList<ResultField> Box = new[]
  {
    new ResultField("box", CliText.BoxField),
    new ResultField("box.key", CliText.BoxKeyField),
    new ResultField("box.kind", CliText.BoxKindField),
    new ResultField("box.name", CliText.NameField),
    new ResultField("box.ownership", CliText.BoxOwnershipField),
    new ResultField("box.canOpen", CliText.BoxCanOpenField),
    new ResultField("box.isOpen", CliText.BoxIsOpenField),
    new ResultField("box.children", CliText.BoxChildrenField),
  };

  /// <summary><c>code move</c>'s result: the moved item's box and the links the move changed.</summary>
  public static readonly IReadOnlyList<ResultField> Moved = WithDroppedPlacements(Box
    .Concat(With(new ResultField("addedLinks", CliText.MovedAddedLinksField), Under("addedLinks", LinkItem)))
    .Concat(With(new ResultField("unusedLinks", CliText.MovedUnusedLinksField), Under("unusedLinks", LinkItem)))
    .Append(new ResultField("removedUnusedLinks", CliText.MovedRemovedUnusedLinksField))
    .ToList());

  /// <summary><c>lock</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> Session = new[]
  {
    new ResultField("session", CliText.SessionField),
    new ResultField("since", CliText.SessionSinceField),
  };

  /// <summary><c>man</c>'s result, with <c>--json</c> or <c>--install</c>.</summary>
  public static readonly IReadOnlyList<ResultField> Man = new[]
  {
    new ResultField("page", CliText.ManPageField),
    new ResultField("installedTo", CliText.ManInstalledToField),
    new ResultField("manPath", CliText.ManPathField),
  };

  private static IReadOnlyList<ResultField> WithDroppedPlacements(IReadOnlyList<ResultField> fields)
  {
    ResultField dropped = new ResultField("droppedPlacements", CliText.DroppedPlacementsField);
    return fields.Concat(With(dropped, Under("droppedPlacements", DroppedPlacementItem))).ToList();
  }

  private static IReadOnlyList<ResultField> With(ResultField parent, IReadOnlyList<ResultField> children)
  {
    List<ResultField> fields = new List<ResultField> { parent };
    fields.AddRange(children);
    return fields;
  }

  private static IReadOnlyList<ResultField> Under(string parentName, IReadOnlyList<ResultField> fields)
  {
    return fields
      .Select(field => new ResultField(parentName + PathSeparator + field.Name, field.Meaning))
      .ToList();
  }

  /// <summary><c>comment show</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> Thread = new[]
  {
    new ResultField("thread.id", CliText.ThreadIdField),
    new ResultField("thread.on", CliText.ThreadOnField),
    new ResultField("thread.inside", CliText.ThreadInsideField),
    new ResultField("thread.insideWorld", CliText.ThreadInsideWorldField),
    new ResultField("thread.notes", CliText.ThreadNotesField),
  };

  /// <summary><c>comment list</c>'s result.</summary>
  public static readonly IReadOnlyList<ResultField> ThreadList = new[]
  {
    new ResultField("threads.id", CliText.ThreadIdField),
    new ResultField("threads.on", CliText.ThreadOnField),
    new ResultField("threads.inside", CliText.ThreadInsideField),
    new ResultField("threads.insideWorld", CliText.ThreadInsideWorldField),
    new ResultField("threads.author", CliText.ThreadAuthorField),
    new ResultField("threads.replyCount", CliText.ThreadReplyCountField),
    new ResultField("threads.lastReplyBy", CliText.ThreadLastReplyByField),
  };
}
