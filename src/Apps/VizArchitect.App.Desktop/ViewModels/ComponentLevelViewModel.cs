using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One component's level of the map: a box per build unit in it.
/// </summary>
public partial class ComponentLevelViewModel : MapLevelViewModel
{
  private readonly IDialogService dialogs;

  /// <summary>
  /// Creates the level of the component with the given ID.
  /// </summary>
  public ComponentLevelViewModel(OpenSystem openSystem, ItemId componentId, IDialogService dialogs)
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
  public override string EmptyHint => MapText.EmptyComponentHint;

  /// <inheritdoc />
  public override int Depth => 1;

  /// <inheritdoc />
  public override IRelayCommand<MapBoxViewModel?> OpenBoxCommand => OpenBuildUnitCommand;

  /// <inheritdoc />
  public override IAsyncRelayCommand RemoveSelectedCommand => RemoveBuildUnitCommand;

  /// <summary>
  /// Keeps showing the component after its ID changed to <paramref name="newId"/>.
  /// </summary>
  public void FollowIdChange(ItemId newId)
  {
    ComponentId = newId;
    Reload(null);
  }

  /// <inheritdoc />
  protected override void Reload(ISystemChange? change)
  {
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel>();
    foreach (BuildUnit buildUnit in BuildUnits())
    {
      string? previousKey = PreviousKeyOf(buildUnit, change);
      boxes.Add(new MapBoxViewModel(buildUnit.Id, buildUnit.Name, previousKey));
    }

    ReplaceBoxes(boxes);
  }

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    EditBuildUnitCommand.NotifyCanExecuteChanged();
    RenameBuildUnitCommand.NotifyCanExecuteChanged();
    EditCodeCommand.NotifyCanExecuteChanged();
    RemoveBuildUnitCommand.NotifyCanExecuteChanged();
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
    BuildUnit buildUnit = SelectedBuildUnit();
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForEdit(OpenSystem, buildUnit, dialogs);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task RenameBuildUnit()
  {
    BuildUnit buildUnit = SelectedBuildUnit();
    RenameBuildUnitDialogViewModel dialog = new RenameBuildUnitDialogViewModel(OpenSystem, buildUnit);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task EditCode()
  {
    BuildUnit buildUnit = SelectedBuildUnit();
    CodePathDialogViewModel dialog = new CodePathDialogViewModel(OpenSystem, buildUnit, dialogs);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task RemoveBuildUnit()
  {
    BuildUnit buildUnit = SelectedBuildUnit();
    string question = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveBuildUnitQuestionFormat, buildUnit.Name);
    bool isConfirmed = await dialogs.Confirm(DialogText.RemoveBuildUnitTitle, question, DialogText.Remove);
    if (!isConfirmed)
    {
      return;
    }

    OpenSystem.Apply(new RemoveBuildUnitChange(ComponentId, buildUnit.Id));
  }

  private static bool CanOpenBuildUnit(MapBoxViewModel? box) => false;

  // A build unit whose ID just changed gets a new box key; the map keeps it where it was by its
  // previous key.
  private static string? PreviousKeyOf(BuildUnit buildUnit, ISystemChange? change)
  {
    EditBuildUnitChange? edit = change as EditBuildUnitChange;
    if (edit is null)
    {
      return null;
    }

    bool isThisBuildUnit = edit.ComponentId == buildUnit.ComponentId && edit.Id == buildUnit.Id;
    bool hasIdChanged = edit.CurrentId != edit.Id;
    if (!isThisBuildUnit || !hasIdChanged)
    {
      return null;
    }

    return edit.CurrentId.Value;
  }

  private bool HasSelectedBox() => SelectedBox is not null;

  private BuildUnit SelectedBuildUnit()
  {
    ItemId selectedId = SelectedBox!.Id;
    return BuildUnits().Single(buildUnit => buildUnit.Id == selectedId);
  }

  private IReadOnlyList<BuildUnit> BuildUnits()
  {
    Component? component = OpenSystem.System.Components.FirstOrDefault(candidate => candidate.Id == ComponentId);
    if (component is null)
    {
      return Array.Empty<BuildUnit>();
    }

    return component.BuildUnits;
  }
}
