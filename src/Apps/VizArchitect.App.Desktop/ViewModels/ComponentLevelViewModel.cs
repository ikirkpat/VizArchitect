using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One component's level of the map: a box per build unit in it, and a line per link between them.
/// </summary>
public partial class ComponentLevelViewModel : MapLevelViewModel
{
  private readonly IDialogService dialogs;

  /// <summary>
  /// Creates the level of the component with the given ID.
  /// </summary>
  public ComponentLevelViewModel(IOpenSystem openSystem, ItemId componentId, IDialogService dialogs)
    : base(openSystem)
  {
    ComponentId = componentId;
    this.dialogs = dialogs;

    MapMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.AddBuildUnit, AddBuildUnitCommand),
    };
    BoxMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.EditBuildUnit, EditBuildUnitCommand),
      new MapMenuItemViewModel(MapText.RenameBuildUnit, RenameBuildUnitCommand),
      new MapMenuItemViewModel(MapText.EditCode, EditCodeCommand),
      new MapMenuItemViewModel(MapText.RemoveBuildUnit, RemoveBuildUnitCommand),
    };
    LineMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.RemoveIntegration, RemoveIntegrationCommand),
    };

    Reload(null);
  }

  /// <summary>
  /// The ID of the component shown.
  /// </summary>
  public ItemId ComponentId { get; private set; }

  /// <inheritdoc />
  public override IReadOnlyList<MapMenuItemViewModel> MapMenuItems { get; }

  /// <inheritdoc />
  public override IReadOnlyList<MapMenuItemViewModel> BoxMenuItems { get; }

  /// <inheritdoc />
  public override IReadOnlyList<MapMenuItemViewModel> LineMenuItems { get; }

  /// <inheritdoc />
  public override string EmptyHint => MapText.EmptyComponentHint;

  /// <inheritdoc />
  public override int Depth => 1;

  /// <inheritdoc />
  public override IRelayCommand<MapBoxViewModel?> OpenBoxCommand => OpenBuildUnitCommand;

  /// <inheritdoc />
  public override IAsyncRelayCommand RemoveSelectedCommand => RemoveSelectedItemCommand;

  /// <inheritdoc />
  public override IReadOnlyList<SourcePointDto> SourcePointsOf(MapBoxViewModel box)
  {
    return OpenSystem.SourcePointsOn(ItemKind.BuildUnit);
  }

  /// <inheritdoc />
  public override void StartLinking(MapBoxViewModel box, SourcePointDto sourcePoint)
  {
    SelectedBox = box;
    LinkTargetsDto targets = OpenSystem.LinkTargetsFor(ComponentId, box.Id, sourcePoint.Id);
    Linking = new LinkingViewModel(box, sourcePoint, targets);
  }

  /// <inheritdoc />
  public override async Task FinishLinkingOn(MapBoxViewModel box)
  {
    LinkingViewModel? linking = Linking;
    if (linking is null)
    {
      return;
    }

    LinkTargetDto? verdict = linking.VerdictFor(box);
    if (verdict is null)
    {
      return;
    }

    CancelLinking();
    if (verdict.Value.Pair is not LinkPairDto pair)
    {
      return;
    }

    IntegrationRef link = LinkFrom(linking, box.Id, pair);
    await AddLink(link);
  }

  /// <inheritdoc />
  public override async Task FinishLinkingInEmptySpace()
  {
    LinkingViewModel? linking = Linking;
    if (linking is null)
    {
      return;
    }

    CancelLinking();
    if (linking.Targets.Pairs.Count == 0)
    {
      return;
    }

    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(OpenSystem, ComponentId, dialogs);
    bool isAdded = await dialogs.ShowDialog(dialog);
    if (!isAdded || dialog.AddedId is null)
    {
      return;
    }

    LinkPairDto firstPair = linking.Targets.Pairs[0];
    IntegrationRef link = LinkFrom(linking, dialog.AddedId, firstPair);
    await AddLink(link);
  }

  /// <summary>
  /// Keeps showing the component after its ID changed to <paramref name="newId"/>.
  /// </summary>
  public void FollowIdChange(ItemId newId)
  {
    ComponentId = newId;
    Reload(null);
  }

  /// <inheritdoc />
  protected override void Reload(ItemIdChange? idChange)
  {
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel>();
    foreach (BuildUnitDto buildUnit in BuildUnits())
    {
      string? previousKey = PreviousKeyOf(buildUnit, idChange);
      boxes.Add(new MapBoxViewModel(buildUnit.Id, buildUnit.Name, previousKey));
    }

    ReplaceBoxes(boxes);
    ReplaceLines(LinesInThisComponent());
  }

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    EditBuildUnitCommand.NotifyCanExecuteChanged();
    RenameBuildUnitCommand.NotifyCanExecuteChanged();
    EditCodeCommand.NotifyCanExecuteChanged();
    RemoveBuildUnitCommand.NotifyCanExecuteChanged();
    RemoveIntegrationCommand.NotifyCanExecuteChanged();
    RemoveSelectedItemCommand.NotifyCanExecuteChanged();
  }

  [RelayCommand]
  private async Task AddBuildUnit()
  {
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(OpenSystem, ComponentId, dialogs);
    await dialogs.ShowDialog(dialog);
  }

  // Nothing is shown below a build unit yet.
  [RelayCommand(CanExecute = nameof(CanOpenBuildUnit))]
  private void OpenBuildUnit(MapBoxViewModel? box)
  {
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task EditBuildUnit()
  {
    BuildUnitDto buildUnit = SelectedBuildUnit();
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForEdit(OpenSystem, buildUnit, dialogs);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task RenameBuildUnit()
  {
    BuildUnitDto buildUnit = SelectedBuildUnit();
    RenameBuildUnitDialogViewModel dialog = new RenameBuildUnitDialogViewModel(OpenSystem, buildUnit);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task EditCode()
  {
    BuildUnitDto buildUnit = SelectedBuildUnit();
    CodePathDialogViewModel dialog = new CodePathDialogViewModel(OpenSystem, buildUnit, dialogs);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(CanRemoveSelected))]
  private async Task RemoveBuildUnit()
  {
    BuildUnitDto buildUnit = SelectedBuildUnit();
    string question = RemoveQuestionFor(buildUnit);
    bool isConfirmed = await dialogs.Confirm(DialogText.RemoveBuildUnitTitle, question, DialogText.Remove);
    if (!isConfirmed)
    {
      return;
    }

    OpenSystem.RemoveBuildUnit(ComponentId, buildUnit.Id);
  }

  // Delete and Backspace remove whichever is selected: a line straight away, a build unit after
  // asking.
  [RelayCommand(CanExecute = nameof(CanRemoveSelectedItem))]
  private async Task RemoveSelectedItem()
  {
    if (SelectedLine is not null)
    {
      await RemoveIntegration();
      return;
    }

    await RemoveBuildUnit();
  }

  [RelayCommand(CanExecute = nameof(HasSelectedLine))]
  private async Task RemoveIntegration()
  {
    IntegrationRef link = SelectedLine!.Link;

    try
    {
      OpenSystem.RemoveIntegration(link);
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
    }
  }

  // The remove question names the build unit and, if it has links either way, says how many of
  // each pattern go with it.
  private string RemoveQuestionFor(BuildUnitDto buildUnit)
  {
    List<IntegrationDto> links = OpenSystem.Current.Integrations
      .Where(integration => Touches(integration.Link, buildUnit.Id))
      .ToList();

    if (links.Count == 0)
    {
      return string.Format(CultureInfo.CurrentCulture, DialogText.RemoveBuildUnitQuestionFormat, buildUnit.Name);
    }

    string heading = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveBuildUnitWithLinksQuestionFormat, buildUnit.Name);
    List<string> lines = new List<string> { heading };

    foreach (IGrouping<string, IntegrationDto> pattern in links.GroupBy(link => link.PatternName))
    {
      int count = pattern.Count();
      lines.Add(string.Format(CultureInfo.CurrentCulture, DialogText.LinkCountLineFormat, pattern.Key, count));
    }

    return string.Join(Environment.NewLine, lines);
  }

  private bool Touches(IntegrationRef link, ItemId buildUnitId)
  {
    bool isSource = link.SourceComponentId == ComponentId && link.SourceBuildUnitId == buildUnitId;
    bool isTarget = link.TargetComponentId == ComponentId && link.TargetBuildUnitId == buildUnitId;
    return isSource || isTarget;
  }

  private static bool CanOpenBuildUnit(MapBoxViewModel? box) => false;

  // A build unit whose ID just changed gets a new box key; the map keeps it where it was by its
  // previous key.
  private static string? PreviousKeyOf(BuildUnitDto buildUnit, ItemIdChange? idChange)
  {
    if (idChange is not { Kind: ItemKind.BuildUnit } buildUnitIdChange)
    {
      return null;
    }

    bool isInThisComponent = buildUnitIdChange.ComponentId == buildUnit.ComponentId;
    bool isThisBuildUnit = buildUnitIdChange.Id == buildUnit.Id;
    if (!isInThisComponent || !isThisBuildUnit)
    {
      return null;
    }

    return buildUnitIdChange.PreviousId.Value;
  }

  private bool HasSelectedBox() => SelectedBox is not null;

  private bool CanRemoveSelected() => SelectedBox is not null && Linking is null;

  private bool HasSelectedLine() => SelectedLine is not null;

  private bool CanRemoveSelectedItem()
  {
    bool hasSelection = SelectedBox is not null || SelectedLine is not null;
    return hasSelection && Linking is null;
  }

  private BuildUnitDto SelectedBuildUnit()
  {
    ItemId selectedId = SelectedBox!.Id;
    return BuildUnits().Single(buildUnit => buildUnit.Id == selectedId);
  }

  private IntegrationRef LinkFrom(LinkingViewModel linking, ItemId targetId, LinkPairDto pair)
  {
    return new IntegrationRef(
      ComponentId,
      linking.Source.Id,
      linking.SourcePoint.Id,
      ComponentId,
      targetId,
      pair.TargetPointId,
      pair.PatternId);
  }

  private async Task AddLink(IntegrationRef link)
  {
    try
    {
      OpenSystem.AddIntegration(link);
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
    }
  }

  private IEnumerable<MapLineViewModel> LinesInThisComponent()
  {
    return OpenSystem.Current.Integrations
      .Where(integration => integration.Link.SourceComponentId == ComponentId)
      .Select(LineFor);
  }

  private static MapLineViewModel LineFor(IntegrationDto integration)
  {
    IntegrationRef link = integration.Link;
    string sourceKey = link.SourceBuildUnitId.Value;
    string targetKey = link.TargetBuildUnitId.Value;
    return new MapLineViewModel(link, sourceKey, targetKey, integration.PatternName);
  }

  private IReadOnlyList<BuildUnitDto> BuildUnits()
  {
    ComponentDto? component = OpenSystem.Current.Components.FirstOrDefault(candidate => candidate.Id == ComponentId);
    if (component is null)
    {
      return Array.Empty<BuildUnitDto>();
    }

    return component.BuildUnits;
  }
}
