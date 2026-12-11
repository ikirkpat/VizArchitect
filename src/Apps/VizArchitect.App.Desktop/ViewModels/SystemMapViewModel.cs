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
  private readonly WorldLevelViewModel worldLevel;
  private readonly SystemLevelViewModel systemLevel;
  private readonly Dictionary<ItemId, ComponentLevelViewModel> componentLevels =
    new Dictionary<ItemId, ComponentLevelViewModel>();
  private readonly Dictionary<CodeScopeRef, CodeLevelViewModel> codeLevels =
    new Dictionary<CodeScopeRef, CodeLevelViewModel>();
  private readonly Dictionary<CodeBoxRef, MethodFlowLevelViewModel> flowLevels =
    new Dictionary<CodeBoxRef, MethodFlowLevelViewModel>();
  private readonly NavigationHistory history = new NavigationHistory();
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

  [ObservableProperty]
  private bool isDiffsOnly;

  [ObservableProperty]
  private LayoutOrientation layoutOrientation = LayoutOrientation.TopToBottom;

  private IReadOnlyCollection<string> hiddenLabelPatterns = Array.Empty<string>();

  private CodeGrouping shownGrouping;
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
  public SystemMapViewModel(IOpenSystem openSystem, IDialogService dialogs, Func<CodeSpotDto, Task> openInEditor, IBackgroundRunner backgroundRunner)
  {
    OpenSystem = openSystem;
    this.dialogs = dialogs;
    this.openInEditor = openInEditor;
    Activity = new MapActivity(backgroundRunner);
    Activity.PropertyChanged += OnActivityPropertyChanged;
    moveMenu = new CodeMoveMenu(openSystem, dialogs, Activity, () => Cut, CutCode, () => Cut = null);

    worldLevel = new WorldLevelViewModel(openSystem, dialogs, GoToSystemLevel, Activity);
    worldLevel.IsShown = false;
    worldLevel.TurnOffDiffsOnly = TurnOffDiffsOnly;
    systemLevel = new SystemLevelViewModel(openSystem, dialogs, OpenComponent, Activity);
    systemLevel.TurnOffDiffsOnly = TurnOffDiffsOnly;
    level = systemLevel;
    shownGrouping = openSystem.Current.CodeGrouping;
    LabelToggles = openSystem.IntegrationPatterns
      .Select(pattern => new LabelToggleViewModel(pattern.Name, OnLabelToggled))
      .ToList();
    ILineLabelsEntry[] labelActions =
    {
      new LineLabelsActionViewModel(WindowText.HideAllLineLabels, HideAllLabelsCommand),
      new LineLabelsActionViewModel(WindowText.ShowAllLineLabels, ShowAllLabelsCommand),
    };
    LineLabelsMenu = labelActions.Concat(LabelToggles).ToList();

    GenerationProgress = new GenerationProgressViewModel(SynchronizationContext.Current);
    Palette = new PaletteViewModel(openSystem);
    Palette.Reload(level);
    Details = new PlanItemDetailsViewModel(openSystem, Activity);
    PlanCommentsViewModel comments = new PlanCommentsViewModel(openSystem, Activity, ShowThread);
    PlanChanges = new PlanChangesViewModel(openSystem, dialogs, Activity, JumpTo, comments);
    PlanChanges.Reload();
    level.PropertyChanged += OnShownLevelPropertyChanged;
    history.Visit(level);
    RebuildBreadcrumbs();
    openSystem.Changed += OnOpenSystemChanged;
    openSystem.NotesChanged += OnNotesChanged;
  }

  /// <summary>
  /// The system shown.
  /// </summary>
  public IOpenSystem OpenSystem { get; }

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
  public void ShowThread(ListedThreadDto listed)
  {
    OpenView(listed.ShowsIn);
    Level.Reveal(listed);
  }

  /// <summary>
  /// Shows a component's level. A component opened before shows the same level again, so its
  /// boxes stay where they were.
  /// </summary>
  public void OpenComponent(ItemId componentId)
  {
    if (!componentLevels.TryGetValue(componentId, out ComponentLevelViewModel? componentLevel))
    {
      componentLevel = new ComponentLevelViewModel(OpenSystem, componentId, dialogs, GenerateCode, OpenCode, ShowOptions, openInEditor, Activity);
      componentLevel.IsDiffsOnly = IsDiffsOnly;
      componentLevel.CutNode = CutNode;
      componentLevel.TurnOffDiffsOnly = TurnOffDiffsOnly;
      componentLevels[componentId] = componentLevel;
    }

    Level = componentLevel;
  }

  /// <summary>
  /// Shows a code level: the inside of a build unit, a package or a code node. A scope opened
  /// before shows the same level again, so its boxes stay where they were. A component's box (the
  /// context around outside build units) opens that component's level instead.
  /// </summary>
  public void OpenCode(CodeScopeRef scope)
  {
    if (scope.Box?.Owner.ComponentId is ItemId componentId)
    {
      OpenComponent(componentId);
      return;
    }

    if (!codeLevels.TryGetValue(scope, out CodeLevelViewModel? codeLevel))
    {
      codeLevel = new CodeLevelViewModel(OpenSystem, scope, dialogs, OpenCode, GenerateCode, ShowOptions, openInEditor, Activity, OpenFlowLevel, moveMenu);
      codeLevel.PropertyChanged += OnCodeLevelPropertyChanged;
      codeLevel.IsDiffsOnly = IsDiffsOnly;
      codeLevel.CutNode = CutNode;
      codeLevel.TurnOffDiffsOnly = TurnOffDiffsOnly;
      codeLevels[scope] = codeLevel;
    }

    Level = codeLevel;
  }

  /// <summary>
  /// Shows a member's method flow. A member opened before shows the same level again, so its
  /// boxes stay where they were.
  /// </summary>
  public void OpenFlowLevel(CodeBoxRef member)
  {
    if (flowLevels.TryGetValue(member, out MethodFlowLevelViewModel? flowLevel))
    {
      Level = flowLevel;
      return;
    }

    flowLevel = new MethodFlowLevelViewModel(OpenSystem, member, dialogs, ShowOptions, openInEditor, Activity, OpenCode);
    flowLevel.PropertyChanged += OnFlowLevelPropertyChanged;
    flowLevel.IsDiffsOnly = IsDiffsOnly;
    flowLevel.CutNode = CutNode;
    flowLevel.TurnOffDiffsOnly = TurnOffDiffsOnly;
    flowLevels[member] = flowLevel;
    Level = flowLevel;

    // A new level starts reading at once; a read that already failed says why now.
    if (flowLevel.GoneReason is string reason)
    {
      _ = dialogs.ShowError(reason);
    }
  }

  /// <summary>
  /// Stops the map and every level it kept from following the open system, for a system being
  /// closed.
  /// </summary>
  public void Close()
  {
    OpenSystem.Changed -= OnOpenSystemChanged;
    OpenSystem.NotesChanged -= OnNotesChanged;
    foreach (MapLevelViewModel keptLevel in KeptLevels())
    {
      keptLevel.Close();
    }
  }

  /// <summary>
  /// View → Diffs Only: turns it on, or off, on every level kept. Screen state, never saved.
  /// </summary>
  public void ToggleDiffsOnly() => IsDiffsOnly = !IsDiffsOnly;

  /// <summary>
  /// Turns Diffs Only off on every level kept, such as when the plan closes.
  /// </summary>
  public void TurnOffDiffsOnly() => IsDiffsOnly = false;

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
  private void GoBack() => MoveThroughHistory(history.Back);

  private bool CanGoBack() => history.CanGoBack && !Activity.IsBusy;

  /// <summary>
  /// Goes forward again to the place the architect went back from.
  /// </summary>
  [RelayCommand(CanExecute = nameof(CanGoForward))]
  private void GoForward() => MoveThroughHistory(history.Forward);

  private bool CanGoForward() => history.CanGoForward && !Activity.IsBusy;

  /// <summary>
  /// The places before the current one, newest first, for the list beside Back.
  /// </summary>
  public IReadOnlyList<HistoryPlace> BackPlaces => history.BackPlaces;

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

    MoveThroughHistory(() => history.BackTo(place));
  }

  private bool CanGoBackTo(HistoryPlace? place) => !Activity.IsBusy;

  // Keeps how the architect left the current place, then moves and shows where the move lands.
  // A place whose level is already closed is refused before it shows. Any other shows, and stays
  // pending until its level loads or reports it's gone (D7).
  private void MoveThroughHistory(Func<HistoryPlace?> move)
  {
    history.Leave(Level.Selection.SingleBox?.Key, Level.View);
    HistoryPlace from = history.Current!;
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
    history.ReturnTo(arrival.From);
    ShowPlace(arrival.From);
    ForgetGonePlace(arrival.Place, arrival.From);
    return true;
  }

  // The architect stays at the place they came from; the gone place is dropped, so Back and
  // Forward move past it (OQ38).
  private void ForgetGonePlace(HistoryPlace gone, HistoryPlace from)
  {
    history.ReturnTo(from);
    history.Drop(gone);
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

  private void NotifyHistoryChanged()
  {
    GoBackCommand.NotifyCanExecuteChanged();
    GoForwardCommand.NotifyCanExecuteChanged();
    GoBackToCommand.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(BackPlaces));
  }

  // Goes to the level that shows this view: the world, the system, a component, a member's flow,
  // or the code level of a build unit, package, package group or code node.
  private void OpenView(ThreadViewRef view)
  {
    if (view.Scope is not PlanItemRef scope)
    {
      GoToWorld();
      return;
    }

    switch (scope.Kind)
    {
      case ItemKind.System:
        GoToSystemLevel();
        return;
      case ItemKind.Component:
        OpenComponent(scope.Id!);
        return;
      case ItemKind.Member when scope.Box is CodeBoxRef member:
        OpenFlowLevel(member);
        return;
    }

    CodeBoxRef box = scope.Box ?? OwnerBoxOf(scope);
    CodeScopeRef codeScope = CodeScopeRef.ForBox(box);
    OpenCode(codeScope);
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
  public void JumpTo(FoundItemDto item)
  {
    string key = item.Box is CodeBoxRef box ? MapBoxViewModel.KeyOf(box) : item.ItemId!.Value;
    GoTo(item.Level, key);
  }

  /// <summary>
  /// Shows a level, then selects the box with <paramref name="boxKey"/> on it and centers the view
  /// on it.
  /// </summary>
  /// <param name="level">A component's or a box's level, or null for the system's level.</param>
  /// <param name="boxKey">The box's key on that level.</param>
  public void GoTo(CodeScopeRef? level, string boxKey)
  {
    if (level is not CodeScopeRef scope)
    {
      GoToSystemLevel();
    }
    else if (scope.ComponentId is ItemId componentId)
    {
      OpenComponent(componentId);
    }
    else
    {
      OpenCode(scope);
    }

    Level.SelectAndCenter(boxKey);
  }

  // Goes to a change list entry's item; a link's entry goes to its source, and the system and
  // external systems are on the world level.
  private void JumpTo(PlanChangeDto change)
  {
    if (change.Box is CodeBoxRef box)
    {
      GoTo(change.Level, MapBoxViewModel.KeyOf(box));
      return;
    }

    (ItemKind kind, ItemId id) = change.Item.Link is IntegrationRef link
      ? (link.Source.Kind, link.Source.Id!)
      : (change.Item.Kind, change.Item.Id!);
    if (kind is ItemKind.System or ItemKind.ExternalSystem)
    {
      GoToWorld();
      Level.SelectAndCenter(id.Value);
      return;
    }

    GoTo(change.Level, id.Value);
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
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(OpenSystem);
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
      history.Leave(oldValue.Selection.SingleBox?.Key, oldValue.View);
    }

    oldValue.PropertyChanged -= OnShownLevelPropertyChanged;
    oldValue.IsShown = false;
  }

  partial void OnLevelChanged(MapLevelViewModel value)
  {
    if (!isMovingThroughHistory)
    {
      pendingArrival = null;
      history.Visit(value);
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

  // Diffs Only is set on every level kept; a level made later takes it when it's made.
  partial void OnIsDiffsOnlyChanged(bool value)
  {
    foreach (MapLevelViewModel keptLevel in KeptLevels())
    {
      keptLevel.IsDiffsOnly = value;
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

  private CodeShowOptions ShowOptions() => new CodeShowOptions(ShowsPlatformLibraries, ShowsExternalPackages, ShowsOtherBuildUnits);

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

  // A new grouping changes what's inside a build unit, so levels below a build unit are closed and
  // the level shown goes up to its build unit.
  private void FollowGroupingChange()
  {
    CodeGrouping grouping = OpenSystem.Current.CodeGrouping;
    if (grouping == shownGrouping)
    {
      return;
    }

    shownGrouping = grouping;
    List<CodeLevelViewModel> nodeLevels = codeLevels.Values.Where(codeLevel => codeLevel.Scope.Box?.Key is not null).ToList();
    foreach (CodeLevelViewModel nodeLevel in nodeLevels)
    {
      CloseCodeLevelQuietly(nodeLevel);
    }

    if (Level is CodeLevelViewModel shown && shown.Scope.Box is CodeBoxRef box && box.Key is not null)
    {
      OpenCode(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(box.Owner)));
    }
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

  // The breadcrumbs for the level shown. The last one names the current place in the history.
  private void RebuildBreadcrumbs()
  {
    Breadcrumbs.Clear();
    AddBreadcrumbs();
    history.NameCurrent(Breadcrumbs[^1].Text);
  }

  private void AddBreadcrumbs()
  {
    bool isWorldLevel = Level == worldLevel;
    Breadcrumbs.Add(new BreadcrumbViewModel(MapText.World, GoToWorldCommand, isWorldLevel));
    if (isWorldLevel)
    {
      return;
    }

    bool isSystemLevel = Level == systemLevel;
    Breadcrumbs.Add(new BreadcrumbViewModel(OpenSystem.Current.Name, GoToSystemLevelCommand, isSystemLevel));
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
    ComponentDto? component = OpenSystem.Current.Components.FirstOrDefault(candidate => candidate.Id == componentId);
    string componentName = component?.Name ?? componentId.Value;
    ICommand openComponent = new RelayCommand(() => OpenComponent(componentId));
    Breadcrumbs.Add(new BreadcrumbViewModel(componentName, openComponent, isCurrent));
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
      Breadcrumbs.Add(new BreadcrumbViewModel(path[index].Name, openScope, false));
    }

    if (path.Count > 0)
    {
      Breadcrumbs.Add(new BreadcrumbViewModel(path[^1].Name, openLevel, true));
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
      EndArrival(flowLevel);
      if (Level == flowLevel)
      {
        RebuildBreadcrumbs();
      }
    }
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
      EndArrival(codeLevel);
      if (Level == codeLevel)
      {
        RebuildBreadcrumbs();
      }
    }
  }

  private void CloseCodeLevel(CodeLevelViewModel codeLevel)
  {
    CloseCodeLevelQuietly(codeLevel);
    if (Level != codeLevel)
    {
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

    FollowCutChange();
    FollowGroupingChange();
    FollowComponentIdChange(args.IdChange);
    DropLevelsOfRemovedComponents();
    RebuildBreadcrumbs();
    Palette.Reload(Level);
    PlanChanges.Reload();
    Details.ApplyCommand.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(StatusText));
    OnPropertyChanged(nameof(CodeLocationText));
    OnPropertyChanged(nameof(IsReadOnly));
    RefreshAllCodeCommand.NotifyCanExecuteChanged();
    SetCodeLocationCommand.NotifyCanExecuteChanged();
    EditSystemDetailsCommand.NotifyCanExecuteChanged();
  }

  // A place Back, Forward or the list just showed, until its level loads or reports it's gone,
  // and the place the architect came from.
  private sealed record PendingArrival(HistoryPlace Place, HistoryPlace From);
}
