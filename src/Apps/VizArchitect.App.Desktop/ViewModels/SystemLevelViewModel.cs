using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The System level of the map: a box per component, and the component commands.
/// </summary>
public partial class SystemLevelViewModel : MapLevelViewModel
{
  private readonly IDialogService dialogs;
  private readonly Action<ItemId> openComponent;

  /// <summary>
  /// Creates the System level of the open system's map.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="dialogs">Asks the user things.</param>
  /// <param name="openComponent">Shows a component's level.</param>
  public SystemLevelViewModel(OpenSystem openSystem, IDialogService dialogs, Action<ItemId> openComponent)
    : base(openSystem)
  {
    this.dialogs = dialogs;
    this.openComponent = openComponent;

    MapMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.AddComponent, AddComponentCommand),
    };
    BoxMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.Open, OpenSelectedComponentCommand),
      new MapMenuItemViewModel(MapText.EditComponent, EditComponentCommand),
      new MapMenuItemViewModel(MapText.RenameComponent, RenameComponentCommand),
      new MapMenuItemViewModel(MapText.RemoveComponent, RemoveComponentCommand),
    };

    Reload(null);
  }

  /// <inheritdoc />
  public override IReadOnlyList<MapMenuItemViewModel> MapMenuItems { get; }

  /// <inheritdoc />
  public override IReadOnlyList<MapMenuItemViewModel> BoxMenuItems { get; }

  /// <inheritdoc />
  public override string EmptyHint => MapText.EmptySystemHint;

  /// <inheritdoc />
  public override int Depth => 0;

  /// <inheritdoc />
  public override IRelayCommand<MapBoxViewModel?> OpenBoxCommand => OpenComponentCommand;

  /// <inheritdoc />
  public override IAsyncRelayCommand RemoveSelectedCommand => RemoveComponentCommand;

  /// <inheritdoc />
  protected override void Reload(ISystemChange? change)
  {
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel>();
    foreach (Component component in OpenSystem.System.Components)
    {
      string? previousKey = PreviousKeyOf(component, change);
      boxes.Add(new MapBoxViewModel(component.Id, component.Name, previousKey));
    }

    ReplaceBoxes(boxes);
  }

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    OpenSelectedComponentCommand.NotifyCanExecuteChanged();
    EditComponentCommand.NotifyCanExecuteChanged();
    RenameComponentCommand.NotifyCanExecuteChanged();
    RemoveComponentCommand.NotifyCanExecuteChanged();
  }

  [RelayCommand]
  private async Task AddComponent()
  {
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForAdd(OpenSystem);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand]
  private void OpenComponent(MapBoxViewModel? box)
  {
    if (box is null)
    {
      return;
    }

    openComponent(box.Id);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private void OpenSelectedComponent() => OpenComponent(SelectedBox);

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task EditComponent()
  {
    Component component = SelectedComponent();
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForEdit(OpenSystem, component);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task RenameComponent()
  {
    Component component = SelectedComponent();
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(OpenSystem, component);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task RemoveComponent()
  {
    Component component = SelectedComponent();
    string question = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveComponentQuestionFormat, component.Name);
    bool isConfirmed = await dialogs.Confirm(DialogText.RemoveComponentTitle, question, DialogText.Remove);
    if (!isConfirmed)
    {
      return;
    }

    OpenSystem.Apply(new RemoveComponentChange(component.Id));
  }

  // A component whose ID just changed gets a new box key; the map keeps it where it was by its
  // previous key.
  private static string? PreviousKeyOf(Component component, ISystemChange? change)
  {
    EditComponentChange? edit = change as EditComponentChange;
    if (edit is null)
    {
      return null;
    }

    bool isThisComponent = edit.Id == component.Id;
    bool hasIdChanged = edit.CurrentId != edit.Id;
    if (!isThisComponent || !hasIdChanged)
    {
      return null;
    }

    return edit.CurrentId.Value;
  }

  private bool HasSelectedBox() => SelectedBox is not null;

  private Component SelectedComponent()
  {
    ItemId selectedId = SelectedBox!.Id;
    return OpenSystem.System.Components.Single(component => component.Id == selectedId);
  }
}
