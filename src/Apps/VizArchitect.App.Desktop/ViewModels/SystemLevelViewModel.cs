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
  public SystemLevelViewModel(IOpenSystem openSystem, IDialogService dialogs, Action<ItemId> openComponent)
    : base(openSystem, dialogs)
  {
    this.openComponent = openComponent;

    MapMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.AddComponent, AddComponentCommand),
    };
    LevelBoxMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.Open, OpenSelectedComponentCommand),
      new MapMenuItemViewModel(MapText.EditComponent, EditComponentCommand),
      new MapMenuItemViewModel(MapText.RenameComponent, RenameComponentCommand),
      HideMenuItem(),
      ShowConnectionsToMenuItem(),
      ShowConnectionsFromMenuItem(),
      new MapMenuItemViewModel(MapText.RemoveComponent, RemoveComponentCommand),
    };

    Reload(null);
  }

  /// <inheritdoc />
  public override IReadOnlyList<MapMenuItemViewModel> MapMenuItems { get; }

  /// <inheritdoc />
  protected override IReadOnlyList<MapMenuItemViewModel> LevelBoxMenuItems { get; }

  /// <inheritdoc />
  public override string EmptyHint => MapText.EmptySystemHint;

  /// <inheritdoc />
  public override int Depth => 1;

  /// <inheritdoc />
  public override IRelayCommand<MapBoxViewModel?> OpenBoxCommand => OpenComponentCommand;

  /// <inheritdoc />
  public override IAsyncRelayCommand RemoveSelectedCommand => RemoveComponentCommand;

  /// <inheritdoc />
  protected override PlanItemRef? PlanItemOf(MapBoxViewModel box) => PlanItemRef.ForComponent(box.Id!);

  /// <inheritdoc />
  protected override void Reload(ItemIdChange? idChange)
  {
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel>();
    foreach (ComponentDto component in OpenSystem.Current.Components)
    {
      string? previousKey = PreviousKeyOf(component, idChange);
      boxes.Add(new MapBoxViewModel(component.Id, component.Name, previousKey, planStatus: component.PlanStatus));
    }

    ReplaceBoxes(boxes);
    ReplaceLines(CodeLinesBetweenComponents());
  }

  /// <inheritdoc />
  /// <remarks>Show Breakdown on a "references code in" line.</remarks>
  protected override IReadOnlyList<MapMenuItemViewModel> LevelLineMenuItems => BreakdownMenuItems().ToList();

  // The "references code in" lines Core rolls up from the code links between components, drawn
  // between their boxes, which are keyed by the components' IDs.
  private IEnumerable<MapLineViewModel> CodeLinesBetweenComponents()
  {
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForSystem(), Array.Empty<CodeBoxRef>(), false);
    CodeMapDto map;
    try
    {
      map = OpenSystem.CodeMapFor(request);
    }
    catch (DomainRuleException)
    {
      return Array.Empty<MapLineViewModel>();
    }

    return map.Lines.Select(line => LineFor(line, KeyOfComponentBox));
  }

  private static string KeyOfComponentBox(CodeBoxRef box) => box.Owner.ComponentId!.Value;

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    OpenSelectedComponentCommand.NotifyCanExecuteChanged();
    EditComponentCommand.NotifyCanExecuteChanged();
    RenameComponentCommand.NotifyCanExecuteChanged();
    RemoveComponentCommand.NotifyCanExecuteChanged();
    AddComponentCommand.NotifyCanExecuteChanged();
  }

  [RelayCommand(CanExecute = nameof(CanAddComponent))]
  private async Task AddComponent()
  {
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForAdd(OpenSystem);
    await Dialogs.ShowDialog(dialog);
  }

  [RelayCommand]
  private void OpenComponent(MapBoxViewModel? box)
  {
    if (box is null)
    {
      return;
    }

    openComponent(box.Id!);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private void OpenSelectedComponent() => OpenComponent(SelectedBox);

  [RelayCommand(CanExecute = nameof(CanEditSelectedComponent))]
  private async Task EditComponent()
  {
    ComponentDto component = SelectedComponent();
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForEdit(OpenSystem, component);
    await Dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(CanEditSelectedComponent))]
  private async Task RenameComponent()
  {
    ComponentDto component = SelectedComponent();
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(OpenSystem, component);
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

    OpenSystem.RemoveComponent(component.Id);
  }

  // A component whose ID just changed gets a new box key; the map keeps it where it was by its
  // previous key.
  private static string? PreviousKeyOf(ComponentDto component, ItemIdChange? idChange)
  {
    if (idChange is not { Kind: ItemKind.Component } componentIdChange)
    {
      return null;
    }

    if (componentIdChange.Id != component.Id)
    {
      return null;
    }

    return componentIdChange.PreviousId.Value;
  }

  private bool HasSelectedBox() => SelectedBox is not null;

  private bool CanAddComponent() => CanEdit();

  private bool CanEditSelectedComponent() => HasSelectedBox() && CanEdit();

  private ComponentDto SelectedComponent()
  {
    ItemId selectedId = SelectedBox!.Id!;
    return OpenSystem.Current.Components.Single(component => component.Id == selectedId);
  }
}
