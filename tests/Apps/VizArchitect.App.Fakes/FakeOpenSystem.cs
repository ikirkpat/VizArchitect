using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Fakes;

/// <summary>
/// An open system kept in memory for the app's tests. Edits change <see cref="Current"/> and raise
/// <see cref="Changed"/> as Core does, but check none of Core's rules: a test that needs a rule to
/// break says so with <see cref="FailNextWith"/>. Every call is recorded in <see cref="Calls"/>.
/// </summary>
public sealed partial class FakeOpenSystem : IOpenSystem
{
  /// <summary>The reason sharing is refused before the first save.</summary>
  public const string SaveBeforeSharingReason = "Save the system first.";

  /// <summary>The reason This machine only is refused without a full folder path.</summary>
  public const string MachineFolderNeededReason = "Give the folder's full path.";

  /// <summary>The reason a code path is refused with no code location.</summary>
  public const string NoCodeLocationReason = "Set the system's code location first.";

  /// <summary>The reason a method flow is refused for a member with none scripted.</summary>
  public const string NoScriptedFlowReason = "This member has no method flow.";

  /// <summary>The machine another app's edit lock names.</summary>
  public const string LockMachine = "build-box";

  /// <summary>The reason a write is refused while another app holds the edit lock.</summary>
  public const string LockedReason = "Another app is editing this system.";

  private const string PackageReferenceName = "package reference";
  private const string CallsOutToName = "calls out to";

  private static readonly ItemId CallsOutToId = ItemId.Parse("calls-out-to");

  private readonly List<string> calls = new List<string>();
  private readonly Dictionary<ItemId, string> refusedTargets = new Dictionary<ItemId, string>();
  private readonly List<ItemKind> sourcePointKindsAsked = new List<ItemKind>();
  private string? nextFailure;
  private Exception? saveFailure;
  private string? machinePath;
  private string? sharedPath;
  private CodeLocationSource? pickedSource;
  private readonly List<IReadOnlyList<BuildUnitRef>> generateCodeRequests = new List<IReadOnlyList<BuildUnitRef>>();
  private readonly List<int?> generateLimits = new List<int?>();
  private readonly Dictionary<BuildUnitRef, string> codeProblems = new Dictionary<BuildUnitRef, string>();
  private readonly Dictionary<CodeScopeRef, CodeMapDto> codeMaps = new Dictionary<CodeScopeRef, CodeMapDto>();
  private readonly List<CodeMapRequest> codeMapRequests = new List<CodeMapRequest>();
  private readonly List<IReadOnlyList<PlanItemRef>> removedItemLists = new List<IReadOnlyList<PlanItemRef>>();
  private readonly List<FindRequest> findRequests = new List<FindRequest>();
  private IReadOnlyList<FoundItemDto> foundItems = Array.Empty<FoundItemDto>();
  private Func<CodeMapRequest, CodeMapDto>? codeMapAnswer;
  private readonly Dictionary<CodeBoxRef, MethodFlowDto> methodFlows = new Dictionary<CodeBoxRef, MethodFlowDto>();
  private readonly List<MethodFlowRequest> methodFlowRequests = new List<MethodFlowRequest>();
  private Func<MethodFlowRequest, MethodFlowDto>? methodFlowAnswer;
  private EditLockDto? editLock;
  private SystemDto current;

  /// <summary>
  /// Creates an open system as it would be after starting or opening it.
  /// </summary>
  /// <param name="current">The system.</param>
  /// <param name="folderPath">Its folder, or null if never saved.</param>
  /// <param name="hasUnsavedChanges">Whether it starts with unsaved work.</param>
  public FakeOpenSystem(SystemDto current, string? folderPath, bool hasUnsavedChanges)
  {
    this.current = current;
    FolderPath = folderPath;
    HasUnsavedChanges = hasUnsavedChanges;
  }

  /// <inheritdoc />
  public event EventHandler<OpenSystemChangedEventArgs>? Changed;

  /// <inheritdoc />
  public event EventHandler? FolderChanged;

  /// <inheritdoc />
  public SystemDto Current
  {
    get => WithDiffMarks(current) with { HasNoCodeArtifacts = HasNoCodeAnywhere(current) };
    private set => current = value;
  }

  /// <inheritdoc />
  public string? FolderPath { get; private set; }

  // Whether no build unit has code read here, as Core works it out.
  private static bool HasNoCodeAnywhere(SystemDto system)
  {
    return system.Components
      .SelectMany(component => component.BuildUnits)
      .All(buildUnit => !buildUnit.HasCode);
  }

  /// <inheritdoc />
  public bool HasUnsavedChanges { get; private set; }

  /// <inheritdoc />
  public EditLockDto? EditLock => editLock;

  /// <inheritdoc />
  public bool CanEdit => editLock is null || editLock.IsMine;

  /// <summary>
  /// Makes another app hold the edit lock, as if it had just taken it: every write then throws
  /// <see cref="EditLockedException"/>, as Core does. Raises <see cref="Changed"/>.
  /// </summary>
  public void LockBy(EditLockHolder holder, DateTimeOffset since)
  {
    bool canTakeOver = holder == EditLockHolder.CliSession;
    editLock = new EditLockDto(holder, since, LockMachine, false, canTakeOver);
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
  }

  /// <summary>
  /// Acts as if another app saved <paramref name="saved"/> to the folder and Core read it again:
  /// raises <see cref="Changed"/>, then <see cref="FolderChanged"/>. Records no call.
  /// </summary>
  public void RaiseFolderChanged(SystemDto saved)
  {
    Current = saved;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
    FolderChanged?.Invoke(this, EventArgs.Empty);
  }

  /// <summary>
  /// Raises <see cref="Changed"/> with this summary, as if Core had just made a change that did
  /// what it says. Changes nothing and records no call.
  /// </summary>
  public void RaiseChanged(ChangeSummaryDto summary)
  {
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null, summary));
  }

  /// <summary>
  /// Makes the other app let go of the edit lock. Raises <see cref="Changed"/>.
  /// </summary>
  public void Unlock()
  {
    editLock = null;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
  }

  /// <inheritdoc />
  public string? CodeLocation
  {
    get
    {
      if (pickedSource == CodeLocationSource.Shared && sharedPath is not null && FolderPath is not null)
      {
        return Path.GetFullPath(Path.Combine(FolderPath, sharedPath));
      }

      return machinePath ?? SharedCodeLocationPath();
    }
  }

  /// <inheritdoc />
  public CodeLocationsDto CodeLocations
  {
    get
    {
      string? cannotShareReason = FolderPath is null ? SaveBeforeSharingReason : null;
      return new CodeLocationsDto(machinePath, sharedPath, pickedSource, cannotShareReason);
    }
  }

  /// <inheritdoc />
  public IReadOnlyList<LanguageAdapterDto> LanguageAdapters { get; set; } = new[]
  {
    new LanguageAdapterDto(ItemId.Parse("csharp"), "C#"),
  };

  /// <inheritdoc />
  public bool IsGenerating { get; private set; }

  /// <inheritdoc />
  public IReadOnlyList<IntegrationPatternDto> IntegrationPatterns { get; set; } = new[]
  {
    new IntegrationPatternDto(ItemId.Parse("package-reference"), PackageReferenceName),
    new IntegrationPatternDto(ItemId.Parse("calls-out-to"), CallsOutToName),
    new IntegrationPatternDto(ItemId.Parse("calls"), "calls"),
  };

  /// <summary>
  /// Every code level asked for, in order.
  /// </summary>
  public IReadOnlyList<CodeMapRequest> CodeMapRequests => codeMapRequests;

  /// <summary>
  /// Every method flow asked for, in order.
  /// </summary>
  public IReadOnlyList<MethodFlowRequest> MethodFlowRequests => methodFlowRequests;

  /// <summary>
  /// Every Find asked for, in order.
  /// </summary>
  public IReadOnlyList<FindRequest> FindRequests => findRequests;

  /// <summary>
  /// Makes <see cref="Find"/> answer these items for every search that isn't blank.
  /// </summary>
  public void ScriptFind(params FoundItemDto[] items) => foundItems = items;

  /// <inheritdoc />
  public IReadOnlyList<FoundItemDto> Find(FindRequest request)
  {
    findRequests.Add(request);
    if (string.IsNullOrWhiteSpace(request.Search))
    {
      return Array.Empty<FoundItemDto>();
    }

    return foundItems.Where(item => IsOfKind(item, request.Kinds)).ToList();
  }

  // As Core's Kinds filter: a found item with no box and no level is a component, one with a
  // level but no box a build unit, and anything with a box is code.
  private static bool IsOfKind(FoundItemDto item, IReadOnlyList<ItemKind>? kinds)
  {
    if (kinds is null)
    {
      return true;
    }

    if (item.Box is not null)
    {
      return kinds.Any(kind => kind != ItemKind.Component && kind != ItemKind.BuildUnit);
    }

    ItemKind itemKind = item.Level is null ? ItemKind.Component : ItemKind.BuildUnit;
    return kinds.Contains(itemKind);
  }

  /// <summary>
  /// Makes <see cref="CodeMapFor"/> answer this map for this scope. Unscripted scopes get a map with
  /// no boxes or path: for a component, one line per saved link between build units with an end
  /// in it, as Core gives them; otherwise no lines.
  /// </summary>
  public void ScriptCodeMap(CodeScopeRef scope, CodeMapDto map) => codeMaps[scope] = map;

  /// <summary>
  /// Makes <see cref="CodeMapFor"/> work out every answer from the request, for tests where the map
  /// depends on what's expanded or shown. Takes over from <see cref="ScriptCodeMap"/>.
  /// </summary>
  public void AnswerCodeMap(Func<CodeMapRequest, CodeMapDto> answer) => codeMapAnswer = answer;

  /// <summary>
  /// Makes <see cref="MethodFlowFor"/> answer this flow for this member. An unscripted member is
  /// refused with a <see cref="DomainRuleException"/>, as Core refuses a member with no flow.
  /// </summary>
  public void ScriptMethodFlow(CodeBoxRef member, MethodFlowDto flow) => methodFlows[member] = flow;

  /// <summary>
  /// Makes <see cref="MethodFlowFor"/> work out every answer from the request, for tests where the
  /// flow depends on what's collapsed or shown. Takes over from <see cref="ScriptMethodFlow"/>.
  /// </summary>
  public void AnswerMethodFlow(Func<MethodFlowRequest, MethodFlowDto> answer) => methodFlowAnswer = answer;

  /// <inheritdoc />
  public MethodFlowDto MethodFlowFor(MethodFlowRequest request)
  {
    methodFlowRequests.Add(request);
    RequirePlanForDiffsOnly(request.DiffsOnly);
    if (methodFlowAnswer is not null)
    {
      MethodFlowDto answered = methodFlowAnswer(request);
      return WithDiffMarks(answered, request.DiffsOnly);
    }

    if (methodFlows.TryGetValue(request.Member, out MethodFlowDto? flow))
    {
      return WithDiffMarks(flow, request.DiffsOnly);
    }

    throw new DomainRuleException(NoScriptedFlowReason);
  }

  /// <inheritdoc />
  public CodeMapDto CodeMapFor(CodeMapRequest request)
  {
    codeMapRequests.Add(request);
    RequirePlanForDiffsOnly(request.DiffsOnly);
    if (codeMapAnswer is not null)
    {
      CodeMapDto answered = codeMapAnswer(request);
      return WithDiffMarks(answered, request.DiffsOnly);
    }

    if (codeMaps.TryGetValue(request.Scope, out CodeMapDto? map))
    {
      return WithDiffMarks(map, request.DiffsOnly);
    }

    List<CodeLineDto> savedLines = SavedLinesIn(request.Scope.ComponentId);
    CodeMapDto unscripted = new CodeMapDto(Array.Empty<CodeBoxDto>(), savedLines, Array.Empty<CodeCrumbDto>());
    return WithDiffMarks(unscripted, request.DiffsOnly);
  }

  // The lines Core gives a component's level for its saved links between build units.
  private List<CodeLineDto> SavedLinesIn(ItemId? componentId)
  {
    if (componentId is null)
    {
      return new List<CodeLineDto>();
    }

    return Current.Integrations
      .Where(integration => integration.Link.Source.Kind == ItemKind.BuildUnit && integration.Link.Target.Kind == ItemKind.BuildUnit)
      .Where(integration => integration.Link.Source.ComponentId == componentId || integration.Link.Target.ComponentId == componentId)
      .Select(SavedLine)
      .ToList();
  }

  private static CodeLineDto SavedLine(IntegrationDto integration)
  {
    LinkEndRef source = integration.Link.Source;
    LinkEndRef target = integration.Link.Target;
    CodeBoxRef from = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(source.ComponentId!, source.Id!));
    CodeBoxRef to = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(target.ComponentId!, target.Id!));
    return new CodeLineDto(from, to, integration.PatternName, 1, null, Link: integration.Link);
  }

  /// <summary>
  /// The build units each <see cref="GenerateCode"/> call asked for, in order.
  /// </summary>
  public IReadOnlyList<IReadOnlyList<BuildUnitRef>> GenerateCodeRequests => generateCodeRequests;

  /// <summary>
  /// When set, <see cref="GenerateCode"/> waits for it before finishing, so a test can see the run
  /// while it's going.
  /// </summary>
  public TaskCompletionSource? GenerateGate { get; set; }

  /// <summary>
  /// The build units at once each <see cref="GenerateCode"/> or <see cref="RefreshAllCode"/> call
  /// was given, in order (null when it was left to the machine's setting).
  /// </summary>
  public IReadOnlyList<int?> GenerateLimits => generateLimits;

  /// <summary>The progress the last <see cref="GenerateCode"/> or <see cref="RefreshAllCode"/> was given.</summary>
  public IProgress<GenerationProgressDto>? LastGenerateProgress { get; private set; }

  /// <summary>What <see cref="GenerateCode"/> and <see cref="RefreshAllCode"/> report, in order, before finishing.</summary>
  public IReadOnlyList<GenerationProgressDto> GenerateReports { get; set; } = Array.Empty<GenerationProgressDto>();

  /// <summary>
  /// The name of every method called on the open system, in order.
  /// </summary>
  public IReadOnlyList<string> Calls => calls;

  /// <summary>
  /// The source points every build unit has: the built-in two unless a test sets others.
  /// </summary>
  public IReadOnlyList<SourcePointDto> BuildUnitSourcePoints { get; set; } = new[]
  {
    new SourcePointDto(ItemId.Parse("package-manager"), "package manager", IntegrationIcon.Package),
    new SourcePointDto(ItemId.Parse("source-reference"), "source reference", IntegrationIcon.Package),
  };

  /// <summary>
  /// The source point the open system and every external system have: "system dependency".
  /// </summary>
  public IReadOnlyList<SourcePointDto> SystemSourcePoints { get; } = new[]
  {
    new SourcePointDto(ItemId.Parse("system-dependency"), "system dependency", IntegrationIcon.Arrow),
  };

  /// <summary>
  /// The source points every type has, as the built-in catalog gives them; members have the first.
  /// </summary>
  public IReadOnlyList<SourcePointDto> TypeSourcePoints { get; } = new[]
  {
    new SourcePointDto(ItemId.Parse("reference"), "reference", IntegrationIcon.Call),
    new SourcePointDto(ItemId.Parse("derived"), "derived", IntegrationIcon.Inherits),
    new SourcePointDto(ItemId.Parse("type"), "type", IntegrationIcon.Implements),
  };

  /// <summary>
  /// The source points every region has, as the built-in catalog gives them.
  /// </summary>
  public IReadOnlyList<SourcePointDto> RegionSourcePoints { get; } = new[]
  {
    new SourcePointDto(ItemId.Parse("dependent-region"), "dependent region", IntegrationIcon.DependsOn),
    new SourcePointDto(ItemId.Parse("calling-region"), "calling region", IntegrationIcon.ResultsInCalls),
  };

  /// <summary>
  /// Each kind of item <see cref="SourcePointsOn"/> was asked about, in order.
  /// </summary>
  public IReadOnlyList<ItemKind> SourcePointKindsAsked => sourcePointKindsAsked;

  /// <summary>
  /// The folder the last save went to, or null if there's been no save.
  /// </summary>
  public string? SavedTo { get; private set; }

  /// <summary>
  /// A system with no components, never saved, as File → New system leaves it.
  /// </summary>
  public static FakeOpenSystem NewSystem(string id = "shop", string name = "Shop")
  {
    SystemDto system = new SystemDto(ItemId.Parse(id), name, null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    return new FakeOpenSystem(system, null, true);
  }

  /// <summary>
  /// Sets the code locations the system starts with, as if they'd been set before the test. Raises
  /// nothing and records no call.
  /// </summary>
  public void StartWithCodeLocations(string? machinePath, string? sharedPath, CodeLocationSource? pickedSource)
  {
    this.machinePath = machinePath;
    this.sharedPath = sharedPath;
    this.pickedSource = pickedSource;
    Current = Current with { SharedCodeLocation = sharedPath };
  }

  /// <summary>
  /// Sets the links the system starts with, as if they'd been made before the test. Raises nothing
  /// and records no call.
  /// </summary>
  public void StartWithIntegrations(params IntegrationDto[] integrations)
  {
    Current = Current with { Integrations = integrations };
  }

  /// <summary>
  /// Sets the external systems the system starts with, as if they'd been added before the test.
  /// Raises nothing and records no call.
  /// </summary>
  public void StartWithExternalSystems(params ExternalSystemDto[] externalSystems)
  {
    Current = Current with { ExternalSystems = externalSystems };
  }

  /// <summary>
  /// Sets the external packages the system starts with, as if code generation had found them.
  /// Raises nothing and records no call.
  /// </summary>
  public void StartWithExternalPackages(params ExternalPackageDto[] packages)
  {
    Current = Current with { ExternalPackages = packages };
  }

  /// <summary>
  /// Sets the package groups the system starts with, as if they'd been made before the test.
  /// Raises nothing and records no call.
  /// </summary>
  public void StartWithPackageGroups(params PackageGroupDto[] groups)
  {
    Current = Current with { PackageGroups = groups };
  }

  /// <summary>
  /// Makes <see cref="LinkTargetsFor"/> refuse this build unit as a target, for this reason, as Core
  /// does for a loop or a repeat.
  /// </summary>
  public void RefuseAsTarget(ItemId buildUnitId, string reason) => refusedTargets[buildUnitId] = reason;

  /// <summary>
  /// Makes the next edit throw a <see cref="DomainRuleException"/> with this message, as Core does
  /// when a rule breaks. Nothing changes.
  /// </summary>
  public void FailNextWith(string message) => nextFailure = message;

  /// <summary>
  /// Makes the next save throw this exception. The unsaved work stays.
  /// </summary>
  public void FailSaveWith(Exception exception) => saveFailure = exception;

  /// <inheritdoc />
  public CodePath CodePathFor(string text)
  {
    Record(nameof(CodePathFor));
    string? codeLocation = CodeLocation;
    if (codeLocation is null)
    {
      throw new DomainRuleException(NoCodeLocationReason);
    }

    string trimmed = text.Trim();
    if (!Path.IsPathRooted(trimmed))
    {
      return CodePath.Parse(trimmed);
    }

    return CodePath.Parse(Path.GetRelativePath(codeLocation, trimmed));
  }

  /// <inheritdoc />
  public IReadOnlyList<SourcePointDto> SourcePointsOn(ItemKind kind)
  {
    sourcePointKindsAsked.Add(kind);
    if (kind == ItemKind.BuildUnit)
    {
      return BuildUnitSourcePoints;
    }

    if (kind == ItemKind.System || kind == ItemKind.ExternalSystem)
    {
      return SystemSourcePoints;
    }

    if (kind == ItemKind.Type)
    {
      return TypeSourcePoints;
    }

    if (kind == ItemKind.Member)
    {
      return new[] { TypeSourcePoints[0] };
    }

    if (kind == ItemKind.Region)
    {
      return RegionSourcePoints;
    }

    return Array.Empty<SourcePointDto>();
  }

  /// <summary>
  /// The boxes a link from a type or member can reach, each through the source point's pair, as
  /// Core answers under a plan.
  /// </summary>
  public IReadOnlyList<CodeBoxRef> CodeLinkTargets { get; set; } = Array.Empty<CodeBoxRef>();

  /// <inheritdoc />
  public LinkTargetsDto LinkTargetsFor(LinkEndRef source, ItemId sourcePointId)
  {
    Record(nameof(LinkTargetsFor));
    LinkPairDto pair = PairFrom(sourcePointId);

    Dictionary<ItemId, LinkTargetDto> targets = new Dictionary<ItemId, LinkTargetDto>();
    if (source.Kind is ItemKind.Type or ItemKind.Member)
    {
      Dictionary<CodeBoxRef, LinkTargetDto> codeTargets = CodeLinkTargets.ToDictionary(box => box, box => new LinkTargetDto(pair, null));
      return new LinkTargetsDto(new[] { pair }, targets, codeTargets);
    }

    foreach (ItemId candidateId in CandidateTargetIds(source))
    {
      targets[candidateId] = TargetFor(candidateId, pair);
    }

    return new LinkTargetsDto(new[] { pair }, targets);
  }

  /// <inheritdoc />
  public void EditSystemDetails(ItemId id, string name, string? description)
  {
    Edit(nameof(EditSystemDetails));
    ItemId previousId = Current.Id;
    LinkEndRef before = LinkEndRef.ForSystem(previousId);
    LinkEndRef after = LinkEndRef.ForSystem(id);
    List<IntegrationDto> integrations = Current.Integrations
      .Select(integration => integration with { Link = RePointed(integration.Link, before, after) })
      .ToList();

    Current = Current with { Id = id, Name = name, Description = description, Integrations = integrations };
    MarkChanged(IdChange(ItemKind.System, null, previousId, id));
  }

  /// <inheritdoc />
  public void AddExternalSystem(ItemId id, string name, string? description)
  {
    Edit(nameof(AddExternalSystem));
    ExternalSystemDto externalSystem = new ExternalSystemDto(id, name, description);
    Current = Current with { ExternalSystems = Current.ExternalSystems.Append(externalSystem).ToList() };
    MarkChanged(null);
  }

  /// <inheritdoc />
  public void AddPackageGroup(ItemId id, string name, string? description, IReadOnlyList<string> packageNames, CodeScopeRef? home)
  {
    Edit(nameof(AddPackageGroup));
    LastGroupHome = home;
    PlanStatusDto? status = OpenPlanId is null ? null : new PlanStatusDto(new[] { PlanStatus.New }, null);
    PackageGroupDto group = new PackageGroupDto(id, name, description, packageNames.ToList(), status);
    List<ExternalPackageDto> packages = Current.ExternalPackages
      .Select(package => packageNames.Contains(package.Name, StringComparer.OrdinalIgnoreCase) ? package with { GroupId = id } : package)
      .ToList();
    Current = Current with { PackageGroups = Current.PackageGroups.Append(group).ToList(), ExternalPackages = packages };
    PlanDto? openPlan = Plans.FirstOrDefault(plan => plan.Id == OpenPlanId);
    MarkChanged(null, new ChangeSummaryDto(ChangeAction.Grouped, ItemKind.ExternalPackage, packageNames.ToList(), packageNames.Count, name, openPlan?.Id, openPlan?.Title, 0));
  }

  /// <inheritdoc />
  public void MovePackagesToGroup(IReadOnlyList<string> packageNames, ItemId? groupId, CodeScopeRef? home)
  {
    Edit(nameof(MovePackagesToGroup));
    LastGroupHome = home;
    string? leftName = Current.PackageGroups.FirstOrDefault(group => packageNames.Any(name => group.PackageNames.Contains(name, StringComparer.OrdinalIgnoreCase)))?.Name;
    List<PackageGroupDto> groups = Current.PackageGroups
      .Select(group => group with { PackageNames = group.PackageNames.Where(name => !packageNames.Contains(name, StringComparer.OrdinalIgnoreCase)).ToList() })
      .Select(group => group.Id == groupId ? group with { PackageNames = group.PackageNames.Concat(packageNames).ToList() } : group)
      .ToList();
    List<ExternalPackageDto> packages = Current.ExternalPackages
      .Select(package => packageNames.Contains(package.Name, StringComparer.OrdinalIgnoreCase) ? package with { GroupId = groupId } : package)
      .ToList();
    Current = Current with { PackageGroups = groups, ExternalPackages = packages };
    ChangeAction action = groupId is null ? ChangeAction.LeftGroup : ChangeAction.JoinedGroup;
    string? targetName = groupId is null ? leftName : groups.Single(group => group.Id == groupId).Name;
    PlanDto? openPlan = Plans.FirstOrDefault(plan => plan.Id == OpenPlanId);
    MarkChanged(null, new ChangeSummaryDto(action, ItemKind.ExternalPackage, packageNames.ToList(), packageNames.Count, targetName, openPlan?.Id, openPlan?.Title, 0));
  }

  /// <summary>
  /// The home level the last package group change was made on; null when it was made off the map.
  /// </summary>
  public CodeScopeRef? LastGroupHome { get; private set; }

  /// <summary>
  /// Every list of items <see cref="RemoveItems"/> was asked to remove, in order.
  /// </summary>
  public IReadOnlyList<IReadOnlyList<PlanItemRef>> RemovedItemLists => removedItemLists;

  /// <inheritdoc />
  /// <remarks>Records the items and takes out the components, build units, external systems, groups and regions among them.</remarks>
  public void RemoveItems(IReadOnlyList<PlanItemRef> items)
  {
    Edit(nameof(RemoveItems));
    removedItemLists.Add(items);
    HashSet<ItemId> componentIds = items.Where(item => item.Kind == ItemKind.Component && item.Box is null && item.Link is null).Select(item => item.Id!).ToHashSet();
    HashSet<(ItemId?, ItemId?)> buildUnits = items.Where(item => item.Kind == ItemKind.BuildUnit && item.Box is null && item.Link is null).Select(item => (item.ComponentId, item.Id)).ToHashSet();
    HashSet<ItemId> externalIds = items.Where(item => item.Kind == ItemKind.ExternalSystem && item.Box is null && item.Link is null).Select(item => item.Id!).ToHashSet();
    HashSet<ItemId> groupIds = items.Where(item => item.Kind == ItemKind.PackageGroup).Select(item => item.Id!).ToHashSet();
    List<ComponentDto> components = Current.Components
      .Where(component => !componentIds.Contains(component.Id))
      .Select(component => component with { BuildUnits = component.BuildUnits.Where(unit => !buildUnits.Contains((component.Id, unit.Id))).ToList() })
      .ToList();
    Current = Current with
    {
      Components = components,
      ExternalSystems = Current.ExternalSystems.Where(external => !externalIds.Contains(external.Id)).ToList(),
      PackageGroups = Current.PackageGroups.Where(group => !groupIds.Contains(group.Id)).ToList(),
    };
    TakeOutRegions(items.Where(item => item.Kind == ItemKind.Region && item.Link is null).Select(item => item.Id!).ToList());
    PlanDto? openPlan = Plans.FirstOrDefault(plan => plan.Id == OpenPlanId);
    MarkChanged(null, new ChangeSummaryDto(ChangeAction.Removed, null, Array.Empty<string>(), items.Count, null, openPlan?.Id, openPlan?.Title, 0));
  }

  /// <inheritdoc />
  public void RemovePackageGroup(ItemId id)
  {
    Edit(nameof(RemovePackageGroup));
    PackageGroupDto removed = Current.PackageGroups.FirstOrDefault(group => group.Id == id)
      ?? throw new DomainRuleException($"There's no package group with the ID \"{id}\".");
    List<ExternalPackageDto> packages = Current.ExternalPackages
      .Select(package => package.GroupId == id ? package with { GroupId = null } : package)
      .ToList();
    Current = Current with { PackageGroups = Current.PackageGroups.Where(group => group.Id != id).ToList(), ExternalPackages = packages };
    PlanDto? openPlan = Plans.FirstOrDefault(plan => plan.Id == OpenPlanId);
    string[] itemNames = { removed.Name };
    MarkChanged(null, new ChangeSummaryDto(ChangeAction.Ungrouped, ItemKind.PackageGroup, itemNames, 1, null, openPlan?.Id, openPlan?.Title, 0));
  }

  /// <inheritdoc />
  public void EditPackageGroup(ItemId currentId, ItemId id, string name, string? description)
  {
    Edit(nameof(EditPackageGroup));
    PackageGroupDto old = Current.PackageGroups.FirstOrDefault(group => group.Id == currentId)
      ?? throw new DomainRuleException($"There's no package group with the ID \"{currentId}\".");
    PlanStatusDto? status = OpenPlanId is null ? old.PlanStatus : new PlanStatusDto(new[] { PlanStatus.Modified }, null);
    PackageGroupDto edited = old with { Id = id, Name = name, Description = description, PlanStatus = status };
    List<PackageGroupDto> groups = Current.PackageGroups.Select(group => group.Id == currentId ? edited : group).ToList();
    List<ExternalPackageDto> packages = Current.ExternalPackages
      .Select(package => package.GroupId == currentId ? package with { GroupId = id } : package)
      .ToList();
    Current = Current with { PackageGroups = groups, ExternalPackages = packages };
    ChangeAction action = old.Name == name ? ChangeAction.Edited : ChangeAction.Renamed;
    string[] itemNames = { old.Name };
    string? target = action == ChangeAction.Renamed ? name : null;
    PlanDto? openPlan = Plans.FirstOrDefault(plan => plan.Id == OpenPlanId);
    MarkChanged(IdChange(ItemKind.PackageGroup, null, currentId, id), new ChangeSummaryDto(action, ItemKind.PackageGroup, itemNames, 1, target, openPlan?.Id, openPlan?.Title, 0));
  }

  /// <inheritdoc />
  public void EditExternalSystem(ItemId currentId, ItemId id, string name, string? description)
  {
    Edit(nameof(EditExternalSystem));
    ExternalSystemDto edited = new ExternalSystemDto(id, name, description);
    List<ExternalSystemDto> externalSystems = Current.ExternalSystems
      .Select(externalSystem => externalSystem.Id == currentId ? edited : externalSystem)
      .ToList();

    LinkEndRef before = LinkEndRef.ForExternalSystem(currentId);
    LinkEndRef after = LinkEndRef.ForExternalSystem(id);
    List<IntegrationDto> integrations = Current.Integrations
      .Select(integration => integration with { Link = RePointed(integration.Link, before, after) })
      .ToList();

    Current = Current with { ExternalSystems = externalSystems, Integrations = integrations };
    MarkChanged(IdChange(ItemKind.ExternalSystem, null, currentId, id));
  }

  /// <inheritdoc />
  public void RemoveExternalSystem(ItemId id)
  {
    Edit(nameof(RemoveExternalSystem));
    LinkEndRef removed = LinkEndRef.ForExternalSystem(id);
    List<ExternalSystemDto> externalSystems = Current.ExternalSystems.Where(externalSystem => externalSystem.Id != id).ToList();
    List<IntegrationDto> integrations = Current.Integrations
      .Where(integration => integration.Link.Source != removed && integration.Link.Target != removed)
      .ToList();

    Current = Current with { ExternalSystems = externalSystems, Integrations = integrations };
    MarkChanged(null);
  }

  /// <inheritdoc />
  public void AddComponent(ItemId id, string name, string? description)
  {
    Edit(nameof(AddComponent));
    ComponentDto component = new ComponentDto(id, name, description, Array.Empty<BuildUnitDto>());
    Current = Current with { Components = Current.Components.Append(component).ToList() };
    MarkChanged(null, SummaryOf(ChangeAction.Added, ItemKind.Component, name));
  }

  /// <inheritdoc />
  public void EditComponent(ItemId currentId, ItemId id, string name, string? description)
  {
    Edit(nameof(EditComponent));
    List<ComponentDto> components = Current.Components
      .Select(component => component.Id == currentId ? Renamed(component, id, name, description) : component)
      .ToList();

    Current = Current with { Components = components };
    MarkChanged(IdChange(ItemKind.Component, null, currentId, id));
  }

  /// <inheritdoc />
  public void RemoveComponent(ItemId id)
  {
    Edit(nameof(RemoveComponent));
    Current = Current with { Components = Current.Components.Where(component => component.Id != id).ToList() };
    MarkChanged(null);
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
    Edit(nameof(AddBuildUnit));
    BuildUnitDto buildUnit = new BuildUnitDto(id, name, description, codePath, componentId, languageAdapterId, false, null, null, false);
    ReplaceBuildUnits(componentId, buildUnits => buildUnits.Append(buildUnit));
    MarkChanged(null);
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
    Edit(nameof(EditBuildUnit));
    BuildUnitDto edited = new BuildUnitDto(id, name, description, codePath, componentId, languageAdapterId, false, null, null, false);
    ReplaceBuildUnits(componentId, buildUnits => buildUnits.Select(unit => unit.Id == currentId ? edited : unit));
    MarkChanged(IdChange(ItemKind.BuildUnit, componentId, currentId, id));
  }

  /// <summary>
  /// How many times <see cref="RefreshAllCode"/> was called.
  /// </summary>
  public int RefreshAllCount { get; private set; }

  /// <summary>
  /// Generates every build unit as of now (or gives it its scripted reason), and sets the last
  /// refreshed time. Raises <see cref="Changed"/> once.
  /// </summary>
  public Task RefreshAllCode(IProgress<GenerationProgressDto> progress, int? buildUnitsAtOnce = null)
  {
    Edit(nameof(RefreshAllCode));
    RefreshAllCount++;
    generateLimits.Add(buildUnitsAtOnce);
    ReportTo(progress);
    List<BuildUnitRef> all = Current.Components
      .SelectMany(component => component.BuildUnits)
      .Select(buildUnit => new BuildUnitRef(buildUnit.ComponentId, buildUnit.Id))
      .ToList();

    foreach (BuildUnitRef buildUnit in all)
    {
      MarkGenerated(buildUnit);
    }

    Current = Current with { LastRefreshedAt = DateTimeOffset.Now };
    MarkChanged(null);
    return Task.CompletedTask;
  }

  /// <summary>
  /// Makes the system start grouped this way, as Core works out from its languages.
  /// </summary>
  public void StartWithGrouping(CodeGrouping grouping)
  {
    Current = Current with { StartingGrouping = grouping };
  }

  /// <summary>
  /// Marks a build unit new, as Core does for build units generating adds or reads along the way.
  /// Raises nothing and records no call.
  /// </summary>
  public void MarkNew(BuildUnitRef buildUnit)
  {
    ReplaceBuildUnits(
      buildUnit.ComponentId,
      units => units.Select(unit => unit.Id == buildUnit.Id ? unit with { IsMarkedNew = true } : unit));
  }

  /// <summary>
  /// Makes the next generation of this build unit leave it with this "code not found" reason.
  /// </summary>
  public void FailGenerateWith(BuildUnitRef buildUnit, string problem) => codeProblems[buildUnit] = problem;

  /// <summary>
  /// Generates every requested build unit as of now, or gives it the reason scripted with
  /// <see cref="FailGenerateWith"/>. Raises <see cref="Changed"/> once.
  /// </summary>
  public async Task GenerateCode(IReadOnlyList<BuildUnitRef> buildUnits, IProgress<GenerationProgressDto> progress, int? buildUnitsAtOnce = null)
  {
    Edit(nameof(GenerateCode));
    generateCodeRequests.Add(buildUnits);
    generateLimits.Add(buildUnitsAtOnce);
    ReportTo(progress);
    IsGenerating = true;
    try
    {
      if (GenerateGate is not null)
      {
        await GenerateGate.Task;
      }

      foreach (BuildUnitRef buildUnit in buildUnits)
      {
        MarkGenerated(buildUnit);
      }
    }
    finally
    {
      IsGenerating = false;
    }

    MarkChanged(null);
  }

  private void ReportTo(IProgress<GenerationProgressDto> progress)
  {
    LastGenerateProgress = progress;
    foreach (GenerationProgressDto report in GenerateReports)
    {
      progress.Report(report);
    }
  }

  /// <inheritdoc />
  public void RemoveBuildUnit(ItemId componentId, ItemId id)
  {
    Edit(nameof(RemoveBuildUnit));
    if (OpenPlanId is not null)
    {
      // As in Core, a plan keeps what it removes, marked removed.
      PlanStatusDto removed = new PlanStatusDto(new[] { PlanStatus.Removed }, null);
      ReplaceBuildUnits(componentId, buildUnits => buildUnits.Select(unit => unit.Id == id ? unit with { PlanStatus = removed } : unit));
      MarkChanged(null);
      return;
    }

    ReplaceBuildUnits(componentId, buildUnits => buildUnits.Where(unit => unit.Id != id));
    List<IntegrationDto> kept = Current.Integrations
      .Where(integration => !Touches(integration.Link, componentId, id))
      .ToList();
    Current = Current with { Integrations = kept };
    MarkChanged(null);
  }

  /// <inheritdoc />
  public void AddIntegration(IntegrationRef link)
  {
    Edit(nameof(AddIntegration));
    string patternName = PairFrom(link.SourcePointId).PatternName;
    IntegrationDto integration = new IntegrationDto(link, patternName, false);
    Current = Current with { Integrations = Current.Integrations.Append(integration).ToList() };
    MarkChanged(null);
  }

  /// <inheritdoc />
  public void RemoveIntegration(IntegrationRef link)
  {
    Edit(nameof(RemoveIntegration));
    Current = Current with { Integrations = Current.Integrations.Where(integration => integration.Link != link).ToList() };
    MarkChanged(null);
  }

  /// <summary>
  /// What each folder holds, as a test sets it; a folder not set holds nothing.
  /// </summary>
  public Dictionary<string, CodeArtifactsFolderCheckDto> CodeArtifactsFolderChecks { get; } = new Dictionary<string, CodeArtifactsFolderCheckDto>();

  /// <summary>
  /// The move the next save makes, as a test sets it; none unless set.
  /// </summary>
  public CodeArtifactsMoveDto? PendingMove { get; set; }

  /// <inheritdoc />
  public void SetCodeArtifactsPlace(CodeArtifactsStorage storage, string? machineFolder)
  {
    Record(nameof(SetCodeArtifactsPlace));
    RequireCanEdit();
    bool isMachine = storage == CodeArtifactsStorage.Machine;
    if (isMachine && (string.IsNullOrWhiteSpace(machineFolder) || !Path.IsPathFullyQualified(machineFolder)))
    {
      throw new DomainRuleException(MachineFolderNeededReason);
    }

    string? folder = isMachine ? machineFolder : null;
    string? proposed = folder ?? Current.ProposedCodeArtifactsFolder;
    Current = Current with { CodeArtifacts = storage, CodeArtifactsFolder = folder, ProposedCodeArtifactsFolder = proposed };
    MarkChanged(null);
  }

  /// <inheritdoc />
  public Task<CodeArtifactsFolderCheckDto> CodeArtifactsFolderHolds(string folder)
  {
    Record(nameof(CodeArtifactsFolderHolds));
    CodeArtifactsFolderCheckDto check = CodeArtifactsFolderChecks.GetValueOrDefault(folder, new CodeArtifactsFolderCheckDto(false, null));
    return Task.FromResult(check);
  }

  /// <inheritdoc />
  public Task DeleteMachineCodeArtifacts()
  {
    Record(nameof(DeleteMachineCodeArtifacts));
    RequireCanEdit();
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task<CodeArtifactsMoveDto?> PendingCodeArtifactsMove()
  {
    Record(nameof(PendingCodeArtifactsMove));
    return Task.FromResult(PendingMove);
  }

  /// <summary>
  /// The carry-over the last save was given.
  /// </summary>
  public CodeArtifactsCarryOver? LastCarryOver { get; private set; }

  /// <inheritdoc />
  public Task Save(string? folderPath, CodeArtifactsCarryOver carryOver = CodeArtifactsCarryOver.Leave)
  {
    Record(nameof(Save));
    LastCarryOver = carryOver;
    RequireCanEdit();
    if (saveFailure is not null)
    {
      Exception failure = saveFailure;
      saveFailure = null;
      throw failure;
    }

    FolderPath ??= folderPath;
    SavedTo = FolderPath;
    HasUnsavedChanges = false;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task SetMachineCodeLocation(string absolutePath)
  {
    Record(nameof(SetMachineCodeLocation));
    machinePath = absolutePath;
    pickedSource = CodeLocationSource.Machine;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task SetSharedCodeLocation(string absolutePath)
  {
    Record(nameof(SetSharedCodeLocation));
    RequireCanEdit();
    if (FolderPath is null)
    {
      throw new DomainRuleException(SaveBeforeSharingReason);
    }

    sharedPath = Path.GetRelativePath(FolderPath, absolutePath);
    pickedSource = CodeLocationSource.Shared;
    Current = Current with { SharedCodeLocation = sharedPath };
    MarkChanged(null);
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task PickCodeLocationSource(CodeLocationSource source)
  {
    Record(nameof(PickCodeLocationSource));
    pickedSource = source;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
    return Task.CompletedTask;
  }

  /// <summary>
  /// Takes over the other app's session: the edit lock becomes this system's. Raises
  /// <see cref="Changed"/>.
  /// </summary>
  public void TakeOverEditLock()
  {
    Record(nameof(TakeOverEditLock));
    editLock = null;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(null));
  }

  /// <summary>
  /// Whether <see cref="Close"/> was called.
  /// </summary>
  public bool IsClosed { get; private set; }

  /// <summary>
  /// Notes that the system was closed. Not recorded in <see cref="Calls"/>.
  /// </summary>
  public void Close() => IsClosed = true;

  // The built-in pairs: package manager → package, source reference → source code, and system
  // dependency → system dependency target.
  private static LinkPairDto PairFrom(ItemId sourcePointId)
  {
    if (sourcePointId == ItemId.Parse("system-dependency"))
    {
      return new LinkPairDto(CallsOutToId, CallsOutToName, ItemId.Parse("system-dependency-target"), "system dependency target", IntegrationIcon.Arrow);
    }

    if (sourcePointId == ItemId.Parse("dependent-region"))
    {
      return new LinkPairDto(ItemId.Parse("depends-on"), "depends on", ItemId.Parse("needed-region"), "needed region", IntegrationIcon.DependsOn);
    }

    if (sourcePointId == ItemId.Parse("calling-region"))
    {
      return new LinkPairDto(ItemId.Parse("results-in-calls-to"), "results in calls to", ItemId.Parse("called-region"), "called region", IntegrationIcon.ResultsInCalls);
    }

    ItemId patternId = ItemId.Parse("package-reference");
    if (sourcePointId == ItemId.Parse("source-reference"))
    {
      return new LinkPairDto(patternId, "package reference", ItemId.Parse("source-code"), "source code", IntegrationIcon.Package);
    }

    return new LinkPairDto(patternId, "package reference", ItemId.Parse("package"), "package", IntegrationIcon.Package);
  }

  private LinkTargetDto TargetFor(ItemId buildUnitId, LinkPairDto pair)
  {
    if (refusedTargets.TryGetValue(buildUnitId, out string? reason))
    {
      return new LinkTargetDto(null, reason);
    }

    return new LinkTargetDto(pair, null);
  }

  // The other build units in the source's component, every other region, or every other system.
  private IEnumerable<ItemId> CandidateTargetIds(LinkEndRef source)
  {
    if (source.Kind == ItemKind.BuildUnit)
    {
      ComponentDto component = Current.Components.Single(candidate => candidate.Id == source.ComponentId);
      return component.BuildUnits.Select(unit => unit.Id).Where(id => id != source.Id);
    }

    if (source.Kind == ItemKind.Region)
    {
      return Current.Regions.Select(region => region.Id).Where(id => id != source.Id);
    }

    IEnumerable<ItemId> systemIds = new[] { Current.Id }.Concat(Current.ExternalSystems.Select(external => external.Id));
    return systemIds.Where(id => id != source.Id);
  }

  private static IntegrationRef RePointed(IntegrationRef link, LinkEndRef before, LinkEndRef after)
  {
    LinkEndRef source = link.Source == before ? after : link.Source;
    LinkEndRef target = link.Target == before ? after : link.Target;
    return link with { Source = source, Target = target };
  }

  private static bool Touches(IntegrationRef link, ItemId componentId, ItemId buildUnitId)
  {
    bool isSource = link.Source.ComponentId == componentId && link.Source.Id == buildUnitId;
    bool isTarget = link.Target.ComponentId == componentId && link.Target.Id == buildUnitId;
    return isSource || isTarget;
  }

  private static ComponentDto Renamed(ComponentDto component, ItemId id, string name, string? description)
  {
    List<BuildUnitDto> buildUnits = component.BuildUnits.Select(unit => unit with { ComponentId = id }).ToList();
    return new ComponentDto(id, name, description, buildUnits);
  }

  private static ItemIdChange? IdChange(ItemKind kind, ItemId? componentId, ItemId previousId, ItemId id)
  {
    if (previousId == id)
    {
      return null;
    }

    return new ItemIdChange(kind, componentId, previousId, id);
  }

  private string? SharedCodeLocationPath()
  {
    if (sharedPath is null || FolderPath is null)
    {
      return null;
    }

    return Path.GetFullPath(Path.Combine(FolderPath, sharedPath));
  }

  private void MarkGenerated(BuildUnitRef buildUnit)
  {
    codeProblems.TryGetValue(buildUnit, out string? problem);
    DateTimeOffset? generatedAt = problem is null ? DateTimeOffset.Now : null;

    ReplaceBuildUnits(
      buildUnit.ComponentId,
      units => units.Select(unit => unit.Id == buildUnit.Id ? unit with { HasCode = problem is null, LastGeneratedAt = generatedAt, CodeProblem = problem } : unit));
  }

  private void ReplaceBuildUnits(ItemId componentId, Func<IEnumerable<BuildUnitDto>, IEnumerable<BuildUnitDto>> change)
  {
    List<ComponentDto> components = Current.Components
      .Select(component => component.Id == componentId ? component with { BuildUnits = change(component.BuildUnits).ToList() } : component)
      .ToList();

    Current = Current with { Components = components };
  }

  private void Edit(string methodName)
  {
    Record(methodName);
    RequireCanEdit();
    if (nextFailure is null)
    {
      return;
    }

    string message = nextFailure;
    nextFailure = null;
    throw new DomainRuleException(message);
  }

  private void Record(string methodName) => calls.Add(methodName);

  private void RequireCanEdit()
  {
    if (editLock is null || editLock.IsMine)
    {
      return;
    }

    string holder = HolderNameOf(editLock.Holder);
    throw new EditLockedException(LockedReason, holder, editLock.Since, editLock.Machine);
  }

  /// <summary>
  /// The holder as Core's lock record names it, such as <c>cli-session</c>.
  /// </summary>
  public static string HolderNameOf(EditLockHolder holder)
  {
    if (holder == EditLockHolder.CliSession)
    {
      return "cli-session";
    }

    if (holder == EditLockHolder.CliCommand)
    {
      return "cli-command";
    }

    return "desktop";
  }

  private void MarkChanged(ItemIdChange? idChange, ChangeSummaryDto? summary = null)
  {
    HasUnsavedChanges = true;
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(idChange, summary));
  }

  // One item changed, under the open plan if there is one, as Core would sum it up.
  private ChangeSummaryDto SummaryOf(ChangeAction action, ItemKind kind, string name)
  {
    PlanDto? openPlan = Plans.FirstOrDefault(plan => plan.Id == OpenPlanId);
    return new ChangeSummaryDto(action, kind, new[] { name }, 1, null, openPlan?.Id, openPlan?.Title, 0);
  }
}
