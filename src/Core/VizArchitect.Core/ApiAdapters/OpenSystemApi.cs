using System.Globalization;
using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Flows;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Finding;
using VizArchitect.Core.Generating;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// <see cref="IOpenSystem"/> over Core's <see cref="OpenSystem"/>: each edit becomes one of Core's
/// change classes passed to <see cref="OpenSystem.Apply"/>, reads come back as DTOs, and Core's
/// change event is raised again with only the ID change screens need.
/// </summary>
public sealed class OpenSystemApi : IOpenSystem
{
  // A step a plan adds gets a key no step read from code has.
  private const string PlannedStepKeyPrefix = "plan-";
  private const string PlannedStepKeyFormat = "N";
  private const int PlannedStepKeyLength = 8;

  /// <summary>Why a change only a plan can make is refused with no plan open.</summary>
  public const string OpenAPlanFirstReason = "Open a plan first: only a plan can add, change or move code items and packages, or move a build unit.";

  /// <summary>Why a revert with no plan open is refused.</summary>
  public const string OpenAPlanToRevertReason = "Open a plan first: only a plan has changes to revert.";

  /// <summary>Why a diffs-only read with no plan open is refused.</summary>
  public const string DiffsOnlyNeedsAPlanReason = "Diffs only needs an open plan.";

  /// <summary>Why a note read or write with no plan open is refused.</summary>
  public const string OpenAPlanForNotesReason = "Open a plan first: comments belong to a plan.";

  /// <summary>Why a comment on a node or line the plan doesn't have is refused; {0} names it.</summary>
  public const string NoSuchTargetReasonFormat = "There's nothing at {0} in the plan to comment on.";

  private static readonly IReadOnlyDictionary<string, string?> NoFields = new Dictionary<string, string?>();
  private static readonly IReadOnlyDictionary<string, string> NoDetails = new Dictionary<string, string>();

  private readonly OpenSystem openSystem;
  private readonly IReadOnlyList<ICodeAdapter> codeAdapters;
  private readonly IDiskProbe disk;
  private readonly CodeGeneration generation;
  private readonly Planning.PlanningHelpFinder planningHelp;
  private volatile ReadSnapshot snapshot;
  private volatile MovePreparation? lastMove;

  /// <summary>
  /// Wraps an open system.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="codeAdapters">Every language adapter build units can use.</param>
  /// <param name="disk">What's on this machine's disk, for where each code map box's code is.</param>
  /// <param name="planningHelp">Finds each build unit's language help for planning code; none by default.</param>
  public OpenSystemApi(OpenSystem openSystem, IReadOnlyList<ICodeAdapter> codeAdapters, IDiskProbe disk, Planning.PlanningHelpFinder? planningHelp = null)
  {
    this.openSystem = openSystem;
    this.planningHelp = planningHelp ?? new Planning.PlanningHelpFinder(Array.Empty<ICodePlanningHelp>());
    this.codeAdapters = codeAdapters;
    this.disk = disk;
    generation = new CodeGeneration(codeAdapters, () => DateTimeOffset.Now);
    snapshot = ReadSnapshot.Of(openSystem, disk);
    openSystem.Changed += OnOpenSystemChanged;
    openSystem.FolderChanged += OnFolderChanged;
    openSystem.Notes.NotesChanged += OnNotesChanged;
  }

  /// <inheritdoc />
  public event EventHandler<OpenSystemChangedEventArgs>? Changed;

  /// <inheritdoc />
  public event EventHandler? FolderChanged;

  /// <inheritdoc />
  public event EventHandler? NotesChanged;

  /// <inheritdoc />
  public SystemDto Current => SystemMapper.ToDto(ShownSystem, openSystem.MarkedNew, openSystem.PlannedView);

  /// <inheritdoc />
  public bool IsGenerating => openSystem.IsGenerating;

  /// <inheritdoc />
  public IReadOnlyList<IntegrationPatternDto> IntegrationPatterns
  {
    get
    {
      return IntegrationCatalog.BuiltIn.Patterns
        .Select(pattern => new IntegrationPatternDto(pattern.Id, pattern.Name))
        .ToList();
    }
  }

  /// <inheritdoc />
  public CodeMapDto CodeMapFor(CodeMapRequest request)
  {
    ReadSnapshot read = snapshot;
    RequirePlanForDiffsOnly(read, request.DiffsOnly);
    CodeMapQuery query = CodeMapMapper.ToQuery(request, read.Shown.CodeGrouping);
    CodeMap map = CodeMapBuilder.Build(read.Shown, read.Index, query, read.MarkedNew, read.Planned);
    Planning.DiffFocusResult<CodeBoxKey>? focus = null;
    if (read.Planned is not null)
    {
      focus = Planning.DiffFocus.ForCodeMap(map);
    }

    CodeMapDto mapDto = CodeMapMapper.ToDto(map, focus, request.DiffsOnly);
    return read.Spots.WithSpots(mapDto);
  }

  /// <inheritdoc />
  public MethodFlowDto MethodFlowFor(MethodFlowRequest request)
  {
    ReadSnapshot read = snapshot;
    RequirePlanForDiffsOnly(read, request.DiffsOnly);
    MethodFlowQuery query = FlowMapper.ToQuery(request);
    MethodFlowTree tree = MethodFlowBuilder.Build(read.Shown, read.Index, query);
    IReadOnlyList<CodeCrumb> path = CodePaths.To(read.Shown, read.Index, query.Member, read.Shown.CodeGrouping);
    Planning.DiffFocusResult<string>? focus = null;
    if (read.Planned is Planning.PlannedSystem planned)
    {
      focus = Planning.DiffFocus.ForFlow(tree, node => FlowMapper.StatusOf(planned, node));
    }

    return FlowMapper.ToDto(
      tree,
      read.Shown,
      read.Index,
      path,
      read.Spots,
      read.Planned,
      focus,
      request.DiffsOnly);
  }

  /// <inheritdoc />
  public IReadOnlyList<FoundItemDto> Find(FindRequest request)
  {
    ReadSnapshot read = snapshot;
    CodeScope? scope = null;
    if (request.Scope is CodeScopeRef scopeRef)
    {
      scope = CodeMapMapper.ToDomain(scopeRef);
    }

    IReadOnlyList<FoundItem> found = ItemFinder.Find(read.Shown, read.Index, request.Search, scope, request.SearchesEntireSystem);
    return found.Select(item => CodeMapMapper.ToDto(item, read.Planned)).ToList();
  }

  /// <inheritdoc />
  public string? FolderPath => openSystem.FolderPath;

  /// <inheritdoc />
  public bool HasUnsavedChanges => openSystem.HasUnsavedChanges;

  /// <inheritdoc />
  public EditLockDto? EditLock => SystemMapper.EditLockOf(openSystem);

  /// <inheritdoc />
  public bool CanEdit => openSystem.CanEdit;

  /// <inheritdoc />
  public string? CodeLocation => openSystem.CodeLocation;

  /// <inheritdoc />
  public CodeLocationsDto CodeLocations => SystemMapper.CodeLocationsOf(openSystem);

  /// <inheritdoc />
  public IReadOnlyList<LanguageAdapterDto> LanguageAdapters
  {
    get
    {
      return codeAdapters
        .Select(adapter => new LanguageAdapterDto(adapter.Id, adapter.Name))
        .ToList();
    }
  }

  /// <inheritdoc />
  public CodePath CodePathFor(string text) => openSystem.CodePathFor(text);

  /// <inheritdoc />
  public IReadOnlyList<SourcePointDto> SourcePointsOn(ItemKind kind)
  {
    return IntegrationCatalog.BuiltIn
      .SourcePointsOn(kind)
      .Select(SystemMapper.ToDto)
      .ToList();
  }

  /// <inheritdoc />
  public LinkTargetsDto LinkTargetsFor(LinkEndRef source, ItemId sourcePointId)
  {
    ReadSnapshot read = snapshot;
    LinkEnd sourceEnd = SystemMapper.ToDomain(source);
    if (sourceEnd.IsCode && read.Planned is not null)
    {
      return SystemMapper.ToDto(read.Shown.PlannedCodeLinkTargetsFor(sourceEnd, sourcePointId));
    }

    LinkTargets targets = read.Shown.LinkTargetsFor(sourceEnd, sourcePointId);
    return SystemMapper.ToDto(targets);
  }

  /// <inheritdoc />
  public void EditSystemDetails(ItemId id, string name, string? description)
  {
    Planning.PlanItemRef item = Planning.PlanItemRef.ForSystem(ShownSystem.Id);
    ApplyEdit(new EditSystemDetailsChange(id, name, description), Planning.PlanEditKind.Edit, item, DetailsFields(id, name, description));
  }

  /// <inheritdoc />
  public void SetCodeGrouping(CodeGrouping grouping) => openSystem.Apply(new SetCodeGroupingChange(grouping));

  /// <inheritdoc />
  public void AddExternalSystem(ItemId id, string name, string? description)
  {
    Planning.PlanItemRef item = Planning.PlanItemRef.ForExternalSystem(id);
    ApplyEdit(new AddExternalSystemChange(id, name, description), Planning.PlanEditKind.Add, item, DetailsFields(id, name, description));
  }

  /// <inheritdoc />
  public void AddPackageGroup(ItemId id, string name, string? description, IReadOnlyList<string> packageNames, CodeScopeRef? home)
  {
    GroupHome? groupHome = SystemMapper.ToHome(home);
    if (openSystem.OpenPlanPlace is not Planning.PlanPlace planPlace)
    {
      openSystem.Apply(new AddPackageGroupChange(id, name, description, packageNames, groupHome));
      return;
    }

    // One entry for the group and one per package it holds (decision D2), made as one step.
    Planning.PlanItemRef group = Planning.PlanItemRef.ForPackageGroup(id);
    List<Planning.PlanEdit> edits = new List<Planning.PlanEdit>
    {
      new Planning.PlanEdit(Planning.PlanEditKind.Add, group, DetailsFields(id, name, description)),
    };
    edits.AddRange(packageNames.Select(packageName => MembershipEdit(packageName, id)));
    ChangeSummary summary = ChangeSummary.ForMany(ChangeAction.Grouped, ItemKind.ExternalPackage, packageNames, name);
    openSystem.Apply(new SetPlanEntryChange(planPlace, edits, openSystem.Clock, summary));
  }

  /// <inheritdoc />
  public void RemoveItems(IReadOnlyList<Api.PlanItemRef> items)
  {
    List<Planning.PlanItemRef> domainItems = items.Select(PlanMapper.ToDomain).ToList();
    if (openSystem.OpenPlanPlace is Planning.PlanPlace planPlace)
    {
      SoftwareSystem shown = ShownSystem;
      List<string> names = domainItems.Select(item => Planning.PlanItemNames.Of(item, shown)).ToList();
      List<Planning.PlanEdit> edits = domainItems
        .Select(item => new Planning.PlanEdit(Planning.PlanEditKind.Remove, item, NoFields))
        .ToList();
      ChangeSummary summary = ChangeSummary.ForMany(ChangeAction.Removed, CommonKindOf(domainItems), names);
      openSystem.Apply(new SetPlanEntryChange(planPlace, edits, openSystem.Clock, summary));
      return;
    }

    RemoveItemsChange change = new RemoveItemsChange(domainItems);
    openSystem.Apply(change);
    if (change.Refused.Count > 0)
    {
      throw new DomainRuleException(string.Join(Environment.NewLine, change.Refused));
    }
  }

  /// <inheritdoc />
  public void RemovePackageGroup(ItemId id)
  {
    ApplyEdit(new RemovePackageGroupChange(id), Planning.PlanEditKind.Remove, Planning.PlanItemRef.ForPackageGroup(id), NoFields);
  }

  /// <inheritdoc />
  public void EditPackageGroup(ItemId currentId, ItemId id, string name, string? description)
  {
    Planning.PlanItemRef item = Planning.PlanItemRef.ForPackageGroup(currentId);
    ApplyEdit(new EditPackageGroupChange(currentId, id, name, description), Planning.PlanEditKind.Edit, item, DetailsFields(id, name, description));
  }

  /// <inheritdoc />
  public void MovePackagesToGroup(IReadOnlyList<string> packageNames, ItemId? groupId, CodeScopeRef? home)
  {
    GroupHome? groupHome = SystemMapper.ToHome(home);
    MovePackagesToGroupChange change = new MovePackagesToGroupChange(packageNames, groupId, groupHome);
    if (openSystem.OpenPlanPlace is not Planning.PlanPlace planPlace)
    {
      openSystem.Apply(change);
      return;
    }

    // One membership entry per package (decision D2), made as one step, summed up as the move is.
    List<Planning.PlanEdit> edits = packageNames.Select(packageName => MembershipEdit(packageName, groupId)).ToList();
    SoftwareSystem shown = openSystem.PlannedView?.Shown ?? openSystem.System;
    change.ApplyTo(shown.Copy());
    openSystem.Apply(new SetPlanEntryChange(planPlace, edits, openSystem.Clock, change.Summary));
  }

  /// <inheritdoc />
  public void EditExternalSystem(ItemId currentId, ItemId id, string name, string? description)
  {
    Planning.PlanItemRef item = Planning.PlanItemRef.ForExternalSystem(currentId);
    ApplyEdit(new EditExternalSystemChange(currentId, id, name, description), Planning.PlanEditKind.Edit, item, DetailsFields(id, name, description));
  }

  /// <inheritdoc />
  public void RemoveExternalSystem(ItemId id)
  {
    ApplyEdit(new RemoveExternalSystemChange(id), Planning.PlanEditKind.Remove, Planning.PlanItemRef.ForExternalSystem(id), NoFields);
  }

  /// <inheritdoc />
  public void AddComponent(ItemId id, string name, string? description)
  {
    Planning.PlanItemRef item = Planning.PlanItemRef.ForComponent(id);
    ApplyEdit(new AddComponentChange(id, name, description), Planning.PlanEditKind.Add, item, DetailsFields(id, name, description));
  }

  /// <inheritdoc />
  public void EditComponent(ItemId currentId, ItemId id, string name, string? description)
  {
    Planning.PlanItemRef item = Planning.PlanItemRef.ForComponent(currentId);
    ApplyEdit(new EditComponentChange(currentId, id, name, description), Planning.PlanEditKind.Edit, item, DetailsFields(id, name, description));
  }

  /// <inheritdoc />
  public void RemoveComponent(ItemId id)
  {
    ApplyEdit(new RemoveComponentChange(id), Planning.PlanEditKind.Remove, Planning.PlanItemRef.ForComponent(id), NoFields);
  }

  /// <inheritdoc />
  public void AddBuildUnit(
    ItemId componentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId)
  {
    RequireKnownAdapter(languageAdapterId);

    AddBuildUnitChange change = new AddBuildUnitChange(componentId, id, name, description, codePath, languageAdapterId);
    Planning.PlanItemRef item = Planning.PlanItemRef.ForBuildUnit(componentId, id);
    ApplyEdit(change, Planning.PlanEditKind.Add, item, BuildUnitFields(id, name, description, codePath, languageAdapterId));
  }

  /// <inheritdoc />
  public void EditBuildUnit(
    ItemId componentId,
    ItemId currentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId)
  {
    RequireKnownAdapter(languageAdapterId);

    EditBuildUnitChange change = new EditBuildUnitChange(
      componentId,
      currentId,
      id,
      name,
      description,
      codePath,
      languageAdapterId);

    Planning.PlanItemRef item = Planning.PlanItemRef.ForBuildUnit(componentId, currentId);
    ApplyEdit(change, Planning.PlanEditKind.Edit, item, BuildUnitFields(id, name, description, codePath, languageAdapterId));
  }

  /// <inheritdoc />
  public Task GenerateCode(IReadOnlyList<BuildUnitRef> buildUnits)
  {
    List<BuildUnitKey> keys = buildUnits.Select(SystemMapper.ToDomain).ToList();
    return generation.Run(openSystem, keys);
  }

  /// <inheritdoc />
  public Task RefreshAllCode() => generation.RunAll(openSystem);

  /// <inheritdoc />
  public void RemoveBuildUnit(ItemId componentId, ItemId id)
  {
    Planning.PlanItemRef item = Planning.PlanItemRef.ForBuildUnit(componentId, id);
    ApplyEdit(new RemoveBuildUnitChange(componentId, id), Planning.PlanEditKind.Remove, item, NoFields);
  }

  /// <inheritdoc />
  public void AddIntegration(IntegrationRef link)
  {
    Integration integration = SystemMapper.ToDomain(link);
    ApplyEdit(new AddIntegrationChange(integration), Planning.PlanEditKind.Add, Planning.PlanItemRef.ForLink(integration), NoFields);
  }

  /// <inheritdoc />
  public void RemoveIntegration(IntegrationRef link)
  {
    Integration integration = SystemMapper.ToDomain(link);
    ApplyEdit(new RemoveIntegrationChange(integration), Planning.PlanEditKind.Remove, Planning.PlanItemRef.ForLink(integration), NoFields);
  }

  /// <inheritdoc />
  public IReadOnlyList<PlanDto> Plans => openSystem.System.Plans.Select(plan => PlanMapper.ToDto(plan, openSystem.FolderPath)).ToList();

  /// <inheritdoc />
  public ItemId? OpenPlanId => openSystem.OpenPlanId;

  /// <inheritdoc />
  public PlanRef? OpenPlanRef => openSystem.OpenPlanPlace is null ? null : PlanMapper.ToRef(openSystem.OpenPlanPlace);

  /// <inheritdoc />
  public IReadOnlyList<PlanChangeDto> PlanChanges
  {
    get
    {
      if (openSystem.PlannedView is not Planning.PlannedSystem planned)
      {
        return Array.Empty<PlanChangeDto>();
      }

      return PlanMapper.ToDto(planned.ChangeTree(), planned.Shown);
    }
  }

  /// <inheritdoc />
  public PlanningHelpDto PlanningHelpFor(CodeOwnerRef owner)
  {
    CodePlanningInfo help = planningHelp.HelpFor(AdapterIdOf(SystemMapper.ToDomain(owner)));
    List<PlanningKindDto> kinds = help.Kinds
      .Select(kind => new PlanningKindDto(
        kind.Kind,
        kind.Labels,
        kind.Details.Select(detail => new PlanningDetailDto(detail.Name, detail.Label, detail.IsList)).ToList()))
      .ToList();

    return new PlanningHelpDto(kinds);
  }

  /// <inheritdoc />
  public void StartPlan(ItemId id, string title, string? description, IReadOnlyList<string> links, string? filePath = null)
  {
    Planning.PlanPlace? place = null;
    if (filePath is not null)
    {
      string fullPath = Path.GetFullPath(filePath);
      place = Planning.PlanPlace.AtFile(fullPath);
    }

    StartPlanChange change = new StartPlanChange(id, title, description, links, openSystem.Clock, place);
    openSystem.Apply(change);
    openSystem.OpenPlan(change.Place);
  }

  /// <inheritdoc />
  public void EditPlan(PlanRef plan, ItemId id, string title, string? description, IReadOnlyList<string> links)
  {
    Planning.PlanPlace place = PlanMapper.ToDomain(plan);
    EditPlanChange change = new EditPlanChange(place, id, title, description, links, openSystem.Clock);
    openSystem.Apply(change);
  }

  /// <inheritdoc />
  public void DeletePlan(PlanRef plan)
  {
    Planning.PlanPlace place = PlanMapper.ToDomain(plan);
    openSystem.Apply(new DeletePlanChange(place));
  }

  /// <inheritdoc />
  public void OpenPlan(PlanRef plan)
  {
    Planning.PlanPlace place = PlanMapper.ToDomain(plan);
    openSystem.OpenPlan(place);
  }

  /// <inheritdoc />
  public Task OpenPlanFile(string planFilePath) => openSystem.OpenPlanFile(planFilePath);

  /// <inheritdoc />
  public Task SavePlanAs(string planFilePath, string? folderPath) => openSystem.SavePlanAs(planFilePath, folderPath);

  /// <inheritdoc />
  public void ClosePlan() => openSystem.ClosePlan();

  /// <inheritdoc />
  public void DiscardUnsavedChanges() => openSystem.DiscardUnsavedChanges();

  /// <inheritdoc />
  public void RevertPlanItem(PlanItemRef item)
  {
    if (openSystem.OpenPlanPlace is not Planning.PlanPlace planPlace)
    {
      throw new DomainRuleException(OpenAPlanToRevertReason);
    }

    openSystem.Apply(new RevertPlanItemChange(planPlace, PlanMapper.ToDomain(item), openSystem.Clock));
  }

  /// <inheritdoc />
  public void MoveBuildUnit(ItemId componentId, ItemId id, ItemId toComponentId)
  {
    BuildUnit buildUnit = ShownSystem.BuildUnitWithId(componentId, id);
    Dictionary<string, string?> fields = BuildUnitFields(id, buildUnit.Name, buildUnit.Description, buildUnit.CodePath, buildUnit.LanguageAdapterId)
      .ToDictionary(field => field.Key, field => field.Value);
    fields[Planning.PlanFields.ComponentId] = toComponentId.Value;
    ApplyPlanOnlyEdit(Planning.PlanEditKind.Edit, Planning.PlanItemRef.ForBuildUnit(componentId, id), fields);
  }

  /// <inheritdoc />
  public void AddCodeNode(
    CodeOwnerRef owner,
    CodeKey? parent,
    CodeNodeKind kind,
    string kindLabel,
    string name,
    string? description,
    IReadOnlyDictionary<string, string> details)
  {
    CodeOwner codeOwner = SystemMapper.ToDomain(owner);
    ItemId? adapterId = AdapterIdOf(codeOwner);
    IReadOnlyCollection<CodeKey> knownTypes = ShownSystem.TypeKeys();
    CodeKey key = planningHelp.KeyFor(adapterId, parent, kind, kindLabel, name, details, knownTypes);
    string shownName = planningHelp.NameFor(adapterId, kind, kindLabel, name, details);
    Planning.PlanItemRef item = Planning.PlanItemRef.ForCode(SoftwareSystem.ItemKindOf(kind), codeOwner, key);
    ApplyPlanOnlyEdit(Planning.PlanEditKind.Add, item, CodeNodeFields(key, kindLabel, shownName, description, parent, details, null));
  }

  /// <inheritdoc />
  public void EditCodeNode(
    CodeBoxRef node,
    string kindLabel,
    string name,
    string? description,
    IReadOnlyDictionary<string, string> details)
  {
    (CodeOwner owner, CodeNode current) = ShownCodeNode(node);
    CodeKey? parent = current.ParentIn(ShownSystem.CodeGrouping);
    ItemId? adapterId = AdapterIdOf(owner);
    string shownName = planningHelp.NameFor(adapterId, current.Kind, kindLabel, name, details);
    CodeKey key = current.Key;
    if (ChangesItsKey(current, kindLabel, shownName, details))
    {
      IReadOnlyCollection<CodeKey> knownTypes = ShownSystem.TypeKeys();
      key = planningHelp.KeyFor(adapterId, parent, current.Kind, kindLabel, name, details, knownTypes);
    }

    Planning.PlanItemRef item = Planning.PlanItemRef.ForCode(SoftwareSystem.ItemKindOf(current.Kind), owner, current.Key);
    IReadOnlyDictionary<string, string?> fields = CodeNodeFields(key, kindLabel, shownName, description, parent, details, current.Details);
    ApplyPlanOnlyEdit(Planning.PlanEditKind.Edit, item, WithOwnerFields(fields, owner));
  }

  /// <inheritdoc />
  public void MoveCodeNode(CodeBoxRef node, CodeBoxRef toParent, bool removesUnusedLinks = false)
  {
    if (openSystem.OpenPlanPlace is not Planning.PlanPlace planPlace)
    {
      throw new DomainRuleException(OpenAPlanFirstReason);
    }

    (CodeOwner owner, CodeNode current) = ShownCodeNode(node);
    MovePreparation preparation = PreparedMove(node, toParent);
    if (preparation.Verdict.RefusedReason is string reason)
    {
      throw new DomainRuleException(reason);
    }

    ItemKind kind = SoftwareSystem.ItemKindOf(current.Kind);
    Planning.PlanItemRef item = Planning.PlanItemRef.ForCode(kind, owner, current.Key);
    CodeOwner toOwner = SystemMapper.ToDomain(toParent.Owner);
    IReadOnlyDictionary<string, string?> nodeFields = CodeNodeFields(current.Key, current.KindLabel, current.Name, current.Description, toParent.Key, current.Details, null);
    IReadOnlyDictionary<string, string?> fields = WithOwnerFields(nodeFields, toOwner);
    Planning.PlanEdit edit = new Planning.PlanEdit(Planning.PlanEditKind.Edit, item, fields);
    string targetName = MoveTargetNameOf(preparation.Snapshot.Shown, toOwner, toParent.Key);
    ChangeSummary summary = ChangeSummary.ForOne(ChangeAction.Moved, kind, current.Name, targetName);
    openSystem.Apply(new SetPlanEntryChange(planPlace, new[] { edit }, openSystem.Clock, summary));
  }

  /// <inheritdoc />
  public CodeMoveCheckDto CodeMoveCheckFor(CodeBoxRef node, CodeBoxRef toParent)
  {
    ReadSnapshot read = RequirePlanForMoves();
    MovePreparation preparation = PrepareMove(read, node, toParent);
    lastMove = preparation;
    CodeOwner fromOwner = SystemMapper.ToDomain(node.Owner);
    return CodeMoveMapper.ToDto(preparation.Verdict, fromOwner, read.Shown, read.Planned);
  }

  /// <inheritdoc />
  public CodeMoveTargetsDto CodeMoveTargetsFor(CodeBoxRef node)
  {
    ReadSnapshot read = RequirePlanForMoves();
    CodeOwner owner = SystemMapper.ToDomain(node.Owner);
    CodeKey key = RequireNodeKey(node);
    CodeMoveTargets targets = read.Shown.PlannedCodeMoveTargetsFor(owner, key);
    return CodeMoveMapper.ToDto(targets);
  }

  /// <inheritdoc />
  public void RemoveCodeNode(CodeBoxRef node)
  {
    (CodeOwner owner, CodeNode current) = ShownCodeNode(node);
    Planning.PlanItemRef item = Planning.PlanItemRef.ForCode(SoftwareSystem.ItemKindOf(current.Kind), owner, current.Key);
    ApplyPlanOnlyEdit(Planning.PlanEditKind.Remove, item, NoFields);
  }

  /// <inheritdoc />
  public void AddFlowStep(FlowStepDraft draft)
  {
    (CodeOwner owner, CodeNode member) = ShownCodeNode(draft.Member);
    string key = PlannedStepKeyPrefix + Guid.NewGuid().ToString(PlannedStepKeyFormat)[..PlannedStepKeyLength];
    Planning.PlanItemRef item = Planning.PlanItemRef.ForFlowStep(owner, member.Key, key);
    FlowStepPlace place = new FlowStepPlace(draft.Place.Parent, draft.Place.Branch, draft.Place.After);
    ApplyPlanOnlyEdit(Planning.PlanEditKind.Add, item, StepFields(draft, place));
  }

  /// <inheritdoc />
  public void EditFlowStep(FlowStepRef step, FlowStepDraft draft)
  {
    (Planning.PlanItemRef item, _, FlowStepPlace place) = ShownFlowStep(step);
    ApplyPlanOnlyEdit(Planning.PlanEditKind.Edit, item, StepFields(draft, place));
  }

  /// <inheritdoc />
  public void MoveFlowStep(FlowStepRef step, FlowPlace place)
  {
    (Planning.PlanItemRef item, FlowStep current, _) = ShownFlowStep(step);
    FlowStepPlace newPlace = new FlowStepPlace(place.Parent, place.Branch, place.After);
    IReadOnlyDictionary<string, string?> fields = FlowStepEntry.FieldsFor(current.Kind, current.Uses, current.Text, current.Name, newPlace);
    ApplyPlanOnlyEdit(Planning.PlanEditKind.Edit, item, fields);
  }

  /// <inheritdoc />
  public void RemoveFlowStep(FlowStepRef step)
  {
    (Planning.PlanItemRef item, _, _) = ShownFlowStep(step);
    ApplyPlanOnlyEdit(Planning.PlanEditKind.Remove, item, NoFields);
  }

  /// <inheritdoc />
  public void AddExternalPackage(string name, string version)
  {
    Planning.PlanItemRef item = Planning.PlanItemRef.ForPackage(ExternalPackage.KeyOf(name.Trim(), version.Trim()));
    ApplyPlanOnlyEdit(Planning.PlanEditKind.Add, item, PackageFields(name, version));
  }

  /// <inheritdoc />
  public void EditExternalPackage(string key, string name, string version)
  {
    Dictionary<string, string?> fields = PackageFields(name, version).ToDictionary(field => field.Key, field => field.Value);
    fields[Planning.PlanFields.Id] = ExternalPackage.KeyOf(name.Trim(), version.Trim());
    ApplyPlanOnlyEdit(Planning.PlanEditKind.Edit, Planning.PlanItemRef.ForPackage(key), fields);
  }

  /// <inheritdoc />
  public void RemoveExternalPackage(string key)
  {
    ApplyPlanOnlyEdit(Planning.PlanEditKind.Remove, Planning.PlanItemRef.ForPackage(key), NoFields);
  }

  /// <inheritdoc />
  public IReadOnlyList<ThreadDto> Threads(ThreadFilter filter)
  {
    ReadSnapshot read = RequirePlanForNotes();
    NoteTarget? on = null;
    if (filter.On is NoteTargetRef onRef)
    {
      ThreadResolver resolver = read.Resolver;
      NoteTarget asNamed = ThreadMapper.TargetOf(onRef);
      on = resolver.Normalized(asNamed);
      ThreadPlace onPlace = ThreadPlace.OnItems(new[] { on });
      RequireFound(resolver, onPlace);
    }

    NoteAuthor appAuthor = openSystem.Notes.Author;
    IReadOnlyList<NoteThread> matched = ThreadFilters.Match(read.ResolvedThreads, on, filter.IsWaitingForAgent);
    return matched.Select(thread => ThreadMapper.ThreadOf(thread, appAuthor)).ToList();
  }

  /// <inheritdoc />
  public IReadOnlyList<ListedThreadDto> ThreadList()
  {
    if (PlannedSnapshot() is not ReadSnapshot read)
    {
      return Array.Empty<ListedThreadDto>();
    }

    NoteAuthor appAuthor = openSystem.Notes.Author;
    return read.ResolvedThreads.Select(thread => ThreadMapper.ListedOf(thread, appAuthor, read.Shown)).ToList();
  }

  /// <inheritdoc />
  public IReadOnlyList<ThreadDto> ThreadsOn(ThreadViewRef view)
  {
    if (PlannedSnapshot() is not ReadSnapshot read)
    {
      return Array.Empty<ThreadDto>();
    }

    Planning.PlanItemRef? scope = null;
    if (view.Scope is Api.PlanItemRef scopeRef)
    {
      Planning.PlanItemRef asNamed = PlanMapper.ToDomain(scopeRef);
      NoteTarget scopeTarget = NoteTarget.ForItem(asNamed);
      scope = read.Resolver.Normalized(scopeTarget).Item;
    }

    NoteAuthor appAuthor = openSystem.Notes.Author;
    IReadOnlyList<NoteThread> shown = ThreadsOnView.For(read.ResolvedThreads, scope);
    return shown.Select(thread => ThreadMapper.ThreadOf(thread, appAuthor)).ToList();
  }

  /// <inheritdoc />
  public ThreadDto Thread(string threadId)
  {
    NoteThread thread = RequireCurrentThread(threadId);
    return ThreadMapper.ThreadOf(thread, openSystem.Notes.Author);
  }

  /// <inheritdoc />
  public async Task StartThread(ThreadPlaceDto place, string text)
  {
    ReadSnapshot read = RequirePlanForNotes();
    ThreadResolver resolver = read.Resolver;
    ThreadPlace asNamed = ThreadMapper.PlaceOf(place);
    ThreadPlace domainPlace = resolver.Normalized(asNamed);
    RequireFound(resolver, domainPlace);
    await openSystem.Notes.Start(domainPlace, text);
  }

  /// <inheritdoc />
  public async Task Reply(string threadId, string text)
  {
    RequireCurrentThread(threadId);
    await openSystem.Notes.Reply(threadId, text);
  }

  /// <inheritdoc />
  public async Task EditNote(string threadId, string noteId, string text)
  {
    RequireCurrentThread(threadId);
    await openSystem.Notes.Edit(threadId, noteId, text);
  }

  /// <inheritdoc />
  public async Task RemoveNote(string threadId, string noteId)
  {
    RequireCurrentThread(threadId);
    await openSystem.Notes.Remove(threadId, noteId);
  }

  /// <inheritdoc />
  public Task Save(string? folderPath) => openSystem.Save(folderPath);

  /// <inheritdoc />
  public Task SetMachineCodeLocation(string absolutePath) => openSystem.SetMachineCodeLocation(absolutePath);

  /// <inheritdoc />
  public Task SetSharedCodeLocation(string absolutePath) => openSystem.SetSharedCodeLocation(absolutePath);

  /// <inheritdoc />
  public Task PickCodeLocationSource(CodeLocationSource source) => openSystem.PickCodeLocationSource(source);

  /// <inheritdoc />
  public void TakeOverEditLock() => openSystem.TakeOverEditLock();

  /// <inheritdoc />
  public void Close() => openSystem.Close();

  // The system reads show: as the open plan has it, or the actual state with no plan open.
  private SoftwareSystem ShownSystem => openSystem.PlannedView?.Shown ?? openSystem.System;

  // Diffs Only shows a plan's changes, so a diffs-only read with no plan open is refused.
  private static void RequirePlanForDiffsOnly(ReadSnapshot read, bool isDiffsOnly)
  {
    if (isDiffsOnly && read.Planned is null)
    {
      throw new DomainRuleException(DiffsOnlyNeedsAPlanReason);
    }
  }

  // Notes belong to a plan, so they need one open; gives the snapshot to read them from.
  // The open plan's thread with this ID, while it's still current: one whose nodes and lines are
  // all gone is out of date and refused like a missing one.
  private NoteThread RequireCurrentThread(string threadId)
  {
    ReadSnapshot read = RequirePlanForNotes();
    NoteThread? thread = read.ResolvedThreads.FirstOrDefault(candidate => candidate.Id == threadId);
    if (thread is null)
    {
      string reason = string.Format(CultureInfo.InvariantCulture, PlanThreads.NoSuchThreadReasonFormat, threadId);
      throw new DomainRuleException(reason);
    }

    return thread;
  }

  // The last snapshot when a plan is open, or null with none: thread reads then give nothing.
  private ReadSnapshot? PlannedSnapshot()
  {
    ReadSnapshot read = snapshot;
    if (read.Planned is null)
    {
      return null;
    }

    return read;
  }

  // A move is worked out on the last snapshot, which needs a plan open.
  private ReadSnapshot RequirePlanForMoves()
  {
    ReadSnapshot read = snapshot;
    if (read.Planned is null)
    {
      throw new DomainRuleException(OpenAPlanFirstReason);
    }

    return read;
  }

  // The last check's verdict when it was for this move on the current snapshot (D4); otherwise
  // the move worked out now.
  private MovePreparation PreparedMove(CodeBoxRef node, CodeBoxRef toParent)
  {
    ReadSnapshot read = snapshot;
    MovePreparation? last = lastMove;
    if (last is not null && last.IsFor(node, toParent, read))
    {
      return last;
    }

    return PrepareMove(read, node, toParent);
  }

  // The name of where a move puts an item: its new parent, or its new owner for the top.
  private static string MoveTargetNameOf(SoftwareSystem shown, CodeOwner toOwner, CodeKey? toParent)
  {
    CodeNode? parent = toParent is null ? null : shown.CodeNodeOf(toOwner, toParent);
    return parent?.Name ?? CodePaths.OwnerNameOf(shown, toOwner);
  }

  // A code item's fields with the build unit or package it's in, so an edit keeps a move to
  // another one.
  private static IReadOnlyDictionary<string, string?> WithOwnerFields(IReadOnlyDictionary<string, string?> fields, CodeOwner owner)
  {
    Dictionary<string, string?> withOwner = fields.ToDictionary(field => field.Key, field => field.Value);
    foreach (KeyValuePair<string, string?> field in CodeNodeEntry.OwnerFieldsOf(owner))
    {
      withOwner[field.Key] = field.Value;
    }

    return withOwner;
  }

  // The verdict on a code item's move, on one snapshot.
  private static MovePreparation PrepareMove(ReadSnapshot read, CodeBoxRef node, CodeBoxRef toParent)
  {
    CodeOwner owner = SystemMapper.ToDomain(node.Owner);
    CodeKey key = RequireNodeKey(node);
    if (read.Shown.CodeNodeOf(owner, key) is null)
    {
      throw new DomainRuleException(string.Format(SoftwareSystem.NoSuchCodeItemReasonFormat, key));
    }

    CodeOwner toOwner = SystemMapper.ToDomain(toParent.Owner);
    CodeMoveVerdict verdict = read.Shown.CodeMoveVerdictFor(owner, key, toOwner, toParent.Key);
    return new MovePreparation(node, toParent, read, verdict);
  }

  private static CodeKey RequireNodeKey(CodeBoxRef box)
  {
    return box.Key ?? throw new DomainRuleException(string.Format(SoftwareSystem.NoSuchCodeItemReasonFormat, string.Empty));
  }

  private ReadSnapshot RequirePlanForNotes()
  {
    ReadSnapshot read = snapshot;
    if (read.Planned is null)
    {
      throw new DomainRuleException(OpenAPlanForNotesReason);
    }

    return read;
  }

  // A comment can only be made on what the plan shows now: every node and line, or the scope.
  private static void RequireFound(ThreadResolver resolver, ThreadPlace place)
  {
    if (place.Inside is Planning.PlanItemRef scope && !resolver.FindsItem(scope))
    {
      string name = ThreadMapper.NameOf(NoteTarget.ForItem(scope));
      string reason = string.Format(NoSuchTargetReasonFormat, name);
      throw new DomainRuleException(reason);
    }

    NoteTarget? missing = place.Targets.FirstOrDefault(target => !resolver.Finds(target));
    if (missing is not null)
    {
      string name = ThreadMapper.NameOf(missing);
      string reason = string.Format(NoSuchTargetReasonFormat, name);
      throw new DomainRuleException(reason);
    }
  }

  // With a plan open, an edit goes into the plan; otherwise the change goes to the actual state.
  private void ApplyEdit(
    ISystemChange change,
    Planning.PlanEditKind kind,
    Planning.PlanItemRef item,
    IReadOnlyDictionary<string, string?> fields)
  {
    if (openSystem.OpenPlanPlace is Planning.PlanPlace planPlace)
    {
      Planning.PlanEdit edit = new Planning.PlanEdit(kind, item, fields);
      openSystem.Apply(new SetPlanEntryChange(planPlace, edit, openSystem.Clock));
      return;
    }

    openSystem.Apply(change);
  }

  // The one kind every item is, or null when they're of mixed kinds or include a link.
  private static ItemKind? CommonKindOf(IReadOnlyList<Planning.PlanItemRef> items)
  {
    List<ItemKind?> kinds = items.Select(item => item.IsLink ? (ItemKind?)null : item.Kind).Distinct().ToList();
    return kinds.Count == 1 ? kinds[0] : null;
  }

  // Puts a package, by name, in a group (or none) under a plan.
  private static Planning.PlanEdit MembershipEdit(string packageName, ItemId? groupId)
  {
    Planning.PlanItemRef membership = Planning.PlanItemRef.ForPackageMembership(packageName);
    Dictionary<string, string?> fields = new Dictionary<string, string?> { [Planning.PlanFields.GroupId] = groupId?.Value };
    return new Planning.PlanEdit(Planning.PlanEditKind.Edit, membership, fields);
  }

  // A change only a plan can make: refused with no plan open.
  private void ApplyPlanOnlyEdit(
    Planning.PlanEditKind kind,
    Planning.PlanItemRef item,
    IReadOnlyDictionary<string, string?> fields)
  {
    if (openSystem.OpenPlanPlace is not Planning.PlanPlace planPlace)
    {
      throw new DomainRuleException(OpenAPlanFirstReason);
    }

    Planning.PlanEdit edit = new Planning.PlanEdit(kind, item, fields);
    openSystem.Apply(new SetPlanEntryChange(planPlace, edit, openSystem.Clock));
  }

  // Only a new name, label or details can give a code item a new key; a new description keeps it.
  private static bool ChangesItsKey(CodeNode current, string kindLabel, string shownName, IReadOnlyDictionary<string, string> details)
  {
    bool sameDetails = current.Details.Count == details.Count
      && details.All(detail => current.Details.TryGetValue(detail.Key, out string? value) && value == detail.Value);
    return current.Name != shownName || current.KindLabel != kindLabel || !sameDetails;
  }

  // A build unit's language adapter, for its planning help; null for a package or no adapter.
  private ItemId? AdapterIdOf(CodeOwner owner)
  {
    if (!owner.IsBuildUnit)
    {
      return null;
    }

    return ShownSystem.BuildUnitWithId(owner.ComponentId!, owner.BuildUnitId!).LanguageAdapterId;
  }

  // The step as the plan names it, what it is, and where it is in the shown system.
  private (Planning.PlanItemRef Item, FlowStep Step, FlowStepPlace Place) ShownFlowStep(FlowStepRef step)
  {
    (CodeOwner owner, CodeNode member) = ShownCodeNode(step.Member);
    FlowStep current = ShownSystem.FlowStepOf(owner, member.Key, step.Key)
      ?? throw new DomainRuleException(string.Format(SoftwareSystem.NoSuchFlowStepReasonFormat, step.Key));
    FlowStepPlace place = ShownSystem.PlaceOfFlowStep(owner, member.Key, step.Key)!;
    return (Planning.PlanItemRef.ForFlowStep(owner, member.Key, step.Key), current, place);
  }

  // Every field of a step, so an edit of one the plan adds keeps them all.
  private IReadOnlyDictionary<string, string?> StepFields(FlowStepDraft draft, FlowStepPlace place)
  {
    LinkEnd? uses = null;
    if (draft.Uses is CodeBoxRef usesBox)
    {
      (CodeOwner usesOwner, CodeNode usesNode) = ShownCodeNode(usesBox);
      uses = LinkEnd.ForCode(SoftwareSystem.ItemKindOf(usesNode.Kind), usesOwner, usesNode.Key);
    }

    return FlowStepEntry.FieldsFor(draft.Kind, uses, draft.Text, draft.Name, place);
  }

  private (CodeOwner Owner, CodeNode Node) ShownCodeNode(CodeBoxRef box)
  {
    CodeOwner owner = SystemMapper.ToDomain(box.Owner);
    CodeKey key = RequireNodeKey(box);
    CodeNode node = ShownSystem.CodeNodeOf(owner, key)
      ?? throw new DomainRuleException(string.Format(SoftwareSystem.NoSuchCodeItemReasonFormat, key));
    return (owner, node);
  }

  // Every field of a code item, so an edit of one the plan adds keeps them all. A detail it had
  // before and no longer has is cleared.
  private static IReadOnlyDictionary<string, string?> CodeNodeFields(
    CodeKey key,
    string kindLabel,
    string name,
    string? description,
    CodeKey? parent,
    IReadOnlyDictionary<string, string> details,
    IReadOnlyDictionary<string, string>? earlierDetails)
  {
    Dictionary<string, string?> fields = new Dictionary<string, string?>
    {
      [Planning.PlanFields.Id] = key.Value,
      [Planning.PlanFields.Name] = name,
      [Planning.PlanFields.Description] = description,
      [Planning.PlanFields.KindLabel] = kindLabel,
      [Planning.PlanFields.Parent] = parent?.Value,
    };

    foreach (string gone in (earlierDetails ?? NoDetails).Keys.Except(details.Keys))
    {
      fields[Planning.PlanFields.DetailPrefix + gone] = null;
    }

    foreach (KeyValuePair<string, string> detail in details)
    {
      fields[Planning.PlanFields.DetailPrefix + detail.Key] = detail.Value;
    }

    return fields;
  }

  private static IReadOnlyDictionary<string, string?> PackageFields(string name, string version)
  {
    return new Dictionary<string, string?>
    {
      [Planning.PlanFields.Name] = name,
      [Planning.PlanFields.Version] = version,
    };
  }

  private static IReadOnlyDictionary<string, string?> DetailsFields(ItemId id, string name, string? description)
  {
    return new Dictionary<string, string?>
    {
      [Planning.PlanFields.Id] = id.Value,
      [Planning.PlanFields.Name] = name,
      [Planning.PlanFields.Description] = description,
    };
  }

  private static IReadOnlyDictionary<string, string?> BuildUnitFields(
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId)
  {
    return new Dictionary<string, string?>
    {
      [Planning.PlanFields.Id] = id.Value,
      [Planning.PlanFields.Name] = name,
      [Planning.PlanFields.Description] = description,
      [Planning.PlanFields.CodePath] = codePath?.Value,
      [Planning.PlanFields.LanguageAdapterId] = languageAdapterId?.Value,
    };
  }

  private void RequireKnownAdapter(ItemId? languageAdapterId)
  {
    if (languageAdapterId is null)
    {
      return;
    }

    if (!codeAdapters.Any(adapter => adapter.Id == languageAdapterId))
    {
      throw new DomainRuleException($"There's no language adapter with the ID \"{languageAdapterId}\".");
    }
  }

  private void OnFolderChanged(object? sender, EventArgs args) => FolderChanged?.Invoke(this, args);

  // Thread reads see each note write from a new snapshot, taken here on the open system's thread.
  private void OnNotesChanged(object? sender, EventArgs args)
  {
    snapshot = ReadSnapshot.Of(openSystem, disk);
    NotesChanged?.Invoke(this, args);
  }

  // Reads see each change, code location changes included, from a new snapshot taken here on the
  // open system's own thread.
  private void OnOpenSystemChanged(object? sender, SystemChangedEventArgs args)
  {
    snapshot = ReadSnapshot.Of(openSystem, disk);
    ItemIdChange? idChange = SystemMapper.IdChangeOf(args.Change);
    ChangeSummaryDto? summary = ChangeSummaryMapper.ToDto(args.Summary, OpenPlan());
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(idChange, summary));
  }

  // The plan open now, which the change went into; null with none open.
  private Planning.Plan? OpenPlan()
  {
    if (openSystem.OpenPlanPlace is not Planning.PlanPlace planPlace)
    {
      return null;
    }

    return openSystem.System.PlanAt(planPlace);
  }
}
