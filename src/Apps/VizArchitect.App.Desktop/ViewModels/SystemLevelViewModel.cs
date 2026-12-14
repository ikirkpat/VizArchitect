using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The System level of the map: a box per component, and the component commands.
/// </summary>
public partial class SystemLevelViewModel : MapLevelViewModel
{
  private readonly Action<ItemId> openComponent;

  /// <summary>
  /// Creates the System level of the open system's map.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="dialogs">Asks the user things.</param>
  /// <param name="openComponent">Shows a component's level.</param>
  /// <param name="activity">Runs the level's slow work, with the map busy meanwhile.</param>
  public SystemLevelViewModel(IOpenSystem openSystem, IDialogService dialogs, Action<ItemId> openComponent, MapActivity activity)
    : base(openSystem, dialogs, activity)
  {
    this.openComponent = openComponent;

    LevelMapMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.AddComponent, AddComponentCommand),
    };
    LevelBoxMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.Open, OpenSelectedComponentCommand),
      OpenInNewTabMenuItem(),
      SplitToNewWindowMenuItem(),
      new MapMenuItemViewModel(MapText.EditComponent, EditComponentCommand),
      new MapMenuItemViewModel(MapText.RenameComponent, RenameComponentCommand),
      HideMenuItem(),
      ShowConnectionsToMenuItem(),
      ShowConnectionsFromMenuItem(),
      new MapMenuItemViewModel(MapText.RemoveComponent, RemoveComponentCommand),
    };

    RequestReload();
  }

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
  public override int Depth => 1;

  /// <inheritdoc />
  protected override IAsyncRelayCommand RemoveOneCommand => RemoveComponentCommand;

  /// <inheritdoc />
  protected override PlanItemRef? PlanItemOf(MapBoxViewModel box) => PlanItemRef.ForComponent(box.Id!);

  /// <inheritdoc />
  /// <remarks>Every box on the system's level is a component.</remarks>
  protected override PlanItemRef? RemoveRefOf(MapBoxViewModel box) => PlanItemRef.ForComponent(box.Id!);

  /// <inheritdoc />
  protected override Task ReloadAsync(IReadOnlyList<ItemIdChange> idChanges)
  {
    CodeMapDto codeMap = SystemCodeMap();
    HashSet<string> outsideDiffs = ComponentKeysWhere(codeMap, box => box.IsOutsideDiffs);
    HashSet<string> outsidePrimaryDiffs = ComponentKeysWhere(codeMap, box => box.IsOutsidePrimaryDiffs);

    List<MapBoxViewModel> boxes = new List<MapBoxViewModel>();
    foreach (ComponentDto component in OpenSystem.Current.Components)
    {
      string? previousKey = PreviousKeyOf(idChanges, ItemKind.Component, null, component.Id);
      bool isOutsideDiffs = outsideDiffs.Contains(component.Id.Value);
      bool isOutsidePrimaryDiffs = outsidePrimaryDiffs.Contains(component.Id.Value);

      MapBoxViewModel box = new MapBoxViewModel(
        component.Id,
        component.Name,
        previousKey,
        planStatus: component.PlanStatus,
        isOutsideDiffs: isOutsideDiffs,
        isOutsidePrimaryDiffs: isOutsidePrimaryDiffs);

      boxes.Add(box);
    }

    ReplaceBoxes(boxes);
    ReplaceLines(codeMap.Lines.Select(line => LineFor(line, KeyOfComponentBox)));
    return Task.CompletedTask;
  }
  // The keys of the component boxes on the system's code map that a Diffs Only mark is set on.
  private static HashSet<string> ComponentKeysWhere(CodeMapDto codeMap, Func<CodeBoxDto, bool> isMarked)
  {
    return codeMap.Boxes
      .Where(box => isMarked(box) && box.Ref.Owner.ComponentId is not null)
      .Select(box => KeyOfComponentBox(box.Ref))
      .ToHashSet();
  }


  /// <inheritdoc />
  /// <remarks>Show Breakdown on a "references code in" line.</remarks>
  protected override IReadOnlyList<MapMenuItemViewModel> LevelLineMenuItems => BreakdownMenuItems().ToList();

  // The System level as Core works it out: the "references code in" lines it rolls up from the
  // code links between components, and, under a plan, which component boxes Diffs Only hides.
  // Empty when Core refuses it.
  private CodeMapDto SystemCodeMap()
  {
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForSystem(), Array.Empty<CodeBoxRef>(), false);
    try
    {
      return OpenSystem.CodeMapFor(request);
    }
    catch (DomainRuleException)
    {
      return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
    }
  }

  private static string KeyOfComponentBox(CodeBoxRef box) => box.Owner.ComponentId!.Value;

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    OpenSelectedComponentCommand.NotifyCanExecuteChanged();
    NotifyCanOpenBoxChanged();
    EditComponentCommand.NotifyCanExecuteChanged();
    RenameComponentCommand.NotifyCanExecuteChanged();
    RemoveComponentCommand.NotifyCanExecuteChanged();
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

  [RelayCommand(CanExecute = nameof(CanEditSelectedComponent))]
  private async Task EditComponent()
  {
    ComponentDto component = SelectedComponent();
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForEdit(OpenSystem, component);
    dialog.Activity = Activity;
    await Dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(CanEditSelectedComponent))]
  private async Task RenameComponent()
  {
    ComponentDto component = SelectedComponent();
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(OpenSystem, component);
    dialog.Activity = Activity;
    await Dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(CanEditSelectedComponent))]
  private async Task RemoveComponent()
  {
    ComponentDto component = SelectedComponent();
    string question = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveComponentQuestionFormat, component.Name);
    bool isConfirmed = await Dialogs.Confirm(DialogText.RemoveComponentTitle, question, DialogText.Remove);
    if (!isConfirmed)
    {
      return;
    }

    await Activity.WriteInBackground(() => OpenSystem.RemoveComponent(component.Id));
  }

  private bool CanActOnSelectedBox() => Selection.SingleBox is not null && !IsBusy;

  private bool CanAddComponent() => CanEdit();

  private bool CanEditSelectedComponent() => CanActOnSelectedBox() && CanEdit();

  private ComponentDto SelectedComponent()
  {
    ItemId selectedId = Selection.SingleBox!.Id!;
    return OpenSystem.Current.Components.Single(component => component.Id == selectedId);
  }
}
