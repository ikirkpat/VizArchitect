using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The System level of the map: a box per component, the regions they're placed in, and the
/// component commands.
/// </summary>
public partial class SystemLevelViewModel : MapLevelViewModel
{
  private readonly Action<ItemId> openComponent;
  private readonly Func<CodeShowOptions> showOptions;
  private readonly NodeMenus nodeMenus;

  /// <summary>
  /// Creates the System level of the open system's map.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="dialogs">Asks the user things.</param>
  /// <param name="openComponent">Shows a component's level.</param>
  /// <param name="activity">Runs the level's slow work, with the map busy meanwhile.</param>
  /// <param name="showOptions">What the View menu says to show: regions; null for what it starts with.</param>
  public SystemLevelViewModel(
    IOpenSystem openSystem,
    IDialogService dialogs,
    Action<ItemId> openComponent,
    MapActivity activity,
    Func<CodeShowOptions>? showOptions = null)
    : base(openSystem, dialogs, activity)
  {
    this.openComponent = openComponent;
    this.showOptions = showOptions ?? (() => CodeShowOptions.Default);

    nodeMenus = new NodeMenus(openSystem, dialogs, activity, SelectedComponent, SelectedComponent, CanEdit, CanEdit);

    LevelMapMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.AddComponent, AddComponentCommand),
    };
    List<MapMenuItemViewModel> boxMenuItems = new List<MapMenuItemViewModel>
    {
      new MapMenuItemViewModel(MapText.Open, OpenSelectedComponentCommand),
      OpenInNewTabMenuItem(),
      SplitToNewWindowMenuItem(),
    };
    boxMenuItems.AddRange(nodeMenus.ComponentEditItems());
    boxMenuItems.Add(HideMenuItem());
    boxMenuItems.Add(ShowConnectionsToMenuItem());
    boxMenuItems.Add(ShowConnectionsFromMenuItem());
    boxMenuItems.Add(nodeMenus.ComponentRemoveItem());
    LevelBoxMenuItems = boxMenuItems;

    RequestReload();
  }

  /// <summary>Edits the selected component in a dialog.</summary>
  public IAsyncRelayCommand EditComponentCommand => nodeMenus.EditComponentCommand;

  /// <summary>Renames the selected component in a dialog.</summary>
  public IAsyncRelayCommand RenameComponentCommand => nodeMenus.RenameComponentCommand;

  /// <summary>Removes the selected component, after asking.</summary>
  public IAsyncRelayCommand RemoveComponentCommand => nodeMenus.RemoveComponentCommand;

  /// <inheritdoc />
  protected override IReadOnlyList<MapMenuItemViewModel> LevelMapMenuItems { get; }

  /// <inheritdoc />
  /// <remarks>The open system.</remarks>
  protected override ThreadViewRef ThreadView => new ThreadViewRef(PlanItemRef.ForSystem(OpenSystem.Current.Id));

  /// <inheritdoc />
  protected override IReadOnlyList<MapMenuItemViewModel> LevelBoxMenuItems { get; }

  /// <inheritdoc />
  public override string EmptyHint => MapText.EmptySystemHint;

  /// <inheritdoc />
  public override CodeScopeRef? ScopeRef => CodeScopeRef.ForSystem();

  /// <inheritdoc />
  public override int Depth => 1;

  /// <inheritdoc />
  protected override CodeBoxRef? RegionItemOf(MapBoxViewModel box)
  {
    return box.Id is ItemId id ? CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(id)) : base.RegionItemOf(box);
  }

  /// <inheritdoc />
  protected override IAsyncRelayCommand RemoveOneCommand => RemoveComponentCommand;

  /// <inheritdoc />
  protected override PlanItemRef? PlanItemOf(MapBoxViewModel box)
  {
    return box.Node is CodeBoxRef region ? PlanItemRefs.OfCodeBox(region, null) : PlanItemRef.ForComponent(box.Id!);
  }

  /// <inheritdoc />
  protected override PlanItemRef? RemoveRefOf(MapBoxViewModel box) => PlanItemRef.ForComponent(box.Id!);

  /// <inheritdoc />
  protected override Task ReloadAsync(IReadOnlyList<ItemIdChange> idChanges)
  {
    CodeMapDto codeMap = SystemCodeMap();
    Dictionary<string, DiffMarksDto> diffMarksByKey = DiffMarksOfComponentBoxes(codeMap);

    List<MapBoxViewModel> boxes = new List<MapBoxViewModel>();
    foreach (ComponentDto component in OpenSystem.Current.Components)
    {
      string? previousKey = PreviousKeyOf(idChanges, ItemKind.Component, null, component.Id);
      DiffMarksDto diffMarks = diffMarksByKey.GetValueOrDefault(component.Id.Value);

      MapBoxViewModel box = new MapBoxViewModel(
        component.Id,
        component.Name,
        previousKey,
        planStatus: component.PlanStatus,
        diffMarks: diffMarks);

      boxes.Add(box);
    }

    ReplaceBoxes(PlacedInRegions(codeMap, idChanges, boxes, KeyOfBox));
    ReplaceLines(codeMap.Lines.Select(line => LineFor(line, KeyOfBox)));
    return Task.CompletedTask;
  }

  // The Show Only Diffs marks of each component box on the system's code map, by its key.
  private static Dictionary<string, DiffMarksDto> DiffMarksOfComponentBoxes(CodeMapDto codeMap)
  {
    return codeMap.Boxes
      .SelectMany(ItemsIn)
      .Where(box => box.Ref.Owner.ComponentId is not null)
      .ToDictionary(box => KeyOfBox(box.Ref), box => box.DiffMarks);
  }

  /// <inheritdoc />
  /// <remarks>Show Breakdown on a "references code in" line.</remarks>
  protected override IReadOnlyList<MapMenuItemViewModel> LevelLineMenuItems => BreakdownMenuItems().ToList();

  // The System level as Core works it out: the "references code in" lines it rolls up from the
  // code links between components, the regions components are placed in, and, under a plan, which
  // component boxes Diffs Only hides.
  private CodeMapDto SystemCodeMap()
  {
    bool showsRegions = showOptions().ShowsRegions;
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForSystem(), Array.Empty<CodeBoxRef>(), false, Collapsed: Collapsed.ToList(), ShowsRegions: showsRegions);
    return CodeMapOrEmpty(request);
  }

  // A component's box is named by its ID, a region's by its code box.
  private static string KeyOfBox(CodeBoxRef box) => box.Owner.ComponentId?.Value ?? MapBoxViewModel.KeyOf(box);

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    OpenSelectedComponentCommand.NotifyCanExecuteChanged();
    NotifyCanOpenBoxChanged();
    nodeMenus.NotifyCanExecuteChanged();
    AddComponentCommand.NotifyCanExecuteChanged();
  }

  [RelayCommand(CanExecute = nameof(CanAddComponent))]
  private async Task AddComponent()
  {
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForAdd(OpenSystem);
    dialog.Activity = Activity;
    await Dialogs.ShowDialog(dialog);
  }

  /// <inheritdoc />
  protected override void OpenBox(MapBoxViewModel? box, OpenWay way)
  {
    if (box?.Id is not ItemId componentId)
    {
      return;
    }

    MapPlace place = MapPlace.ForComponent(componentId);
    OpenAt(place, way, () => openComponent(componentId));
  }

  /// <inheritdoc />
  protected override bool CanOpenBox(MapBoxViewModel? box) => box is not null;

  [RelayCommand(CanExecute = nameof(CanActOnSelectedBox))]
  private void OpenSelectedComponent() => OpenSelected(OpenWay.InPlace);

  private bool CanActOnSelectedBox() => Selection.SingleBox is { IsRegion: false } && !IsBusy;

  private bool CanAddComponent() => CanEdit();

  private CodeOwnerRef? SelectedComponent() => Selection.SingleBox?.Id is ItemId id ? CodeOwnerRef.ForComponent(id) : null;
}
