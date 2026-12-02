using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The world view, the top level of the map: a box for the open system, a gray box per external
/// system it talks to, and a line per link between them. Only the open system's box can be opened.
/// </summary>
public partial class WorldLevelViewModel : MapLevelViewModel
{
  private readonly Action showSystemLevel;
  private readonly IReadOnlyList<MapMenuItemViewModel> openSystemMenuItems;
  private readonly IReadOnlyList<MapMenuItemViewModel> externalSystemMenuItems;
  private IReadOnlyList<MapMenuItemViewModel> boxMenuItems = Array.Empty<MapMenuItemViewModel>();

  /// <summary>
  /// Creates the world view of the open system.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="dialogs">Asks the user things.</param>
  /// <param name="showSystemLevel">Shows the open system's own level.</param>
  public WorldLevelViewModel(IOpenSystem openSystem, IDialogService dialogs, Action showSystemLevel)
    : base(openSystem, dialogs)
  {
    this.showSystemLevel = showSystemLevel;

    MapMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.AddExternalSystem, AddExternalSystemCommand),
    };
    openSystemMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.Open, OpenSelectedSystemCommand),
      HideMenuItem(),
      ShowConnectionsToMenuItem(),
      ShowConnectionsFromMenuItem(),
    };
    externalSystemMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.EditExternalSystem, EditExternalSystemCommand),
      new MapMenuItemViewModel(MapText.RenameExternalSystem, RenameExternalSystemCommand),
      HideMenuItem(),
      ShowConnectionsToMenuItem(),
      ShowConnectionsFromMenuItem(),
      new MapMenuItemViewModel(MapText.RemoveExternalSystem, RemoveExternalSystemCommand),
    };
    LevelLineMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.RemoveIntegration, RemoveIntegrationCommand),
    };

    Reload(null);
  }

  /// <inheritdoc />
  public override IReadOnlyList<MapMenuItemViewModel> MapMenuItems { get; }

  /// <summary>
  /// The entries of the menu for the selected box: Open for the open system's box; Edit, Rename and
  /// Remove for an external system's.
  /// </summary>
  protected override IReadOnlyList<MapMenuItemViewModel> LevelBoxMenuItems => boxMenuItems;

  /// <inheritdoc />
  protected override IReadOnlyList<MapMenuItemViewModel> LevelLineMenuItems { get; }

  /// <inheritdoc />
  public override string EmptyHint => MapText.EmptyWorldHint;

  /// <inheritdoc />
  public override int Depth => 0;

  /// <inheritdoc />
  public override IRelayCommand<MapBoxViewModel?> OpenBoxCommand => OpenSystemBoxCommand;

  /// <inheritdoc />
  public override IAsyncRelayCommand RemoveSelectedCommand => RemoveSelectedItemCommand;

  /// <inheritdoc />
  protected override IReadOnlyList<SourcePointDto> ItemSourcePointsOf(MapBoxViewModel box)
  {
    ItemKind kind = KindOf(box);
    return OpenSystem.SourcePointsOn(kind);
  }

  /// <inheritdoc />
  protected override LinkEndRef LinkEndOf(MapBoxViewModel box)
  {
    if (box.Ownership == BoxOwnership.External)
    {
      return LinkEndRef.ForExternalSystem(box.Id!);
    }

    return LinkEndRef.ForSystem(box.Id!);
  }

  /// <inheritdoc />
  protected override async Task<LinkEndRef?> AddItemForLink()
  {
    ExternalSystemDialogViewModel dialog = ExternalSystemDialogViewModel.ForAdd(OpenSystem);
    bool isAdded = await Dialogs.ShowDialog(dialog);
    if (!isAdded || dialog.AddedId is null)
    {
      return null;
    }

    return LinkEndRef.ForExternalSystem(dialog.AddedId);
  }

  /// <inheritdoc />
  protected override PlanItemRef? PlanItemOf(MapBoxViewModel box)
  {
    if (box.Id == OpenSystem.Current.Id)
    {
      return PlanItemRef.ForSystem(box.Id!);
    }

    return PlanItemRef.ForExternalSystem(box.Id!);
  }

  /// <inheritdoc />
  protected override void Reload(ItemIdChange? idChange)
  {
    SystemDto system = OpenSystem.Current;
    string? systemPreviousKey = PreviousKeyOf(ItemKind.System, system.Id, idChange);
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel>
    {
      new MapBoxViewModel(system.Id, system.Name, systemPreviousKey, planStatus: system.PlanStatus),
    };

    foreach (ExternalSystemDto externalSystem in system.ExternalSystems)
    {
      string? previousKey = PreviousKeyOf(ItemKind.ExternalSystem, externalSystem.Id, idChange);
      boxes.Add(new MapBoxViewModel(externalSystem.Id, externalSystem.Name, previousKey, BoxOwnership.External, planStatus: externalSystem.PlanStatus));
    }

    ReplaceBoxes(boxes);
    ReplaceLines(LinesBetweenSystems());
  }

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    OpenSelectedSystemCommand.NotifyCanExecuteChanged();
    EditExternalSystemCommand.NotifyCanExecuteChanged();
    RenameExternalSystemCommand.NotifyCanExecuteChanged();
    RemoveExternalSystemCommand.NotifyCanExecuteChanged();
    RemoveSelectedItemCommand.NotifyCanExecuteChanged();
    AddExternalSystemCommand.NotifyCanExecuteChanged();
    ChangeBoxMenuItems(MenuItemsFor(SelectedBox));
  }

  [RelayCommand(CanExecute = nameof(CanAddExternalSystem))]
  private async Task AddExternalSystem()
  {
    ExternalSystemDialogViewModel dialog = ExternalSystemDialogViewModel.ForAdd(OpenSystem);
    await Dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(CanEditSelectedExternalSystem))]
  private async Task EditExternalSystem()
  {
    ExternalSystemDto externalSystem = SelectedExternalSystem();
    ExternalSystemDialogViewModel dialog = ExternalSystemDialogViewModel.ForEdit(OpenSystem, externalSystem);
    await Dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(CanEditSelectedExternalSystem))]
  private async Task RenameExternalSystem()
  {
    ExternalSystemDto externalSystem = SelectedExternalSystem();
    RenameExternalSystemDialogViewModel dialog = new RenameExternalSystemDialogViewModel(OpenSystem, externalSystem);
    await Dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(CanOpenSystemBox))]
  private void OpenSystemBox(MapBoxViewModel? box) => showSystemLevel();

  [RelayCommand(CanExecute = nameof(IsOpenSystemSelected))]
  private void OpenSelectedSystem() => showSystemLevel();

  [RelayCommand(CanExecute = nameof(CanRemoveExternalSystem))]
  private async Task RemoveExternalSystem()
  {
    ExternalSystemDto externalSystem = SelectedExternalSystem();
    string question = RemoveQuestionFor(externalSystem);
    bool isConfirmed = await Dialogs.Confirm(DialogText.RemoveExternalSystemTitle, question, DialogText.Remove);
    if (!isConfirmed)
    {
      return;
    }

    OpenSystem.RemoveExternalSystem(externalSystem.Id);
  }

  // Delete and Backspace remove whichever is selected: a line straight away, an external system
  // after asking. The open system's box can't be removed.
  [RelayCommand(CanExecute = nameof(CanRemoveSelectedItem))]
  private async Task RemoveSelectedItem()
  {
    if (SelectedLine is not null)
    {
      await RemoveIntegration();
      return;
    }

    await RemoveExternalSystem();
  }

  // The remove question names the external system and, if it has links either way, says how many
  // of each pattern go with it.
  private string RemoveQuestionFor(ExternalSystemDto externalSystem)
  {
    LinkEndRef end = LinkEndRef.ForExternalSystem(externalSystem.Id);
    List<IntegrationDto> links = OpenSystem.Current.Integrations
      .Where(integration => integration.Link.Source == end || integration.Link.Target == end)
      .ToList();

    if (links.Count == 0)
    {
      return string.Format(CultureInfo.CurrentCulture, DialogText.RemoveExternalSystemQuestionFormat, externalSystem.Name);
    }

    string heading = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveWithLinksQuestionFormat, externalSystem.Name);
    IEnumerable<string> lines = new[] { heading }.Concat(LinkCountLines(links));
    return string.Join(Environment.NewLine, lines);
  }

  private static ItemKind KindOf(MapBoxViewModel box)
  {
    if (box.Ownership == BoxOwnership.External)
    {
      return ItemKind.ExternalSystem;
    }

    return ItemKind.System;
  }

  // An external system has no level below it.
  private static bool CanOpenSystemBox(MapBoxViewModel? box) => box is { Ownership: not BoxOwnership.External };

  private bool IsOpenSystemSelected() => CanOpenSystemBox(SelectedBox);

  private bool IsExternalSystemSelected() => SelectedBox is { Ownership: BoxOwnership.External };

  private bool CanAddExternalSystem() => CanEdit();

  private bool CanEditSelectedExternalSystem() => IsExternalSystemSelected() && CanEdit();

  private bool CanRemoveExternalSystem() => CanEditSelectedExternalSystem() && Linking is null;

  private ExternalSystemDto SelectedExternalSystem()
  {
    ItemId selectedId = SelectedBox!.Id!;
    return OpenSystem.Current.ExternalSystems.Single(externalSystem => externalSystem.Id == selectedId);
  }

  // A system whose ID just changed gets a new box key; the map keeps it where it was by its
  // previous key.
  private static string? PreviousKeyOf(ItemKind kind, ItemId id, ItemIdChange? idChange)
  {
    if (idChange is null || idChange.Value.Kind != kind || idChange.Value.Id != id)
    {
      return null;
    }

    return idChange.Value.PreviousId.Value;
  }

  private bool CanRemoveSelectedItem()
  {
    bool hasRemovableSelection = SelectedBox is { Ownership: BoxOwnership.External } || SelectedLine is not null;
    return hasRemovableSelection && Linking is null && CanEdit();
  }

  private IEnumerable<MapLineViewModel> LinesBetweenSystems()
  {
    return OpenSystem.Current.Integrations
      .Where(integration => integration.Link.Source.Kind != ItemKind.BuildUnit)
      .Select(LineFor);
  }

  private IReadOnlyList<MapMenuItemViewModel> MenuItemsFor(MapBoxViewModel? box)
  {
    if (box is null)
    {
      return Array.Empty<MapMenuItemViewModel>();
    }

    if (box.Ownership == BoxOwnership.External)
    {
      return externalSystemMenuItems;
    }

    return openSystemMenuItems;
  }

  private void ChangeBoxMenuItems(IReadOnlyList<MapMenuItemViewModel> items)
  {
    boxMenuItems = items;
    OnPropertyChanged(nameof(BoxMenuItems));
  }
}
