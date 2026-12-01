using VizArchitect.App.Desktop.Text;
using System.Collections.ObjectModel;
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
  public SystemMapViewModel(IOpenSystem openSystem, IDialogService dialogs, Func<CodeSpotDto, Task> openInEditor)
  {
    OpenSystem = openSystem;
    this.dialogs = dialogs;
    this.openInEditor = openInEditor;

    worldLevel = new WorldLevelViewModel(openSystem, dialogs, GoToSystemLevel);
    systemLevel = new SystemLevelViewModel(openSystem, dialogs, OpenComponent);
    level = systemLevel;
    shownGrouping = openSystem.Current.CodeGrouping;
    LabelToggles = openSystem.IntegrationPatterns
      .Select(pattern => new LabelToggleViewModel(pattern.Name, OnLabelToggled))
      .ToList();

    RebuildBreadcrumbs();
    openSystem.Changed += OnOpenSystemChanged;
  }

  /// <summary>
  /// The system shown.
  /// </summary>
  public IOpenSystem OpenSystem { get; }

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
      componentLevel = new ComponentLevelViewModel(OpenSystem, componentId, dialogs, GenerateCode, OpenCode, ShowOptions, openInEditor);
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
      codeLevel = new CodeLevelViewModel(OpenSystem, scope, dialogs, OpenCode, GenerateCode, ShowOptions, openInEditor);
      codeLevel.PropertyChanged += OnCodeLevelPropertyChanged;
      codeLevels[scope] = codeLevel;
    }

    Level = codeLevel;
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
    string key = OpenLevelOf(item);
    Level.SelectAndCenter(key);
  }

  // Shows the item's level and gives its box's key there.
  private string OpenLevelOf(FoundItemDto item)
  {
    if (item.Level is not CodeScopeRef level)
    {
      GoToSystemLevel();
      return item.ItemId!.Value;
    }

    if (level.ComponentId is ItemId componentId)
    {
      OpenComponent(componentId);
      return item.ItemId!.Value;
    }

    OpenCode(level);
    return MapBoxViewModel.KeyOf(item.Box!.Value);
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

  partial void OnLevelChanged(MapLevelViewModel value) => RebuildBreadcrumbs();

  // Showing platform libraries or external packages is screen state: every level showing code
  // reloads with it.
  partial void OnShowsPlatformLibrariesChanged(bool value) => RefreshCodeShowingLevels();

  partial void OnShowsExternalPackagesChanged(bool value) => RefreshCodeShowingLevels();

  partial void OnShowsOtherBuildUnitsChanged(bool value) => RefreshCodeShowingLevels();

  private bool CanEdit() => !IsReadOnly;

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
      .Concat(codeLevels.Values);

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
      codeLevels.Remove(nodeLevel.Scope);
      nodeLevel.PropertyChanged -= OnCodeLevelPropertyChanged;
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
    if (codeLevel.Scope.Box?.Owner.BuildUnit is BuildUnitRef buildUnit)
    {
      AddComponentCrumb(buildUnit.ComponentId, false);
    }

    IReadOnlyList<CodeCrumbDto> path = codeLevel.Path;
    for (int index = 0; index < path.Count; index++)
    {
      CodeScopeRef scope = path[index].Scope;
      ICommand openScope = new RelayCommand(() => OpenCode(scope));
      bool isCurrent = index == path.Count - 1;
      Breadcrumbs.Add(new BreadcrumbViewModel(path[index].Name, openScope, isCurrent));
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
    codeLevels.Remove(codeLevel.Scope);
    codeLevel.PropertyChanged -= OnCodeLevelPropertyChanged;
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

  private void OnOpenSystemChanged(object? sender, OpenSystemChangedEventArgs args)
  {
    FollowGroupingChange();
    FollowComponentIdChange(args.IdChange);
    DropLevelsOfRemovedComponents();
    RebuildBreadcrumbs();
    OnPropertyChanged(nameof(StatusText));
    OnPropertyChanged(nameof(CodeLocationText));
    OnPropertyChanged(nameof(IsReadOnly));
    RefreshAllCodeCommand.NotifyCanExecuteChanged();
    SetCodeLocationCommand.NotifyCanExecuteChanged();
    EditSystemDetailsCommand.NotifyCanExecuteChanged();
  }
}
