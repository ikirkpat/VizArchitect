using VizArchitect.App.Desktop.Text;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The map of the open system: the level shown, plus what's there on every level (the status bar
/// and the system's own buttons).
/// </summary>
public partial class SystemMapViewModel : ObservableObject
{
  private readonly IDialogService dialogs;
  private readonly Func<CodeSpotDto, Task> openInEditor;
  private readonly ChangeListModeMemory? changeListModes;
  private readonly WorldLevelViewModel worldLevel;
  private readonly SystemLevelViewModel systemLevel;
  private readonly Dictionary<ItemId, ComponentLevelViewModel> componentLevels =
    new Dictionary<ItemId, ComponentLevelViewModel>();
  private readonly Dictionary<CodeScopeRef, CodeLevelViewModel> codeLevels =
    new Dictionary<CodeScopeRef, CodeLevelViewModel>();
  private readonly Dictionary<CodeBoxRef, MethodFlowLevelViewModel> flowLevels =
    new Dictionary<CodeBoxRef, MethodFlowLevelViewModel>();
  private readonly CodeMoveMenu moveMenu;

  [ObservableProperty]
  private MapLevelViewModel level;

  [ObservableProperty]
  private bool isGenerating;

  [ObservableProperty]
  private bool showsPlatformLibraries;

  [ObservableProperty]
  private bool showsExternalPackages = true;

  [ObservableProperty]
  private bool showsOtherBuildUnits = true;

  /// <summary>
  /// Whether this window's map shows regions and what's placed in them. Never saved.
  /// </summary>
  [ObservableProperty]
  private bool isShowingRegions = true;

  [ObservableProperty]
  private bool isDiffsOnly;

  [ObservableProperty]
  private bool isPrimarilyNodes;

  [ObservableProperty]
  private bool isShowingRemoved = true;

  /// <summary>
  /// How build units' code is grouped on this window's map: by namespace or by folder. It starts
  /// at the system's starting grouping and is never saved.
  /// </summary>
  [ObservableProperty]
  private CodeGrouping grouping;

  [ObservableProperty]
  private LayoutOrientation layoutOrientation = LayoutOrientation.TopToBottom;

  private IReadOnlyCollection<string> hiddenLabelPatterns = Array.Empty<string>();

  private bool isMovingThroughHistory;
  private PendingArrival? pendingArrival;

  private MapBoxViewModel? detailsBox;

  /// <summary>
  /// Creates the map for an open system.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="dialogs">Shows dialogs and messages.</param>
  /// <param name="openInEditor">Opens a box's code in the code editor, or shows why it can't be opened.</param>
  /// <param name="backgroundRunner">Runs the map's slow work off the UI thread.</param>
  /// <param name="codeCut">The code item cut, shared by every window of the system; null for a map of its own, which makes its own.</param>
  /// <param name="changeListModes">The change list view mode last picked in the app; null for a map of its own, whose change list starts in Minimal.</param>
  public SystemMapViewModel(
    IOpenSystem openSystem,
    IDialogService dialogs,
    Func<CodeSpotDto, Task> openInEditor,
    IBackgroundRunner backgroundRunner,
    SharedCodeCut? codeCut = null,
    ChangeListModeMemory? changeListModes = null)
  {
    this.changeListModes = changeListModes;
    OpenSystem = openSystem;
    this.dialogs = dialogs;
    this.openInEditor = openInEditor;

    ownsCodeCut = codeCut is null;
    this.codeCut = codeCut ?? new SharedCodeCut(openSystem);
    this.codeCut.PropertyChanged += OnCodeCutChanged;
    markedCutNode = this.codeCut.Cut?.Node;

    Activity = new MapActivity(backgroundRunner);
    Activity.PropertyChanged += OnActivityPropertyChanged;
    moveMenu = new CodeMoveMenu(openSystem, dialogs, Activity, () => Cut, CutCode, ClearCutEverywhere);
    Navigator = new MapNavigator(this);

    worldLevel = MakeWorldLevel();
    systemLevel = MakeSystemLevel();
    level = systemLevel;
    grouping = openSystem.Current.StartingGrouping;

    LabelToggles = openSystem.IntegrationPatterns
      .Select(pattern => new LabelToggleViewModel(pattern.Name, OnLabelToggled))
      .ToList();

    LineLabelsMenu = BuildLineLabelsMenu();

    GenerationProgress = new GenerationProgressViewModel(SynchronizationContext.Current);
    Palette = new PaletteViewModel(openSystem, () => Grouping);
    Palette.Reload(level);
    Details = new PlanItemDetailsViewModel(openSystem, Activity);
    PlanChanges = StartPlanChanges();

    level.PropertyChanged += OnShownLevelPropertyChanged;
    Tabs = StartTabs();
    RebuildBreadcrumbs();
    openSystem.Changed += OnOpenSystemChanged;
    openSystem.NotesChanged += OnNotesChanged;
  }

  // The world level, hidden until the architect goes to it.
  private WorldLevelViewModel MakeWorldLevel()
  {
    WorldLevelViewModel made = new WorldLevelViewModel(OpenSystem, dialogs, GoToSystemLevel, Activity, ShowOptions);
    made.IsShown = false;
    made.TurnOffDiffsOnly = TurnOffDiffsOnly;
    made.TurnOnShowRemoved = TurnOnShowRemoved;
    made.OpenElsewhere = OpenElsewhere;
    return made;
  }

  // The system level, which the map starts on.
  private SystemLevelViewModel MakeSystemLevel()
  {
    SystemLevelViewModel made = new SystemLevelViewModel(OpenSystem, dialogs, OpenComponent, Activity, ShowOptions);
    made.TurnOffDiffsOnly = TurnOffDiffsOnly;
    made.TurnOnShowRemoved = TurnOnShowRemoved;
    made.OpenElsewhere = OpenElsewhere;
    return made;
  }

  // The line labels menu: hide all and show all, then a toggle per kind of label.
  private IReadOnlyList<ILineLabelsEntry> BuildLineLabelsMenu()
  {
    ILineLabelsEntry[] labelActions =
    {
      new LineLabelsActionViewModel(WindowText.HideAllLineLabels, HideAllLabelsCommand),
      new LineLabelsActionViewModel(WindowText.ShowAllLineLabels, ShowAllLabelsCommand),
    };
    return labelActions.Concat(LabelToggles).ToList();
  }

  // The plan's change list panel, with its comments, loaded.
  private PlanChangesViewModel StartPlanChanges()
  {
    PlanCommentsViewModel comments = new PlanCommentsViewModel(OpenSystem, Activity, ShowThread, () => Grouping);
    PlanChangesViewModel planChanges = new PlanChangesViewModel(OpenSystem, dialogs, Activity, JumpTo, comments, changeListModes);
    planChanges.Reload();
    return planChanges;
  }

  // The window's first tab, its history starting on the level shown, with its events hooked up.
  private MapTabsViewModel StartTabs()
  {
    NavigationHistory firstHistory = new NavigationHistory();
    firstHistory.Visit(level);
    MapTabViewModel firstTab = new MapTabViewModel(firstHistory);
    MapTabsViewModel tabs = new MapTabsViewModel(firstTab);
    tabs.PropertyChanging += OnTabsPropertyChanging;
    tabs.PropertyChanged += OnTabsPropertyChanged;
    return tabs;
  }

  /// <summary>
  /// The system shown.
  /// </summary>
  public IOpenSystem OpenSystem { get; }

  /// <summary>
  /// The window's tabs on this map. The map shows the active tab's place, and Back and Forward move
  /// through its history.
  /// </summary>
  public MapTabsViewModel Tabs { get; }

  /// <summary>
  /// Opens places in this map's tabs: in place, in a new tab, or in the tab already showing them.
  /// </summary>
  public MapNavigator Navigator { get; }

  // Where the tab shown has been.
  private NavigationHistory History => Tabs.Active.History;

  /// <summary>
  /// Runs the map's slow work and says when the map is busy, for every level.
  /// </summary>
  public MapActivity Activity { get; }

  /// <summary>
  /// What the loading screen shows while code generates.
  /// </summary>
  public GenerationProgressViewModel GenerationProgress { get; }

  /// <summary>
  /// The kinds of item the level shown can hold, offered while a plan is open.
  /// </summary>
  public PaletteViewModel Palette { get; }

  /// <summary>
  /// The fields of a palette draft, or of the code item or package selected under a plan.
  /// </summary>
  public PlanItemDetailsViewModel Details { get; }

  /// <summary>
  /// The open plan's change list.
  /// </summary>
  public PlanChangesViewModel PlanChanges { get; }

  /// <summary>
  /// The View → Line Labels entries: one per integration pattern, all shown at first. Screen state:
  /// never saved.
  /// </summary>
  public IReadOnlyList<LabelToggleViewModel> LabelToggles { get; }

  /// <summary>
  /// The View → Line Labels submenu: Hide All and Show All, then <see cref="LabelToggles"/>.
  /// </summary>
  public IReadOnlyList<ILineLabelsEntry> LineLabelsMenu { get; }

  /// <summary>
  /// The names of the patterns whose lines are drawn without their label. A new collection after
  /// each change, so the map redraws.
  /// </summary>
  public IReadOnlyCollection<string> HiddenLabelPatterns
  {
    get => hiddenLabelPatterns;
    private set => SetProperty(ref hiddenLabelPatterns, value);
  }

  /// <summary>
  /// The path above the map: World, then the system unless the world view is shown, then the
  /// component shown, if any. The last one is the level shown.
  /// </summary>
  public ObservableCollection<BreadcrumbViewModel> Breadcrumbs { get; } = new ObservableCollection<BreadcrumbViewModel>();

  /// <summary>
  /// Shows a thread clicked in the comments list: goes to the level where its marker draws, then
  /// opens it alone there and selects what it's on.
  /// </summary>
  public void ShowThread(ListedThreadDto listed) => ShowThread(listed, OpenWay.InPlace);

  /// <summary>
  /// Shows a thread clicked in the comments list the way given: goes to the level where its
  /// marker draws, then opens it alone there and selects what it's on. In a tab opened behind, that
  /// waits until the tab shows. A region is only drawn with regions shown, so they're turned on for a
  /// thread on one, or inside one.
  /// </summary>
  public void ShowThread(ListedThreadDto listed, OpenWay way)
  {
    if (NeedsRegions(listed))
    {
      IsShowingRegions = true;
    }

    MapPlace place = PlaceOfView(listed.ShowsIn);
    Navigator.Open(place, way, shown => shown.Reveal(listed));
  }

  /// <summary>
  /// Shows a component's level. A component opened before shows the same level again, so its
  /// boxes stay where they were.
  /// </summary>
  public void OpenComponent(ItemId componentId)
  {
    Level = ComponentLevelFor(componentId);
  }

  /// <summary>
  /// Shows a code level: the inside of a build unit, a package or a code node. A scope opened
  /// before shows the same level again, so its boxes stay where they were. A component's box (the
  /// context around outside build units) opens that component's level instead.
  /// </summary>
  public void OpenCode(CodeScopeRef scope)
  {
    MapPlace place = MapPlace.ForCode(scope);
    Level = LevelFor(place);
  }

  /// <summary>
  /// Shows a member's method flow. A member opened before shows the same level again, so its
  /// boxes stay where they were.
  /// </summary>
  public void OpenFlowLevel(CodeBoxRef member)
  {
    bool isNew = !flowLevels.ContainsKey(member);
    MethodFlowLevelViewModel flowLevel = FlowLevelFor(member);
    Level = flowLevel;

    // A new level starts reading at once; a read that already failed says why now.
    if (isNew && flowLevel.GoneReason is string reason)
    {
      _ = dialogs.ShowError(reason);
    }
  }

  /// <summary>
  /// Shows a place in the tab shown, as opening it from the map does.
  /// </summary>
  public void Show(MapPlace place)
  {
    switch (place.Kind)
    {
      case MapPlaceKind.World:
        GoToWorld();
        return;
      case MapPlaceKind.Component:
        OpenComponent(place.ComponentId!);
        return;
      case MapPlaceKind.Code:
      case MapPlaceKind.Region:
        CodeScopeRef scope = place.Scope!.Value;
        OpenCode(scope);
        return;
      case MapPlaceKind.Flow:
        CodeBoxRef member = place.Member!.Value;
        OpenFlowLevel(member);
        return;
      default:
        GoToSystemLevel();
        return;
    }
  }

  /// <summary>
  /// Opens a place in a new tab right after the one shown. The new tab starts from a copy of the
  /// shown tab's history, so Back in it comes back here; on the place shown here it starts as
  /// this place was left. A member whose flow can't show opens no tab, and says why.
  /// </summary>
  /// <param name="place">The place the new tab shows.</param>
  /// <param name="isInFront">Whether the new tab shows at once, or waits behind until clicked.</param>
  /// <param name="arrival">What to do on the place once the new tab shows, such as select a box.</param>
  public void OpenTab(MapPlace place, bool isInFront, Action<MapLevelViewModel>? arrival)
  {
    bool isNewFlow = place.Member is CodeBoxRef member && !flowLevels.ContainsKey(member);
    MapLevelViewModel opened = LevelFor(place);
    if (isNewFlow && opened is MethodFlowLevelViewModel { GoneReason: string reason })
    {
      _ = dialogs.ShowError(reason);
      return;
    }

    LeaveShownPlace();
    NavigationHistory history = Tabs.Active.CopyHistory();
    OpenTabOn(opened, history, isInFront, arrival);
    if (!isInFront)
    {
      HiddenLevelFor(place);
    }
  }

  // Opens a tab on a level right after the one shown, starting from the history given and named
  // after the level. It shows at once only when in front.
  private void OpenTabOn(
    MapLevelViewModel level,
    NavigationHistory history,
    bool isInFront,
    Action<MapLevelViewModel>? arrival)
  {
    MapTabViewModel tab = Tabs.OpenTab(level, history, false);
    tab.PendingArrival = arrival;
    string tabName = NameOf(level);
    tab.NameCurrent(tabName);
    if (isInFront)
    {
      ShowTab(tab);
    }
  }

  /// <summary>
  /// Starts this map, made for a new window, on a place opened from another window's map: one tab
  /// whose history is a copy of the other map's tab shown, each place on this map's own level for
  /// it.
  /// </summary>
  /// <param name="source">The map of the window it was opened from.</param>
  /// <param name="place">The place the tab shows.</param>
  /// <param name="arrival">What to do on the place once it shows, such as select a box.</param>
  public void StartFrom(SystemMapViewModel source, MapPlace place, Action<MapLevelViewModel>? arrival)
  {
    source.LeaveShownPlace();
    MapTabViewModel first = Tabs.Active;
    NavigationHistory history = source.History.CopyFor(level => LevelHereFor(source, level));
    MapLevelViewModel opened = HiddenLevelFor(place);
    MapTabViewModel tab = Tabs.OpenTab(opened, history, false);
    tab.PendingArrival = arrival;
    ShowTab(tab);
    Tabs.Close(first);
    NameTabs();
  }

  /// <summary>
  /// A copy of this window's View choices and how each level it kept looks, for a new window.
  /// </summary>
  public MapViewState ViewStateCopy()
  {
    List<(MapPlace Place, LevelViewState State)> levels = KeptLevels()
      .Select(keptLevel => (PlaceOf(keptLevel), keptLevel.ViewStateCopy()))
      .ToList();

    List<string> hiddenLabelPatterns = HiddenLabelPatterns.ToList();

    return new MapViewState(
      ShowsPlatformLibraries,
      ShowsExternalPackages,
      ShowsOtherBuildUnits,
      IsShowingRegions,
      IsDiffsOnly,
      IsPrimarilyNodes,
      IsShowingRemoved,
      LayoutOrientation,
      hiddenLabelPatterns,
      Grouping,
      levels,
      PlanChanges.Width,
      PlanChanges.IsCollapsed,
      PlanChanges.IsHidden,
      PlanChanges.ViewMode);
  }

  /// <summary>
  /// Makes this window's map look as another window's did: its View choices, then each level it
  /// kept, made here if need be. From then on, each changes on its own.
  /// </summary>
  public void ApplyViewState(MapViewState state)
  {
    Grouping = state.Grouping;
    ShowsPlatformLibraries = state.ShowsPlatformLibraries;
    ShowsExternalPackages = state.ShowsExternalPackages;
    ShowsOtherBuildUnits = state.ShowsOtherBuildUnits;
    IsShowingRegions = state.IsShowingRegions;
    IsDiffsOnly = state.IsDiffsOnly;
    IsPrimarilyNodes = state.IsPrimarilyNodes;
    IsShowingRemoved = state.IsShowingRemoved;
    LayoutOrientation = state.LayoutOrientation;

    foreach (LabelToggleViewModel toggle in LabelToggles)
    {
      toggle.IsShown = !state.HiddenLabelPatterns.Contains(toggle.Name);
    }

    OnLabelToggled();

    PlanChanges.Width = state.PlanChangesWidth;
    PlanChanges.IsCollapsed = state.IsPlanChangesCollapsed;
    PlanChanges.IsHidden = state.IsPlanChangesHidden;
    PlanChanges.ViewMode = state.ChangeListViewMode;

    foreach ((MapPlace place, LevelViewState levelState) in state.Levels)
    {
      HiddenLevelFor(place).ApplyViewState(levelState);
    }
  }

  /// <summary>
  /// Takes in a tab dragged from another window's map, at a drop spot, and shows it: a tab with a
  /// copy of its history, each place on this map's own level for it.
  /// </summary>
  /// <param name="source">The map of the window it's dragged from.</param>
  /// <param name="tab">The tab dragged.</param>
  /// <param name="dropIndex">Where on this bar: 0 is before the first tab.</param>
  public void TakeIn(SystemMapViewModel source, MapTabViewModel tab, int dropIndex)
  {
    if (tab == source.Tabs.Active)
    {
      source.LeaveShownPlace();
    }

    NavigationHistory history = tab.History.CopyFor(level => LevelHereFor(source, level));
    MapTabViewModel moved = new MapTabViewModel(history);
    Tabs.Insert(moved, dropIndex);
    NameTabs();
  }

  // A level, made if need be, that waits like any hidden level until its tab shows.
  private MapLevelViewModel HiddenLevelFor(MapPlace place)
  {
    MapLevelViewModel made = LevelFor(place);
    if (made != Level)
    {
      made.IsShown = false;
    }

    return made;
  }

  // This map's hidden level for the place another map's level shows.
  private MapLevelViewModel LevelHereFor(SystemMapViewModel source, MapLevelViewModel sourceLevel)
  {
    MapPlace place = source.PlaceOf(sourceLevel);

    return HiddenLevelFor(place);
  }

  // A level's open in a new tab or a new window.
  private void OpenElsewhere(MapPlace place, OpenWay way) => Navigator.Open(place, way);

  /// <summary>
  /// The level this map shows a place on, made the first time it's asked for and kept from then
  /// on. It doesn't change the level shown. A code scope of a component's box is that component's
  /// level, and a region is the system's level while regions don't show.
  /// </summary>
  public MapLevelViewModel LevelFor(MapPlace place)
  {
    switch (place.Kind)
    {
      case MapPlaceKind.World:
        return worldLevel;
      case MapPlaceKind.Component:
        return ComponentLevelFor(place.ComponentId!);
      case MapPlaceKind.Code:
      case MapPlaceKind.Region:
        CodeScopeRef scope = place.Scope!.Value;
        return CodeLevelFor(scope);
      case MapPlaceKind.Flow:
        CodeBoxRef member = place.Member!.Value;
        return FlowLevelFor(member);
      default:
        return systemLevel;
    }
  }

  /// <summary>
  /// The place a level of this map shows.
  /// </summary>
  public MapPlace PlaceOf(MapLevelViewModel level)
  {
    switch (level)
    {
      case WorldLevelViewModel:
        return MapPlace.World;
      case ComponentLevelViewModel componentLevel:
        return MapPlace.ForComponent(componentLevel.ComponentId);
      case CodeLevelViewModel codeLevel:
        return MapPlace.ForCode(codeLevel.Scope);
      case MethodFlowLevelViewModel flowLevel:
        return MapPlace.ForFlow(flowLevel.Member);
      default:
        return MapPlace.SystemLevel;
    }
  }

  private ComponentLevelViewModel ComponentLevelFor(ItemId componentId)
  {
    if (componentLevels.TryGetValue(componentId, out ComponentLevelViewModel? componentLevel))
    {
      return componentLevel;
    }

    componentLevel = new ComponentLevelViewModel(OpenSystem, componentId, dialogs, GenerateCode, OpenCode, ShowOptions, openInEditor, Activity);
    componentLevel.IsDiffsOnly = IsDiffsOnly;
    componentLevel.IsPrimarilyNodes = IsPrimarilyNodes;
    componentLevel.IsShowingRemoved = IsShowingRemoved;
    componentLevel.CutNode = CutNode;
    componentLevel.TurnOffDiffsOnly = TurnOffDiffsOnly;
    componentLevel.TurnOnShowRemoved = TurnOnShowRemoved;
    componentLevel.OpenElsewhere = OpenElsewhere;
    componentLevels[componentId] = componentLevel;
    return componentLevel;
  }

  private MapLevelViewModel CodeLevelFor(CodeScopeRef scope)
  {
    if (scope.Box?.Owner.ComponentId is ItemId componentId)
    {
      return ComponentLevelFor(componentId);
    }

    ItemId? regionId = scope.Box?.Owner.RegionId;
    if (regionId is not null && !IsShowingRegions)
    {
      return systemLevel;
    }

    if (codeLevels.TryGetValue(scope, out CodeLevelViewModel? codeLevel))
    {
      return codeLevel;
    }

    codeLevel = regionId is null
      ? new CodeLevelViewModel(OpenSystem, scope, dialogs, OpenCode, GenerateCode, ShowOptions, openInEditor, Activity, OpenFlowLevel, moveMenu)
      : new RegionLevelViewModel(OpenSystem, regionId, dialogs, OpenCode, GenerateCode, ShowOptions, openInEditor, Activity, OpenFlowLevel, moveMenu);
    codeLevel.PropertyChanged += OnCodeLevelPropertyChanged;
    codeLevel.IsDiffsOnly = IsDiffsOnly;
    codeLevel.IsPrimarilyNodes = IsPrimarilyNodes;
    codeLevel.IsShowingRemoved = IsShowingRemoved;
    codeLevel.CutNode = CutNode;
    codeLevel.TurnOffDiffsOnly = TurnOffDiffsOnly;
    codeLevel.TurnOnShowRemoved = TurnOnShowRemoved;
    codeLevel.OpenElsewhere = OpenElsewhere;
    codeLevels[scope] = codeLevel;
    return codeLevel;
  }

  private MethodFlowLevelViewModel FlowLevelFor(CodeBoxRef member)
  {
    if (flowLevels.TryGetValue(member, out MethodFlowLevelViewModel? flowLevel))
    {
      return flowLevel;
    }

    flowLevel = new MethodFlowLevelViewModel(OpenSystem, member, dialogs, ShowOptions, openInEditor, Activity, OpenCode);
    flowLevel.PropertyChanged += OnFlowLevelPropertyChanged;
    flowLevel.IsDiffsOnly = IsDiffsOnly;
    flowLevel.IsPrimarilyNodes = IsPrimarilyNodes;
    flowLevel.IsShowingRemoved = IsShowingRemoved;
    flowLevel.CutNode = CutNode;
    flowLevel.TurnOffDiffsOnly = TurnOffDiffsOnly;
    flowLevel.TurnOnShowRemoved = TurnOnShowRemoved;
    flowLevel.OpenElsewhere = OpenElsewhere;
    flowLevels[member] = flowLevel;
    return flowLevel;
  }

  /// <summary>
  /// Stops the map and every level it kept from following the open system, for a system being
  /// closed.
  /// </summary>
  public void Close()
  {
    LetGoOfCodeCut();
    OpenSystem.Changed -= OnOpenSystemChanged;
    OpenSystem.NotesChanged -= OnNotesChanged;
    foreach (MapLevelViewModel keptLevel in KeptLevels())
    {
      keptLevel.Close();
    }
  }

  /// <summary>
  /// View → Diffs → Show Only Diffs: turns it on, or off, on every level kept. Screen state, never
  /// saved.
  /// </summary>
  public void ToggleDiffsOnly() => IsDiffsOnly = !IsDiffsOnly;

  /// <summary>
  /// View → Diffs → Primarily Nodes: turns it on, or off, on every level kept. It stays as it is
  /// when the plan closes. Screen state, never saved.
  /// </summary>
  public void TogglePrimarilyNodes() => IsPrimarilyNodes = !IsPrimarilyNodes;

  /// <summary>
  /// View → Diffs → Show Removed: turns it on, or off, on every level kept. It starts on and stays
  /// as it is when the plan closes. Screen state, never saved.
  /// </summary>
  public void ToggleShowRemoved() => IsShowingRemoved = !IsShowingRemoved;

  /// <summary>
  /// Turns Diffs Only off on every level kept, such as when the plan closes.
  /// </summary>
  public void TurnOffDiffsOnly() => IsDiffsOnly = false;

  /// <summary>
  /// Turns Show Removed back on for every level kept, as Show All Hidden does while it's off.
  /// </summary>
  public void TurnOnShowRemoved() => IsShowingRemoved = true;

  /// <summary>
  /// Generates (or refreshes) these build units' code, showing the map as busy until it's done.
  /// Afterwards, says why any of them couldn't be read, in one message.
  /// </summary>
  public async Task GenerateCode(IReadOnlyList<BuildUnitRef> buildUnits)
  {
    bool isDone = await RunGeneration(() => OpenSystem.GenerateCode(buildUnits, GenerationProgress));
    if (!isDone)
    {
      return;
    }

    await ShowCodeProblems(buildUnits);
  }

  // Refresh All: generates (or refreshes) every build unit that has a language adapter and a code
  // path, showing the map as busy until it's done, then says why any couldn't be read.
  [RelayCommand(CanExecute = nameof(CanEdit))]
  private async Task RefreshAllCode()
  {
    bool isDone = await RunGeneration(() => OpenSystem.RefreshAllCode(GenerationProgress));
    if (!isDone)
    {
      return;
    }

    List<BuildUnitRef> all = OpenSystem.Current.Components
      .SelectMany(component => component.BuildUnits)
      .Select(buildUnit => new BuildUnitRef(buildUnit.ComponentId, buildUnit.Id))
      .ToList();

    await ShowCodeProblems(all);
  }

  // Runs a generation with the map busy and its progress on the loading screen. Returns whether it
  // finished; a rule it broke is shown.
  private async Task<bool> RunGeneration(Func<Task> generate)
  {
    GenerationProgress.Clear();
    IsGenerating = true;
    try
    {
      await generate();
      return true;
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
      return false;
    }
    finally
    {
      IsGenerating = false;
      GenerationProgress.Clear();
    }
  }

  /// <summary>
  /// Whether the system can only be looked at: another app holds its edit lock.
  /// </summary>
  public bool IsReadOnly => !OpenSystem.CanEdit;

  /// <summary>
  /// Whether to say this machine has no code artifacts for the system yet: it keeps them on this
  /// machine only, has build units, and none has code read here.
  /// </summary>
  public bool ShowsNoCodeArtifactsHint
  {
    get
    {
      SystemDto system = OpenSystem.Current;
      bool isMachineOnly = system.CodeArtifacts == CodeArtifactsStorage.Machine;
      bool hasBuildUnits = system.Components.Any(component => component.BuildUnits.Count > 0);
      return isMachineOnly && hasBuildUnits && system.HasNoCodeArtifacts;
    }
  }

  /// <summary>
  /// Whether the no code artifacts hint offers Refresh All Code: not while the system is read only.
  /// </summary>
  public bool IsNoCodeArtifactsRefreshShown => ShowsNoCodeArtifactsHint && !IsReadOnly;

  /// <summary>
  /// The status bar text: when the code was last read.
  /// </summary>
  public string StatusText
  {
    get
    {
      DateTimeOffset? lastRefreshedAt = OpenSystem.Current.LastRefreshedAt;
      if (lastRefreshedAt is null)
      {
        return MapText.NeverRefreshed;
      }

      DateTimeOffset localTime = lastRefreshedAt.Value.ToLocalTime();
      return string.Format(CultureInfo.CurrentCulture, MapText.LastRefreshedFormat, localTime);
    }
  }

  /// <summary>
  /// The status bar text for the code location in use.
  /// </summary>
  public string CodeLocationText
  {
    get
    {
      string? codeLocation = OpenSystem.CodeLocation;
      if (codeLocation is null)
      {
        return MapText.NoCodeLocation;
      }

      return string.Format(CultureInfo.CurrentCulture, MapText.CodeLocationFormat, codeLocation);
    }
  }

  /// <summary>
  /// Goes back to the place shown before this one, with what was selected and the view of that
  /// visit.
  /// </summary>
  [RelayCommand(CanExecute = nameof(CanGoBack))]
  private void GoBack() => MoveThroughHistory(History.Back);

  [RelayCommand(CanExecute = nameof(CanGoBack))]
  private void GoBackIn(OpenWay way) => OpenFromHistory(history => history.Back(), way);

  private bool CanGoBack() => History.CanGoBack && !Activity.IsBusy;

  /// <summary>
  /// Goes forward again to the place the architect went back from.
  /// </summary>
  [RelayCommand(CanExecute = nameof(CanGoForward))]
  private void GoForward() => MoveThroughHistory(History.Forward);

  [RelayCommand(CanExecute = nameof(CanGoForward))]
  private void GoForwardIn(OpenWay way) => OpenFromHistory(history => history.Forward(), way);

  private bool CanGoForward() => History.CanGoForward && !Activity.IsBusy;

  /// <summary>
  /// The places before the current one, newest first, for the list beside Back.
  /// </summary>
  public IReadOnlyList<HistoryPlace> BackPlaces => History.BackPlaces;

  /// <summary>
  /// Goes back to a place picked from the list beside Back, as Back does.
  /// </summary>
  [RelayCommand(CanExecute = nameof(CanGoBackTo))]
  private void GoBackTo(HistoryPlace? place)
  {
    if (place is null)
    {
      return;
    }

    MoveThroughHistory(() => History.BackTo(place));
  }

  private bool CanGoBackTo(HistoryPlace? place) => !Activity.IsBusy;

  // Keeps how the architect left the place shown: what's selected and the view.
  private void LeaveShownPlace() => LeaveLevel(History, Level);

  private static void LeaveLevel(NavigationHistory history, MapLevelViewModel left)
  {
    string? selectedKey = left.Selection.SingleBox?.Key;
    history.Leave(selectedKey, left.View);
  }

  // Opens where a Back or Forward move lands in a new tab, which starts from a copy of this tab's
  // history moved there, as a web browser does; this tab stays where it is. It never switches to
  // a tab already showing the place. A new window gets just the place, as the map opens it.
  private void OpenFromHistory(Func<NavigationHistory, HistoryPlace?> move, OpenWay way)
  {
    LeaveShownPlace();
    NavigationHistory copy = Tabs.Active.CopyHistory();
    if (move(copy) is not HistoryPlace place || place.Level.IsClosed)
    {
      return;
    }

    if (way == OpenWay.NewWindow)
    {
      MapPlace newWindowPlace = PlaceOf(place.Level);
      Navigator.OpenNewWindow?.Invoke(newWindowPlace, null);
      return;
    }

    if (way == OpenWay.InPlace)
    {
      return;
    }

    bool isInFront = way == OpenWay.NewTabInFront;
    OpenTabOn(place.Level, copy, isInFront, null);
  }

  // Keeps how the architect left the current place, then moves and shows where the move lands.
  // A place whose level is already closed is refused before it shows. Any other shows, and stays
  // pending until its level loads or reports it's gone (D7).
  private void MoveThroughHistory(Func<HistoryPlace?> move)
  {
    LeaveShownPlace();
    HistoryPlace from = History.Current!;
    if (move() is not HistoryPlace place)
    {
      return;
    }

    if (place.Level.IsClosed)
    {
      ForgetGonePlace(place, from);
      return;
    }

    pendingArrival = new PendingArrival(place, from);
    ShowPlace(place);
  }

  // The level just shown by Back, Forward or the list turned out to be gone: close it, show the
  // place the architect came from as they left it, and say so. False for any other level.
  private bool ReturnIfArriving(MapLevelViewModel level)
  {
    if (pendingArrival is not PendingArrival arrival || arrival.Place.Level != level)
    {
      return false;
    }

    pendingArrival = null;
    CloseLevelQuietly(arrival.Place.Level);
    History.ReturnTo(arrival.From);
    ShowPlace(arrival.From);
    ForgetGonePlace(arrival.Place, arrival.From);
    return true;
  }

  // The architect stays at the place they came from; the gone place is dropped, so Back and
  // Forward move past it (OQ38).
  private void ForgetGonePlace(HistoryPlace gone, HistoryPlace from)
  {
    History.ReturnTo(from);
    History.Drop(gone);
    NotifyHistoryChanged();
    _ = dialogs.ShowError(MapText.PlaceGone);
  }


  // Shows a place from the history as the architect left it: its level, what was selected, and
  // how far it was zoomed and panned.
  private void ShowPlace(HistoryPlace? place)
  {
    if (place is null)
    {
      return;
    }

    isMovingThroughHistory = true;
    try
    {
      Level = place.Level;
    }
    finally
    {
      isMovingThroughHistory = false;
    }

    // The level may have found out it's gone as it showed, and the map already came back.
    if (Level != place.Level)
    {
      return;
    }

    RestoreSelection(place.SelectedKey);
    if (place.View is MapViewSpot view)
    {
      Level.RestoreView(view);
    }

    NotifyHistoryChanged();
  }

  private void RestoreSelection(string? selectedKey)
  {
    if (selectedKey is null)
    {
      Level.Selection.Clear();
      return;
    }

    Level.Select(selectedKey);
  }

  /// <summary>
  /// Shows a tab: the place shown now is left with what's selected and the view, then the tab's
  /// place shows as it was left there, and Back and Forward move through the tab's history.
  /// </summary>
  public void ShowTab(MapTabViewModel tab)
  {
    Tabs.Activate(tab);
  }

  // The tab shown is about to change, whether clicked or because the one shown closed: the place
  // shown now is left with what's selected and the view.
  private void OnTabsPropertyChanging(object? sender, PropertyChangingEventArgs args)
  {
    if (args.PropertyName != nameof(MapTabsViewModel.Active))
    {
      return;
    }

    LeaveShownPlace();
    pendingArrival = null;
  }

  // Another tab shows: its place as it was left there, then anything waiting to happen there.
  private void OnTabsPropertyChanged(object? sender, PropertyChangedEventArgs args)
  {
    if (args.PropertyName != nameof(MapTabsViewModel.Active))
    {
      return;
    }

    MapTabViewModel tab = Tabs.Active;
    ShowPlace(tab.Current);
    RebuildBreadcrumbs();
    NotifyHistoryChanged();
    if (tab.PendingArrival is Action<MapLevelViewModel> arrival)
    {
      tab.PendingArrival = null;
      arrival(Level);
    }
  }

  private void NotifyHistoryChanged()
  {
    GoBackCommand.NotifyCanExecuteChanged();
    GoForwardCommand.NotifyCanExecuteChanged();
    GoBackToCommand.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(BackPlaces));
  }

  // The place that shows this view: the world, the system, a component, a member's flow, or the
  // code level of a build unit, package, package group or code node.
  private static MapPlace PlaceOfView(ThreadViewRef view)
  {
    if (view.Scope is not PlanItemRef scope)
    {
      return MapPlace.World;
    }

    switch (scope.Kind)
    {
      case ItemKind.System:
        return MapPlace.SystemLevel;
      case ItemKind.Component:
        return MapPlace.ForComponent(scope.Id!);
      case ItemKind.Region:
        return MapPlace.ForRegion(scope.Id!);
      case ItemKind.Member when scope.Box is CodeBoxRef member:
        return MapPlace.ForFlow(member);
    }

    CodeBoxRef box = scope.Box ?? OwnerBoxOf(scope);
    CodeScopeRef boxScope = CodeScopeRef.ForBox(box);
    return MapPlace.ForCode(boxScope);
  }

  // The box of a build unit or package group, which a plan names by ID rather than by box.
  private static CodeBoxRef OwnerBoxOf(PlanItemRef item)
  {
    CodeOwnerRef owner = item.Kind == ItemKind.PackageGroup
      ? CodeOwnerRef.ForPackageGroup(item.Id!)
      : CodeOwnerRef.ForBuildUnit(item.ComponentId!, item.Id!);
    return CodeBoxRef.ForOwner(owner);
  }

  [RelayCommand]
  private void GoToWorld()
  {
    Level = worldLevel;
  }

  [RelayCommand]
  private void GoToSystemLevel()
  {
    Level = systemLevel;
  }

  /// <summary>
  /// Shows the level an item View → Find turned up is a box on, then selects it and centers the
  /// view on it.
  /// </summary>
  public void JumpTo(FoundItemDto item) => JumpTo(item, OpenWay.InPlace);

  /// <summary>
  /// Shows the level an item View → Find turned up is a box on, the way given, then selects it and
  /// centers the view on it.
  /// </summary>
  public void JumpTo(FoundItemDto item, OpenWay way)
  {
    string key = item.Box is CodeBoxRef box ? MapBoxViewModel.KeyOf(box) : item.ItemId!.Value;
    GoTo(item.Level, key, way);
  }

  /// <summary>
  /// Shows a level the way given, then selects the box with <paramref name="boxKey"/> on it and
  /// centers the view on it. In a tab opened behind, that waits until the tab shows.
  /// </summary>
  /// <param name="level">A component's or a box's level, or null for the system's level.</param>
  /// <param name="boxKey">The box's key on that level.</param>
  /// <param name="way">Where the level opens.</param>
  public void GoTo(CodeScopeRef? level, string boxKey, OpenWay way)
  {
    MapPlace place = PlaceOfLevel(level);
    Navigator.Open(place, way, shown => shown.SelectAndCenter(boxKey));
  }

  // The level a scope names, or the system's level for none.
  private static MapPlace PlaceOfLevel(CodeScopeRef? level)
  {
    if (level is not CodeScopeRef scope)
    {
      return MapPlace.SystemLevel;
    }

    if (scope.ComponentId is ItemId componentId)
    {
      return MapPlace.ForComponent(componentId);
    }

    if (scope.Box is null)
    {
      return scope.IsWorld ? MapPlace.World : MapPlace.SystemLevel;
    }

    return MapPlace.ForCode(scope);
  }

  private static bool NeedsRegions(ListedThreadDto listed)
  {
    IEnumerable<PlanItemRef?> items = listed.Thread.Place.Targets
      .SelectMany(target => new[] { target.Item, target.Line?.From, target.Line?.To })
      .Append(listed.ShowsIn.Scope);

    return items.Any(item => item?.Kind == ItemKind.Region);
  }

  // Goes to a change list entry's item; a link's entry goes to its source, and the system and
  // external systems are on the world level. A region is only drawn with regions shown, so they're turned
  // on for one.
  private void JumpTo(PlanChangeDto change, OpenWay way)
  {
    if (change.Box is CodeBoxRef box)
    {
      if (box.Owner.RegionId is not null)
      {
        IsShowingRegions = true;
      }

      CodeScopeRef? level = box.Owner.ExternalSystemId is null ? change.Level : CodeScopeRef.ForWorld();
      GoTo(level, PlanItemRefs.KeyOnLevel(box), way);
      return;
    }

    (ItemKind kind, ItemId id) = change.Item.Link is IntegrationRef link
      ? (link.Source.Kind, link.Source.Id!)
      : (change.Item.Kind, change.Item.Id!);
    if (kind is ItemKind.System or ItemKind.ExternalSystem)
    {
      Navigator.Open(MapPlace.World, way, shown => shown.SelectAndCenter(id.Value));
      return;
    }

    GoTo(change.Level, id.Value, way);
  }

  [RelayCommand(CanExecute = nameof(CanEdit))]
  private async Task SetCodeLocation()
  {
    CodeLocationDialogViewModel dialog = new CodeLocationDialogViewModel(OpenSystem, dialogs);
    bool isConfirmed = await dialogs.ShowDialog(dialog);
    if (!isConfirmed)
    {
      return;
    }

    try
    {
      await ApplyCodeLocation(dialog);
    }
    catch (Exception exception) when (exception is DomainRuleException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
    }
  }

  [RelayCommand(CanExecute = nameof(CanEdit))]
  private async Task EditSystemDetails()
  {
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(OpenSystem, dialogs);
    dialog.Activity = Activity;
    await dialogs.ShowDialog(dialog);
  }

  private async Task ApplyCodeLocation(CodeLocationDialogViewModel dialog)
  {
    string? newCodePath = dialog.NewCodePath;
    if (newCodePath is null)
    {
      CodeLocationSource usedSource = dialog.IsUsingShared ? CodeLocationSource.Shared : CodeLocationSource.Machine;
      await OpenSystem.PickCodeLocationSource(usedSource);
      return;
    }

    if (dialog.IsShared)
    {
      await OpenSystem.SetSharedCodeLocation(newCodePath);
      return;
    }

    await OpenSystem.SetMachineCodeLocation(newCodePath);
  }

  partial void OnLevelChanging(MapLevelViewModel? oldValue, MapLevelViewModel newValue)
  {
    if (oldValue is null)
    {
      return;
    }

    if (!isMovingThroughHistory)
    {
      LeaveLevel(History, oldValue);
    }

    oldValue.PropertyChanged -= OnShownLevelPropertyChanged;
    oldValue.IsShown = false;
  }

  partial void OnLevelChanged(MapLevelViewModel value)
  {
    if (!isMovingThroughHistory)
    {
      pendingArrival = null;
      History.Visit(value);
      NotifyHistoryChanged();
    }

    RebuildBreadcrumbs();
    Palette.Reload(value);
    SelectInDetails(value.Selection.SingleBox);
    value.PropertyChanged += OnShownLevelPropertyChanged;

    // Last, since showing may reload the level at once and find it's gone, moving the map on.
    value.IsShown = true;
  }

  // A palette entry dropped on the level shown starts a draft in the details panel, unless the
  // level took it in whole. Not while a map action runs.
  [RelayCommand(CanExecute = nameof(CanTakeDrop))]
  private void DropFromPalette(PaletteDrop drop)
  {
    PlanDraftPlace place = Level.DropFromPalette(drop.Item, drop.Spot, drop.Into, drop.OnLine);
    if (!place.NeedsNoDraft)
    {
      Details.StartDraft(drop.Item, place);
    }
  }

  private bool CanTakeDrop(PaletteDrop drop) => !Activity.IsBusy;

  private void OnShownLevelPropertyChanged(object? sender, PropertyChangedEventArgs args)
  {
    MapBoxViewModel? box = Level.Selection.SingleBox;
    if (args.PropertyName == nameof(MapLevelViewModel.Selection) && !ReferenceEquals(box, detailsBox))
    {
      SelectInDetails(box);
    }
  }

  // The details panel starts again only when the one selected box changes, so a reload or a busy
  // map doesn't throw away what's being typed there.
  private void SelectInDetails(MapBoxViewModel? box)
  {
    detailsBox = box;
    Details.Select(box);
  }

  // Showing platform libraries or external packages is screen state: every level showing code
  // reloads with it.
  partial void OnShowsPlatformLibrariesChanged(bool value) => RefreshCodeShowingLevels();

  partial void OnShowsExternalPackagesChanged(bool value) => RefreshCodeShowingLevels();

  partial void OnShowsOtherBuildUnitsChanged(bool value) => RefreshCodeShowingLevels();

  // Every level can show regions; one that isn't shown reloads when it next is. With them off, the tabs
  // of opened regions move up.
  partial void OnIsShowingRegionsChanged(bool value)
  {
    if (!value)
    {
      CloseRegionLevels(regionId => true);
      MoveTabsOffGonePlaces();
      RebuildBreadcrumbs();
    }

    foreach (MapLevelViewModel keptLevel in KeptLevels())
    {
      keptLevel.Refresh();
    }
  }

  // Diffs Only is set on every level kept; a level made later takes it when it's made.
  partial void OnIsDiffsOnlyChanged(bool value)
  {
    foreach (MapLevelViewModel keptLevel in KeptLevels())
    {
      keptLevel.IsDiffsOnly = value;
    }
  }

  // Primarily Nodes is set on every level kept; a level made later takes it when it's made.
  partial void OnIsPrimarilyNodesChanged(bool value)
  {
    foreach (MapLevelViewModel keptLevel in KeptLevels())
    {
      keptLevel.IsPrimarilyNodes = value;
    }
  }

  // Show Removed is set on every level kept; a level made later takes it when it's made.
  partial void OnIsShowingRemovedChanged(bool value)
  {
    foreach (MapLevelViewModel keptLevel in KeptLevels())
    {
      keptLevel.IsShowingRemoved = value;
    }
  }

  private IEnumerable<MapLevelViewModel> KeptLevels()
  {
    return new MapLevelViewModel[] { worldLevel, systemLevel }
      .Concat(componentLevels.Values)
      .Concat(codeLevels.Values)
      .Concat(flowLevels.Values);
  }

  private bool CanEdit() => !IsReadOnly && !Activity.IsBusy;

  private CodeShowOptions ShowOptions() => new CodeShowOptions(ShowsPlatformLibraries, ShowsExternalPackages, ShowsOtherBuildUnits, Grouping, IsShowingRegions);

  // View → Line Labels → Hide All: every pattern's labels hidden.
  [RelayCommand]
  private void HideAllLabels() => ShowAllLabelsAs(false);

  // View → Line Labels → Show All: every pattern's labels shown.
  [RelayCommand]
  private void ShowAllLabels() => ShowAllLabelsAs(true);

  private void ShowAllLabelsAs(bool isShown)
  {
    foreach (LabelToggleViewModel toggle in LabelToggles)
    {
      toggle.IsShown = isShown;
    }

    OnLabelToggled();
  }

  private void OnLabelToggled()
  {
    HiddenLabelPatterns = LabelToggles
      .Where(candidate => !candidate.IsShown)
      .Select(candidate => candidate.Name)
      .ToList();
  }

  private void RefreshCodeShowingLevels()
  {
    IEnumerable<MapLevelViewModel> codeShowingLevels = componentLevels.Values
      .Cast<MapLevelViewModel>()
      .Concat(codeLevels.Values)
      .Concat(flowLevels.Values);

    foreach (MapLevelViewModel codeShowingLevel in codeShowingLevels)
    {
      codeShowingLevel.Refresh();
    }
  }

  private async Task ShowCodeProblems(IReadOnlyList<BuildUnitRef> buildUnits)
  {
    List<string> lines = OpenSystem.Current.Components
      .SelectMany(component => component.BuildUnits)
      .Where(buildUnit => buildUnit.CodeProblem is not null)
      .Where(buildUnit => buildUnits.Contains(new BuildUnitRef(buildUnit.ComponentId, buildUnit.Id)))
      .Select(buildUnit => string.Format(CultureInfo.CurrentCulture, DialogText.CodeProblemLineFormat, buildUnit.Name, buildUnit.CodeProblem))
      .ToList();

    if (lines.Count == 0)
    {
      return;
    }

    IEnumerable<string> message = new[] { DialogText.CodeProblemsHeading }.Concat(lines);
    await dialogs.ShowError(string.Join(Environment.NewLine, message));
  }

  // A new grouping changes what's inside a build unit, so levels below a build unit are closed, the
  // level shown goes up to its build unit, and the levels kept and the comments list read again.
  partial void OnGroupingChanged(CodeGrouping value)
  {
    List<CodeLevelViewModel> nodeLevels = codeLevels.Values.Where(codeLevel => codeLevel.Scope.Box?.Key is not null).ToList();
    foreach (CodeLevelViewModel nodeLevel in nodeLevels)
    {
      CloseCodeLevelQuietly(nodeLevel);
    }

    if (Level is CodeLevelViewModel shown && shown.Scope.Box is CodeBoxRef box && box.Key is not null)
    {
      OpenCode(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(box.Owner)));
    }

    RefreshCodeShowingLevels();
    Palette.Reload(Level);
    _ = PlanChanges.Comments.Reload();
  }

  // A component keeps its level, and so its boxes' spots, when its ID changes.
  private void FollowComponentIdChange(ItemIdChange? idChange)
  {
    if (idChange is not { Kind: ItemKind.Component } componentIdChange)
    {
      return;
    }

    if (!componentLevels.Remove(componentIdChange.PreviousId, out ComponentLevelViewModel? componentLevel))
    {
      return;
    }

    componentLevels[componentIdChange.Id] = componentLevel;
    componentLevel.FollowIdChange(componentIdChange.Id);
  }

  // An opened region keeps its level when its ID changes.
  private void FollowRegionIdChange(ItemIdChange? idChange)
  {
    if (idChange is not { Kind: ItemKind.Region } regionIdChange)
    {
      return;
    }

    CodeScopeRef previousScope = MapPlace.ForRegion(regionIdChange.PreviousId).Scope!.Value;
    if (codeLevels.Remove(previousScope, out CodeLevelViewModel? codeLevel) && codeLevel is RegionLevelViewModel regionLevel)
    {
      regionLevel.FollowIdChange(regionIdChange.Id);
      codeLevels[regionLevel.Scope] = regionLevel;
    }
  }

  private void DropLevelsOfRemovedRegions()
  {
    HashSet<ItemId> regionIds = OpenSystem.Current.Regions.Select(region => region.Id).ToHashSet();
    CloseRegionLevels(regionId => !regionIds.Contains(regionId));
  }

  private void CloseRegionLevels(Func<ItemId, bool> isGone)
  {
    List<RegionLevelViewModel> goneLevels = codeLevels.Values.OfType<RegionLevelViewModel>().Where(level => isGone(level.RegionId)).ToList();
    foreach (RegionLevelViewModel goneLevel in goneLevels)
    {
      CloseCodeLevel(goneLevel);
    }
  }

  private void DropLevelsOfRemovedComponents()
  {
    HashSet<ItemId> componentIds = OpenSystem.Current.Components.Select(component => component.Id).ToHashSet();
    List<ItemId> removedIds = componentLevels.Keys.Where(id => !componentIds.Contains(id)).ToList();
    foreach (ItemId removedId in removedIds)
    {
      componentLevels.Remove(removedId, out ComponentLevelViewModel? removedLevel);
      removedLevel!.Close();
      if (Level == removedLevel)
      {
        Level = systemLevel;
      }
    }
  }

  // Every other tab of the window on a place that's gone moves to the nearest place above that's
  // still there, keeping the rest of its history. The tab shown has already moved.
  private void MoveTabsOffGonePlaces()
  {
    foreach (MapTabViewModel tab in Tabs.Tabs.Where(tab => tab != Tabs.Active))
    {
      if (tab.Current is not HistoryPlace current || !current.Level.IsClosed)
      {
        continue;
      }

      MapLevelViewModel aboveLevel = HiddenLevelFor(NearestPlaceAbove(current.Level));

      tab.History.Drop(current);
      tab.History.Visit(aboveLevel);
      string tabName = NameOf(aboveLevel);
      tab.NameCurrent(tabName);
    }
  }

  // The nearest place above a level that's still there. For an opened region, that's the innermost region
  // around it, while regions show.
  private MapPlace NearestPlaceAbove(MapLevelViewModel level)
  {
    if (level is RegionLevelViewModel regionLevel && IsShowingRegions)
    {
      MapPlace? regionAround = regionLevel.Path.SkipLast(1).Select(crumb => MapPlace.ForCode(crumb.Scope)).LastOrDefault(IsRegionHere);
      return regionAround ?? MapPlace.SystemLevel;
    }

    MapPlace? above = PlaceOf(level).Above();
    while (above is MapPlace place && IsGone(place))
    {
      above = place.Above();
    }

    return above ?? MapPlace.SystemLevel;
  }

  private bool IsRegionHere(MapPlace place)
  {
    ItemId? regionId = place.Scope?.Box?.Owner.RegionId;
    return OpenSystem.Current.Regions.Any(region => region.Id == regionId);
  }

  // Whether a place's component is gone. Code and flow places find out for themselves as they
  // show.
  private bool IsGone(MapPlace place)
  {
    return place.ComponentId is ItemId componentId
      && OpenSystem.Current.Components.All(component => component.Id != componentId);
  }

  // The breadcrumbs for the level shown. The last one names the current place in the history.
  private void RebuildBreadcrumbs()
  {
    Breadcrumbs.Clear();
    AddBreadcrumbs();
    NameTabs();
  }

  // A breadcrumb that also opens its place in a new tab or window, never switching to a tab
  // already showing it.
  private BreadcrumbViewModel Crumb(string text, ICommand open, bool isCurrent, MapPlace place)
  {
    ICommand openIn = new RelayCommand<OpenWay>(way => OpenCrumbIn(place, way));
    return new BreadcrumbViewModel(text, open, isCurrent, openIn);
  }

  private void OpenCrumbIn(MapPlace place, OpenWay way)
  {
    if (way == OpenWay.InPlace)
    {
      Show(place);
      return;
    }

    Navigator.OpenInNewTabOrWindow(place, way, null);
  }

  // Names each tab after the place it shows, as that place's last breadcrumb reads.
  private void NameTabs()
  {
    foreach (MapTabViewModel tab in Tabs.Tabs)
    {
      if (tab.Current?.Level is MapLevelViewModel shown)
      {
        string tabName = NameOf(shown);
        tab.NameCurrent(tabName);
      }
    }
  }

  // A level's last breadcrumb: the world, the system, a component, a region, or the last step of a code
  // level's or flow's path, falling back to its component or the system before the path loads.
  private string NameOf(MapLevelViewModel shown)
  {
    switch (shown)
    {
      case WorldLevelViewModel:
        return MapText.World;
      case ComponentLevelViewModel componentLevel:
        return ComponentNameOf(componentLevel.ComponentId);
      case RegionLevelViewModel regionLevel:
        return OpenSystem.Current.Regions.FirstOrDefault(region => region.Id == regionLevel.RegionId)?.Name ?? regionLevel.RegionId.Value;
      case CodeLevelViewModel codeLevel:
        CodeOwnerRef? owner = codeLevel.Scope.Box?.Owner;
        return PathNameOf(owner, codeLevel.Path);
      case MethodFlowLevelViewModel flowLevel:
        CodeOwnerRef flowOwner = flowLevel.Member.Owner;
        return PathNameOf(flowOwner, flowLevel.Path);
      default:
        return OpenSystem.Current.Name;
    }
  }

  private string PathNameOf(CodeOwnerRef? owner, IReadOnlyList<CodeCrumbDto> path)
  {
    if (path.Count > 0)
    {
      return path[^1].Name;
    }

    if (owner?.BuildUnit is BuildUnitRef buildUnit)
    {
      return ComponentNameOf(buildUnit.ComponentId);
    }

    return OpenSystem.Current.Name;
  }

  private string ComponentNameOf(ItemId componentId)
  {
    ComponentDto? component = OpenSystem.Current.Components.FirstOrDefault(candidate => candidate.Id == componentId);
    return component?.Name ?? componentId.Value;
  }

  private void AddBreadcrumbs()
  {
    bool isWorldLevel = Level == worldLevel;
    BreadcrumbViewModel worldCrumb = Crumb(MapText.World, GoToWorldCommand, isWorldLevel, MapPlace.World);
    Breadcrumbs.Add(worldCrumb);
    if (isWorldLevel)
    {
      return;
    }

    bool isSystemLevel = Level == systemLevel;
    string systemName = OpenSystem.Current.Name;
    BreadcrumbViewModel systemCrumb = Crumb(systemName, GoToSystemLevelCommand, isSystemLevel, MapPlace.SystemLevel);
    Breadcrumbs.Add(systemCrumb);

    if (Level is ComponentLevelViewModel componentLevel)
    {
      AddComponentCrumb(componentLevel.ComponentId, true);
      return;
    }

    if (Level is CodeLevelViewModel codeLevel)
    {
      AddCodeCrumbs(codeLevel);
    }

    if (Level is MethodFlowLevelViewModel flowLevel)
    {
      AddFlowCrumbs(flowLevel);
    }
  }

  private void AddComponentCrumb(ItemId componentId, bool isCurrent)
  {
    string componentName = ComponentNameOf(componentId);
    ICommand openComponent = new RelayCommand(() => OpenComponent(componentId));
    MapPlace place = MapPlace.ForComponent(componentId);
    BreadcrumbViewModel componentCrumb = Crumb(componentName, openComponent, isCurrent, place);
    Breadcrumbs.Add(componentCrumb);
  }

  // A code level's crumbs: its build unit's component, if it has one, then the path Core gave.
  private void AddCodeCrumbs(CodeLevelViewModel codeLevel)
  {
    ICommand openLevel = new RelayCommand(() => OpenCode(codeLevel.Scope));
    AddPathCrumbs(codeLevel.Scope.Box?.Owner, codeLevel.Path, openLevel);
  }

  // A method flow's crumbs: its member's component, then the way down to the member, ending with it.
  private void AddFlowCrumbs(MethodFlowLevelViewModel flowLevel)
  {
    ICommand openLevel = new RelayCommand(() => OpenFlowLevel(flowLevel.Member));
    AddPathCrumbs(flowLevel.Member.Owner, flowLevel.Path, openLevel);
  }

  // The owner's component crumb, if it has one, then a crumb per step of the path: each opens its
  // code level, but the last, the level shown, opens the level itself.
  private void AddPathCrumbs(CodeOwnerRef? owner, IReadOnlyList<CodeCrumbDto> path, ICommand openLevel)
  {
    if (owner?.BuildUnit is BuildUnitRef buildUnit)
    {
      AddComponentCrumb(buildUnit.ComponentId, false);
    }

    for (int index = 0; index < path.Count - 1; index++)
    {
      CodeScopeRef scope = path[index].Scope;
      ICommand openScope = new RelayCommand(() => OpenCode(scope));
      string name = path[index].Name;
      MapPlace place = MapPlace.ForCode(scope);
      BreadcrumbViewModel scopeCrumb = Crumb(name, openScope, false, place);
      Breadcrumbs.Add(scopeCrumb);
    }

    if (path.Count > 0)
    {
      string name = path[^1].Name;
      MapPlace place = PlaceOf(Level);
      BreadcrumbViewModel levelCrumb = Crumb(name, openLevel, true, place);
      Breadcrumbs.Add(levelCrumb);
    }
  }

  // A method flow keeps the breadcrumbs up to date as it reloads. One that can't show says why,
  // unless Back or Forward just led to it: then the map comes back.
  private void OnFlowLevelPropertyChanged(object? sender, PropertyChangedEventArgs args)
  {
    if (sender is not MethodFlowLevelViewModel flowLevel)
    {
      return;
    }

    if (args.PropertyName == nameof(MethodFlowLevelViewModel.GoneReason) && flowLevel.GoneReason is string reason)
    {
      if (ReturnIfArriving(flowLevel))
      {
        return;
      }

      if (Level == flowLevel)
      {
        _ = dialogs.ShowError(reason);
      }

      return;
    }

    if (args.PropertyName == nameof(MethodFlowLevelViewModel.Path))
    {
      FollowPathChange(flowLevel);
    }
  }

  // A level's path changed: it has arrived, and the breadcrumbs or tab names follow its new place.
  private void FollowPathChange(MapLevelViewModel changed)
  {
    EndArrival(changed);
    if (Level == changed)
    {
      RebuildBreadcrumbs();
      return;
    }

    NameTabs();
  }

  // A level that loaded fine has arrived.
  private void EndArrival(MapLevelViewModel level)
  {
    if (pendingArrival?.Place.Level == level)
    {
      pendingArrival = null;
    }
  }

  // A code level keeps the breadcrumbs up to date as it reloads, and is closed when its scope is
  // gone.
  private void OnCodeLevelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
  {
    if (sender is not CodeLevelViewModel codeLevel)
    {
      return;
    }

    if (args.PropertyName == nameof(CodeLevelViewModel.IsScopeGone) && codeLevel.IsScopeGone)
    {
      if (!ReturnIfArriving(codeLevel))
      {
        CloseCodeLevel(codeLevel);
      }

      return;
    }

    if (args.PropertyName == nameof(CodeLevelViewModel.Path))
    {
      FollowPathChange(codeLevel);
    }
  }

  private void CloseCodeLevel(CodeLevelViewModel codeLevel)
  {
    CloseCodeLevelQuietly(codeLevel);
    if (Level != codeLevel)
    {
      return;
    }

    if (codeLevel is RegionLevelViewModel)
    {
      Level = LevelFor(NearestPlaceAbove(codeLevel));
      return;
    }

    ItemId? componentId = codeLevel.Scope.Box?.Owner.BuildUnit?.ComponentId;
    bool hasComponent = OpenSystem.Current.Components.Any(component => component.Id == componentId);
    if (componentId is not null && hasComponent)
    {
      OpenComponent(componentId);
      return;
    }

    Level = systemLevel;
  }

  // The map's commands wait while a map action runs.
  private void OnActivityPropertyChanged(object? sender, PropertyChangedEventArgs args)
  {
    if (args.PropertyName != nameof(MapActivity.IsBusy))
    {
      return;
    }

    RefreshAllCodeCommand.NotifyCanExecuteChanged();
    SetCodeLocationCommand.NotifyCanExecuteChanged();
    EditSystemDetailsCommand.NotifyCanExecuteChanged();
    DropFromPaletteCommand.NotifyCanExecuteChanged();
    NotifyHistoryChanged();
  }

  // Drops a code level for good: it's forgotten and stops following the system's changes.
  private void CloseCodeLevelQuietly(CodeLevelViewModel codeLevel)
  {
    codeLevels.Remove(codeLevel.Scope);
    codeLevel.PropertyChanged -= OnCodeLevelPropertyChanged;
    codeLevel.Close();
  }

  // Drops a method flow's level for good, as for a code level.
  private void CloseFlowLevelQuietly(MethodFlowLevelViewModel flowLevel)
  {
    flowLevels.Remove(flowLevel.Member);
    flowLevel.PropertyChanged -= OnFlowLevelPropertyChanged;
    flowLevel.Close();
  }

  // Drops a code or method flow level that turned out to be gone.
  private void CloseLevelQuietly(MapLevelViewModel level)
  {
    if (level is CodeLevelViewModel codeLevel)
    {
      CloseCodeLevelQuietly(codeLevel);
      return;
    }

    if (level is MethodFlowLevelViewModel flowLevel)
    {
      CloseFlowLevelQuietly(flowLevel);
    }
  }

  // A note was written: the comments list and the shown level read their threads again, the other
  // levels when next shown.
  private void OnNotesChanged(object? sender, EventArgs args)
  {
    _ = PlanChanges.Comments.Reload();
    foreach (MapLevelViewModel keptLevel in KeptLevels())
    {
      keptLevel.ReloadComments();
    }
  }

  private void OnOpenSystemChanged(object? sender, OpenSystemChangedEventArgs args)
  {
    // Diffs Only goes with the plan: it turns off when the plan closes, and stays on when
    // another plan opens.
    if (OpenSystem.OpenPlanId is null && IsDiffsOnly)
    {
      TurnOffDiffsOnly();
    }

    FollowComponentIdChange(args.IdChange);
    FollowRegionIdChange(args.IdChange);
    DropLevelsOfRemovedComponents();
    DropLevelsOfRemovedRegions();
    MoveTabsOffGonePlaces();
    RebuildBreadcrumbs();
    Palette.Reload(Level);
    PlanChanges.Reload();
    Details.ApplyCommand.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(StatusText));
    OnPropertyChanged(nameof(CodeLocationText));
    OnPropertyChanged(nameof(IsReadOnly));
    OnPropertyChanged(nameof(ShowsNoCodeArtifactsHint));
    OnPropertyChanged(nameof(IsNoCodeArtifactsRefreshShown));
    RefreshAllCodeCommand.NotifyCanExecuteChanged();
    SetCodeLocationCommand.NotifyCanExecuteChanged();
    EditSystemDetailsCommand.NotifyCanExecuteChanged();
  }

  // A place Back, Forward or the list just showed, until its level loads or reports it's gone,
  // and the place the architect came from.
  private sealed record PendingArrival(HistoryPlace Place, HistoryPlace From);
}
