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
  private LayoutOrientation layoutOrientation = LayoutOrientation.TopToBottom;

  private IReadOnlyCollection<string> hiddenLabelPatterns = Array.Empty<string>();

  private CodeGrouping shownGrouping;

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

    worldLevel = new WorldLevelViewModel(openSystem, dialogs, GoToSystemLevel, Activity);
    worldLevel.IsShown = false;
    systemLevel = new SystemLevelViewModel(openSystem, dialogs, OpenComponent, Activity);
    level = systemLevel;
    shownGrouping = openSystem.Current.CodeGrouping;
    LabelToggles = openSystem.IntegrationPatterns
      .Select(pattern => new LabelToggleViewModel(pattern.Name, OnLabelToggled))
      .ToList();

    Palette = new PaletteViewModel(openSystem);
    Palette.Reload(level);
    Details = new PlanItemDetailsViewModel(openSystem);
    PlanChanges = new PlanChangesViewModel(openSystem, dialogs, JumpTo);
    PlanChanges.Reload();
    level.PropertyChanged += OnShownLevelPropertyChanged;
    RebuildBreadcrumbs();
    openSystem.Changed += OnOpenSystemChanged;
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
  /// Shows a component's level. A component opened before shows the same level again, so its
  /// boxes stay where they were.
  /// </summary>
  public void OpenComponent(ItemId componentId)
  {
    if (!componentLevels.TryGetValue(componentId, out ComponentLevelViewModel? componentLevel))
    {
      componentLevel = new ComponentLevelViewModel(OpenSystem, componentId, dialogs, GenerateCode, OpenCode, ShowOptions, openInEditor, Activity);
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
      codeLevel = new CodeLevelViewModel(OpenSystem, scope, dialogs, OpenCode, GenerateCode, ShowOptions, openInEditor, Activity, OpenFlowLevel);
      codeLevel.PropertyChanged += OnCodeLevelPropertyChanged;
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
    if (!flowLevels.TryGetValue(member, out MethodFlowLevelViewModel? flowLevel))
    {
      flowLevel = new MethodFlowLevelViewModel(OpenSystem, member, dialogs, ShowOptions, openInEditor, Activity);
      flowLevel.PropertyChanged += OnFlowLevelPropertyChanged;
      flowLevels[member] = flowLevel;
    }

    Level = flowLevel;
  }

  /// <summary>
  /// Stops the map and every level it kept from following the open system, for a system being
  /// closed.
  /// </summary>
  public void Close()
  {
    OpenSystem.Changed -= OnOpenSystemChanged;
    IEnumerable<MapLevelViewModel> keptLevels = new MapLevelViewModel[] { worldLevel, systemLevel }
      .Concat(componentLevels.Values)
      .Concat(codeLevels.Values)
      .Concat(flowLevels.Values);

    foreach (MapLevelViewModel keptLevel in keptLevels)
    {
      keptLevel.Close();
    }
  }

  /// <summary>
  /// Generates (or refreshes) these build units' code, showing the map as busy until it's done.
  /// Afterwards, says why any of them couldn't be read, in one message.
  /// </summary>
  public async Task GenerateCode(IReadOnlyList<BuildUnitRef> buildUnits)
  {
    bool isDone = await RunGeneration(() => OpenSystem.GenerateCode(buildUnits));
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
    bool isDone = await RunGeneration(OpenSystem.RefreshAllCode);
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

  // Runs a generation with the map busy. Returns whether it finished; a rule it broke is shown.
  private async Task<bool> RunGeneration(Func<Task> generate)
  {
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

    oldValue.PropertyChanged -= OnShownLevelPropertyChanged;
    oldValue.IsShown = false;
  }

  partial void OnLevelChanged(MapLevelViewModel value)
  {
    value.IsShown = true;
    RebuildBreadcrumbs();
    Palette.Reload(value);
    Details.Select(value.SelectedBox);
    value.PropertyChanged += OnShownLevelPropertyChanged;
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
    if (args.PropertyName == nameof(MapLevelViewModel.SelectedBox))
    {
      Details.Select(Level.SelectedBox);
    }
  }

  // Showing platform libraries or external packages is screen state: every level showing code
  // reloads with it.
  partial void OnShowsPlatformLibrariesChanged(bool value) => RefreshCodeShowingLevels();

  partial void OnShowsExternalPackagesChanged(bool value) => RefreshCodeShowingLevels();

  partial void OnShowsOtherBuildUnitsChanged(bool value) => RefreshCodeShowingLevels();

  private bool CanEdit() => !IsReadOnly && !Activity.IsBusy;

  private CodeShowOptions ShowOptions() => new CodeShowOptions(ShowsPlatformLibraries, ShowsExternalPackages, ShowsOtherBuildUnits);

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

  private void RebuildBreadcrumbs()
  {
    Breadcrumbs.Clear();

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

  // A method flow keeps the breadcrumbs up to date as it reloads.
  private void OnFlowLevelPropertyChanged(object? sender, PropertyChangedEventArgs args)
  {
    if (args.PropertyName == nameof(MethodFlowLevelViewModel.Path) && Level == sender)
    {
      RebuildBreadcrumbs();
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
      CloseCodeLevel(codeLevel);
      return;
    }

    if (args.PropertyName == nameof(CodeLevelViewModel.Path) && Level == codeLevel)
    {
      RebuildBreadcrumbs();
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
  }

  // Drops a code level for good: it's forgotten and stops following the system's changes.
  private void CloseCodeLevelQuietly(CodeLevelViewModel codeLevel)
  {
    codeLevels.Remove(codeLevel.Scope);
    codeLevel.PropertyChanged -= OnCodeLevelPropertyChanged;
    codeLevel.Close();
  }

  private void OnOpenSystemChanged(object? sender, OpenSystemChangedEventArgs args)
  {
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
}
