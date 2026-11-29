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
  private readonly WorldLevelViewModel worldLevel;
  private readonly SystemLevelViewModel systemLevel;
  private readonly Dictionary<ItemId, ComponentLevelViewModel> componentLevels =
    new Dictionary<ItemId, ComponentLevelViewModel>();

  [ObservableProperty]
  private MapLevelViewModel level;

  [ObservableProperty]
  private bool isGenerating;

  /// <summary>
  /// Creates the map for an open system.
  /// </summary>
  public SystemMapViewModel(IOpenSystem openSystem, IDialogService dialogs)
  {
    OpenSystem = openSystem;
    this.dialogs = dialogs;

    worldLevel = new WorldLevelViewModel(openSystem, dialogs, GoToSystemLevel);
    systemLevel = new SystemLevelViewModel(openSystem, dialogs, OpenComponent);
    level = systemLevel;
    RebuildBreadcrumbs();
    openSystem.Changed += OnOpenSystemChanged;
  }

  /// <summary>
  /// The system shown.
  /// </summary>
  public IOpenSystem OpenSystem { get; }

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
      componentLevel = new ComponentLevelViewModel(OpenSystem, componentId, dialogs, GenerateCode);
      componentLevels[componentId] = componentLevel;
    }

    Level = componentLevel;
  }

  /// <summary>
  /// Generates (or refreshes) these build units' code, showing the map as busy until it's done.
  /// Afterwards, says why any of them couldn't be read, in one message.
  /// </summary>
  public async Task GenerateCode(IReadOnlyList<BuildUnitRef> buildUnits)
  {
    IsGenerating = true;
    try
    {
      await OpenSystem.GenerateCode(buildUnits);
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
      return;
    }
    finally
    {
      IsGenerating = false;
    }

    await ShowCodeProblems(buildUnits);
  }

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

  [RelayCommand]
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

  [RelayCommand]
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
    if (Level is not ComponentLevelViewModel componentLevel)
    {
      return;
    }

    ComponentDto? component = OpenSystem.Current.Components.FirstOrDefault(candidate => candidate.Id == componentLevel.ComponentId);
    string componentName = component?.Name ?? componentLevel.ComponentId.Value;
    ICommand openComponent = new RelayCommand(() => OpenComponent(componentLevel.ComponentId));
    Breadcrumbs.Add(new BreadcrumbViewModel(componentName, openComponent, true));
  }

  private void OnOpenSystemChanged(object? sender, OpenSystemChangedEventArgs args)
  {
    FollowComponentIdChange(args.IdChange);
    DropLevelsOfRemovedComponents();
    RebuildBreadcrumbs();
    OnPropertyChanged(nameof(StatusText));
    OnPropertyChanged(nameof(CodeLocationText));
  }
}
