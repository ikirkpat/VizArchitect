using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Fakes;

/// <summary>
/// The plan members of the fake: plans are kept in <see cref="Plans"/> without Core's rules, and the
/// plan-only writes are recorded (in <see cref="Calls"/> and <see cref="PlanWrites"/>). Build unit
/// moves and package writes also show in <see cref="Current"/>, as the plan's view would show them;
/// code item writes show nowhere.
/// </summary>
public sealed partial class FakeOpenSystem
{
  /// <summary>The folder inside a system folder that holds its plans, as Core names it.</summary>
  public const string PlansFolderName = "plans";

  /// <summary>The reason a plan-only write is refused with no plan open.</summary>
  public const string NoPlanOpenReason = "Open a plan first.";

  private readonly List<PlanWrite> planWrites = new List<PlanWrite>();
  private readonly List<BuildUnitMove> buildUnitMoves = new List<BuildUnitMove>();
  private readonly List<IReadOnlyList<BuildUnitRef>> moveTargetRequests = new List<IReadOnlyList<BuildUnitRef>>();
  private readonly List<CodeOwnerRef> planningHelpRequests = new List<CodeOwnerRef>();
  private readonly Dictionary<string, PlanDto> planFilesOnDisk = new Dictionary<string, PlanDto>();
  private SystemDto? actualCurrent;
  private PlanRef? openPlanRef;

  /// <inheritdoc />
  public IReadOnlyList<PlanDto> Plans { get; set; } = Array.Empty<PlanDto>();

  /// <inheritdoc />
  public ItemId? OpenPlanId { get; set; }

  /// <summary>
  /// Where the open plan's file is. Null with no plan open; with <see cref="OpenPlanId"/> set and
  /// no place given, the plan named after it in the plans folder.
  /// </summary>
  public PlanRef? OpenPlanRef
  {
    get
    {
      if (OpenPlanId is not ItemId id)
      {
        return null;
      }

      return openPlanRef ?? FakePlans.InPlansFolder(id);
    }
    set
    {
      openPlanRef = value;
    }
  }

  /// <inheritdoc />
  public IReadOnlyList<PlanChangeDto> PlanChanges { get; set; } = Array.Empty<PlanChangeDto>();

  /// <summary>
  /// What <see cref="PlanningHelpFor"/> answers, whatever the owner.
  /// </summary>
  public PlanningHelpDto PlanningHelp { get; set; } = new PlanningHelpDto(Array.Empty<PlanningKindDto>());

  /// <summary>
  /// Every owner <see cref="PlanningHelpFor"/> was asked about, in order.
  /// </summary>
  public IReadOnlyList<CodeOwnerRef> PlanningHelpRequests => planningHelpRequests;

  /// <summary>
  /// Every plan write that isn't kept in <see cref="Plans"/> (reverts, moves, code items and
  /// packages), with its arguments, in order.
  /// </summary>
  public IReadOnlyList<PlanWrite> PlanWrites => planWrites;

  /// <summary>
  /// The time the fake gives a plan it starts or edits.
  /// </summary>
  public DateTimeOffset PlanTime { get; set; } = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

  /// <summary>
  /// Starts with these plans, none open.
  /// </summary>
  public void StartWithPlans(params PlanDto[] plans) => Plans = plans;

  /// <inheritdoc />
  public PlanningHelpDto PlanningHelpFor(CodeOwnerRef owner)
  {
    planningHelpRequests.Add(owner);
    return PlanningHelp;
  }

  /// <inheritdoc />
  public void StartPlan(ItemId id, string title, string? description, IReadOnlyList<string> links, string? filePath = null)
  {
    Edit(nameof(StartPlan));
    PlanRef planRef = filePath is null ? FakePlans.InPlansFolder(id) : PlanRef.ForFile(filePath);
    PlanDto plan = new PlanDto(id, title, description, links, PlanTime, PlanTime, planRef, filePath);
    Plans = Plans.Append(plan).ToList();
    OpenPlanId = id;
    OpenPlanRef = planRef;
    MarkChanged(null);
  }

  /// <inheritdoc />
  public void EditPlan(PlanRef plan, ItemId id, string title, string? description, IReadOnlyList<string> links)
  {
    Edit(nameof(EditPlan));
    PlanDto current = PlanAt(plan);
    PlanRef newRef = plan;
    if (plan == FakePlans.InPlansFolder(current.Id))
    {
      newRef = FakePlans.InPlansFolder(id);
    }

    PlanDto edited = current with { Id = id, Title = title, Description = description, Links = links, UpdatedAt = PlanTime, Ref = newRef };
    Plans = Plans.Select(candidate => candidate.Ref == plan ? edited : candidate).ToList();
    if (OpenPlanRef == plan)
    {
      OpenPlanId = id;
      OpenPlanRef = newRef;
    }

    MarkChanged(null);
  }

  /// <inheritdoc />
  public void DeletePlan(PlanRef plan)
  {
    Edit(nameof(DeletePlan));
    Plans = Plans.Where(candidate => candidate.Ref != plan).ToList();
    if (OpenPlanRef == plan)
    {
      OpenPlanId = null;
      OpenPlanRef = null;
    }

    MarkChanged(null);
  }

  /// <summary>
  /// Puts a plan file at a path, for <see cref="OpenPlanFile"/> to read. The plan is named by that
  /// file.
  /// </summary>
  public void PutPlanFile(string planFilePath, PlanDto plan)
  {
    PlanRef planRef = PlanRef.ForFile(planFilePath);
    planFilesOnDisk[planFilePath] = plan with { Ref = planRef, FilePath = planFilePath };
  }

  /// <summary>
  /// True when this system has a folder and the plan file's system file is in it.
  /// </summary>
  public bool IsSystemOf(PlanFileDto planFile)
  {
    if (FolderPath is null)
    {
      return false;
    }

    string folderPath = Path.GetFullPath(FolderPath);
    string systemFolder = Path.GetDirectoryName(Path.GetFullPath(planFile.SystemFilePath))!;
    return folderPath == systemFolder;
  }

  /// <summary>
  /// Opens the listed plan with that file (for a file in the system folder's <c>plans</c> folder, the
  /// plan with that file name there), or else the plan put there with <see cref="PutPlanFile"/>,
  /// listing it from then on.
  /// </summary>
  public Task OpenPlanFile(string planFilePath)
  {
    Record(nameof(OpenPlanFile));
    PlanRef inPlansFolder = PlanRef.ForPlansFolder(Path.GetFileName(planFilePath));
    bool isInPlansFolder = FolderPath is not null && Path.Combine(FolderPath, PlansFolderName, Path.GetFileName(planFilePath)) == planFilePath;
    PlanDto? listed = Plans.FirstOrDefault(plan => plan.FilePath == planFilePath || (isInPlansFolder && plan.Ref == inPlansFolder));
    if (listed is null)
    {
      if (!planFilesOnDisk.TryGetValue(planFilePath, out PlanDto? onDisk))
      {
        throw new SystemFolderException($"There's no plan file {planFilePath}.");
      }

      Plans = Plans.Append(onDisk).ToList();
      listed = onDisk;
    }

    Open(listed);
    return Task.CompletedTask;
  }

  /// <summary>
  /// The plan file the last Save As wrote the open plan to, or null if none ran.
  /// </summary>
  public string? SavedPlanAs { get; private set; }

  /// <summary>
  /// Saves as <see cref="Save"/> does, with the open plan moved to that file and kept open there.
  /// </summary>
  public async Task SavePlanAs(string planFilePath, string? folderPath)
  {
    Record(nameof(SavePlanAs));
    PlanDto open = Plans.First(plan => plan.Ref == OpenPlanRef);
    await Save(folderPath);

    PlanDto moved = open with { Ref = PlanRef.ForFile(planFilePath), FilePath = planFilePath, IsRecent = true };
    Plans = Plans.Append(moved).ToList();
    SavedPlanAs = planFilePath;
    Open(moved);
  }

  /// <inheritdoc />
  public void OpenPlan(PlanRef plan)
  {
    Record(nameof(OpenPlan));
    PlanDto opened = PlanAt(plan);
    Open(opened);
  }

  // As in Core, edits made while a plan is open show only until it's closed.
  private void Open(PlanDto opened)
  {
    actualCurrent ??= Current;
    OpenPlanId = opened.Id;
    OpenPlanRef = opened.Ref;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
  }

  /// <inheritdoc />
  public void ClosePlan()
  {
    Record(nameof(ClosePlan));
    OpenPlanId = null;
    OpenPlanRef = null;
    Current = actualCurrent ?? Current;
    actualCurrent = null;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
  }

  /// <inheritdoc />
  public void DiscardUnsavedChanges()
  {
    Record(nameof(DiscardUnsavedChanges));
    if (FolderPath is null)
    {
      return;
    }

    HasUnsavedChanges = false;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
  }

  /// <inheritdoc />
  public void RevertPlanItem(PlanItemRef item) => WritePlan(nameof(RevertPlanItem), item);

  /// <summary>
  /// What <see cref="BuildUnitMoveTargetsFor"/> answers: a refused reason by component ID, none
  /// listed meaning allowed.
  /// </summary>
  public IReadOnlyDictionary<ItemId, string?> MoveRefusedReasons { get; set; } = new Dictionary<ItemId, string?>();

  /// <summary>
  /// Every <see cref="BuildUnitMoveTargetsFor"/> call, in order.
  /// </summary>
  public IReadOnlyList<IReadOnlyList<BuildUnitRef>> MoveTargetRequests => moveTargetRequests;

  /// <inheritdoc />
  public BuildUnitMoveTargetsDto BuildUnitMoveTargetsFor(IReadOnlyList<BuildUnitRef> buildUnits)
  {
    moveTargetRequests.Add(buildUnits);
    Dictionary<ItemId, string?> reasons = Current.Components.ToDictionary(
      component => component.Id,
      component => MoveRefusedReasons.GetValueOrDefault(component.Id));

    return new BuildUnitMoveTargetsDto(reasons);
  }

  /// <summary>
  /// Every <see cref="MoveBuildUnits"/> call, in order.
  /// </summary>
  public IReadOnlyList<BuildUnitMove> BuildUnitMoves => buildUnitMoves;

  /// <inheritdoc />
  /// <remarks>
  /// Works with or without a plan, as Core does; build units already in the component stay. A
  /// failure set with <c>FailNextWith</c> refuses it.
  /// </remarks>
  public void MoveBuildUnits(IReadOnlyList<BuildUnitRef> buildUnits, ItemId toComponentId)
  {
    Edit(nameof(MoveBuildUnits));
    buildUnitMoves.Add(new BuildUnitMove(buildUnits, toComponentId));
    HashSet<BuildUnitRef> moving = buildUnits.Where(buildUnit => buildUnit.ComponentId != toComponentId).ToHashSet();
    List<BuildUnitDto> moved = Current.Components
      .SelectMany(component => component.BuildUnits)
      .Where(buildUnit => moving.Contains(new BuildUnitRef(buildUnit.ComponentId, buildUnit.Id)))
      .Select(buildUnit => buildUnit with { ComponentId = toComponentId })
      .ToList();

    List<ComponentDto> components = Current.Components
      .Select(component => component with { BuildUnits = component.BuildUnits.Where(buildUnit => !moving.Contains(new BuildUnitRef(component.Id, buildUnit.Id))).ToList() })
      .Select(component => component.Id == toComponentId ? component with { BuildUnits = component.BuildUnits.Concat(moved).ToList() } : component)
      .ToList();

    Current = Current with { Components = components };
    MarkChanged(null);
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
    WritePlan(nameof(AddCodeNode), owner, parent, kind, kindLabel, name, description, details);
  }

  /// <inheritdoc />
  public void EditCodeNode(
    CodeBoxRef node,
    string kindLabel,
    string name,
    string? description,
    IReadOnlyDictionary<string, string> details)
  {
    WritePlan(nameof(EditCodeNode), node, kindLabel, name, description, details);
  }

  /// <inheritdoc />
  public void MoveCodeNode(CodeBoxRef node, CodeBoxRef toParent, bool removesUnusedLinks = false)
  {
    WritePlan(nameof(MoveCodeNode), node, toParent, removesUnusedLinks);
  }

  /// <inheritdoc />
  public void RemoveCodeNode(CodeBoxRef node) => WritePlan(nameof(RemoveCodeNode), node);

  /// <inheritdoc />
  public void AddFlowStep(FlowStepDraft draft) => WritePlan(nameof(AddFlowStep), draft);

  /// <inheritdoc />
  public void EditFlowStep(FlowStepRef step, FlowStepDraft draft) => WritePlan(nameof(EditFlowStep), step, draft);

  /// <inheritdoc />
  public void MoveFlowStep(FlowStepRef step, FlowPlace place) => WritePlan(nameof(MoveFlowStep), step, place);

  /// <inheritdoc />
  public void RemoveFlowStep(FlowStepRef step) => WritePlan(nameof(RemoveFlowStep), step);

  /// <inheritdoc />
  public void AddExternalPackage(string name, string version)
  {
    RecordPlanWrite(nameof(AddExternalPackage), name, version);
    PackageGroupDto? group = Current.PackageGroups.FirstOrDefault(candidate => candidate.PackageNames.Contains(name, StringComparer.OrdinalIgnoreCase));
    ExternalPackageDto package = PackageOf(name, version) with { GroupId = group?.Id };
    Current = Current with { ExternalPackages = Current.ExternalPackages.Append(package).ToList() };
    MarkChanged(null);
  }

  /// <inheritdoc />
  public void EditExternalPackage(string key, string name, string version)
  {
    RecordPlanWrite(nameof(EditExternalPackage), key, name, version);
    List<ExternalPackageDto> packages = Current.ExternalPackages
      .Select(package => package.Key == key ? PackageOf(name, version) : package)
      .ToList();

    Current = Current with { ExternalPackages = packages };
    MarkChanged(null);
  }

  /// <inheritdoc />
  public void RemoveExternalPackage(string key)
  {
    RecordPlanWrite(nameof(RemoveExternalPackage), key);
    Current = Current with { ExternalPackages = Current.ExternalPackages.Where(package => package.Key != key).ToList() };
    MarkChanged(null);
  }

  // Keyed name@version, as Core keys packages.
  private static ExternalPackageDto PackageOf(string name, string version)
  {
    return new ExternalPackageDto(name.Trim() + "@" + version.Trim(), name.Trim(), version.Trim(), false);
  }

  private PlanDto PlanAt(PlanRef plan)
  {
    PlanDto? found = Plans.FirstOrDefault(candidate => candidate.Ref == plan);
    if (found is null)
    {
      string place = plan.FilePath ?? plan.PlansFolderFileName ?? string.Empty;
      throw new DomainRuleException($"There's no plan at \"{place}\".");
    }

    return found;
  }

  private void WritePlan(string methodName, params object?[] arguments)
  {
    RecordPlanWrite(methodName, arguments);
    MarkChanged(null);
  }

  // Like Core, a plan write needs an open plan; the fake checks nothing else.
  private void RecordPlanWrite(string methodName, params object?[] arguments)
  {
    Edit(methodName);
    if (OpenPlanId is null)
    {
      throw new DomainRuleException(NoPlanOpenReason);
    }

    planWrites.Add(new PlanWrite(methodName, arguments));
  }
}

/// <summary>
/// One plan write the fake recorded.
/// </summary>
/// <param name="Method">The <see cref="IOpenSystem"/> method called.</param>
/// <param name="Arguments">Its arguments, in order.</param>
public sealed record PlanWrite(string Method, IReadOnlyList<object?> Arguments);

/// <summary>
/// One build unit move the fake recorded.
/// </summary>
/// <param name="BuildUnits">The build units asked to move.</param>
/// <param name="ToComponentId">The component they were moved to.</param>
public sealed record BuildUnitMove(IReadOnlyList<BuildUnitRef> BuildUnits, ItemId ToComponentId);
