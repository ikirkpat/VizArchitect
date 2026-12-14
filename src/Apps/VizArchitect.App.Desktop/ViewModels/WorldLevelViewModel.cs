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
  /// <param name="activity">Runs the level's slow work, with the map busy meanwhile.</param>
  public WorldLevelViewModel(IOpenSystem openSystem, IDialogService dialogs, Action showSystemLevel, MapActivity activity)
    : base(openSystem, dialogs, activity)
  {
    this.showSystemLevel = showSystemLevel;

    LevelMapMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.AddExternalSystem, AddExternalSystemCommand),
    };
    openSystemMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.Open, OpenSelectedSystemCommand),
      OpenInNewTabMenuItem(),
      SplitToNewWindowMenuItem(),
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

    RequestReload();
  }

  /// <inheritdoc />
  protected override IReadOnlyList<MapMenuItemViewModel> LevelMapMenuItems { get; }

  /// <inheritdoc />
  /// <remarks>The world view: no scope.</remarks>
  protected override ThreadViewRef ThreadView => new ThreadViewRef(null);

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
  protected override IAsyncRelayCommand RemoveOneCommand => RemoveSelectedItemCommand;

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
    dialog.Activity = Activity;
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
  /// <remarks>External systems; the open system's own box can't be removed.</remarks>
  protected override PlanItemRef? RemoveRefOf(MapBoxViewModel box)
  {
    return box.Ownership == BoxOwnership.External ? PlanItemRef.ForExternalSystem(box.Id!) : null;
  }

  /// <inheritdoc />
  protected override Task ReloadAsync(IReadOnlyList<ItemIdChange> idChanges)
  {
    SystemDto system = OpenSystem.Current;
    string? systemPreviousKey = PreviousKeyOf(idChanges, ItemKind.System, null, system.Id);
    MapBoxViewModel systemBox = new MapBoxViewModel(
      system.Id,
      system.Name,
      systemPreviousKey,
      planStatus: system.PlanStatus,
      isOutsideDiffs: system.IsOutsideDiffs,
      isOutsidePrimaryDiffs: system.IsOutsidePrimaryDiffs);

    List<MapBoxViewModel> boxes = new List<MapBoxViewModel> { systemBox };

    foreach (ExternalSystemDto externalSystem in system.ExternalSystems)
    {
      string? previousKey = PreviousKeyOf(idChanges, ItemKind.ExternalSystem, null, externalSystem.Id);
      MapBoxViewModel box = new MapBoxViewModel(
        externalSystem.Id,
        externalSystem.Name,
        previousKey,
        BoxOwnership.External,
        planStatus: externalSystem.PlanStatus,
        isOutsideDiffs: externalSystem.IsOutsideDiffs,
        isOutsidePrimaryDiffs: externalSystem.IsOutsidePrimaryDiffs);

      boxes.Add(box);
    }

    ReplaceBoxes(boxes);
    ReplaceLines(LinesBetweenSystems());
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    OpenSelectedSystemCommand.NotifyCanExecuteChanged();
    NotifyCanOpenBoxChanged();
    EditExternalSystemCommand.NotifyCanExecuteChanged();
    RenameExternalSystemCommand.NotifyCanExecuteChanged();
    RemoveExternalSystemCommand.NotifyCanExecuteChanged();
    RemoveSelectedItemCommand.NotifyCanExecuteChanged();
    AddExternalSystemCommand.NotifyCanExecuteChanged();
    ChangeBoxMenuItems(MenuItemsFor(Selection.SingleBox));
  }

  [RelayCommand(CanExecute = nameof(CanAddExternalSystem))]
  private async Task AddExternalSystem()
  {
    ExternalSystemDialogViewModel dialog = ExternalSystemDialogViewModel.ForAdd(OpenSystem);
    dialog.Activity = Activity;
    await Dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(CanEditSelectedExternalSystem))]
  private async Task EditExternalSystem()
  {
    ExternalSystemDto externalSystem = SelectedExternalSystem();
    ExternalSystemDialogViewModel dialog = ExternalSystemDialogViewModel.ForEdit(OpenSystem, externalSystem);
    dialog.Activity = Activity;
    await Dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(CanEditSelectedExternalSystem))]
  private async Task RenameExternalSystem()
  {
    ExternalSystemDto externalSystem = SelectedExternalSystem();
    RenameExternalSystemDialogViewModel dialog = new RenameExternalSystemDialogViewModel(OpenSystem, externalSystem);
    dialog.Activity = Activity;
    await Dialogs.ShowDialog(dialog);
  }

  /// <inheritdoc />
  protected override void OpenBox(MapBoxViewModel? box, OpenWay way) => OpenAt(MapPlace.SystemLevel, way, showSystemLevel);

  /// <inheritdoc />
  protected override bool CanOpenBox(MapBoxViewModel? box) => CanOpenSystemBox(box);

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

    await Activity.WriteInBackground(() => OpenSystem.RemoveExternalSystem(externalSystem.Id));
  }

  // Delete and Backspace remove whichever is selected: a line straight away, an external system
  // after asking. The open system's box can't be removed.
  [RelayCommand(CanExecute = nameof(CanRemoveSelectedItem))]
  private async Task RemoveSelectedItem()
  {
    if (Selection.SingleLine is not null)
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

  private bool IsOpenSystemSelected() => CanOpenSystemBox(Selection.SingleBox);

  private bool IsExternalSystemSelected() => Selection.SingleBox is { Ownership: BoxOwnership.External };

  private bool CanAddExternalSystem() => CanEdit();

  private bool CanEditSelectedExternalSystem() => IsExternalSystemSelected() && CanEdit();

  private bool CanRemoveExternalSystem() => CanEditSelectedExternalSystem() && Linking is null;

  private ExternalSystemDto SelectedExternalSystem()
  {
    ItemId selectedId = Selection.SingleBox!.Id!;
    return OpenSystem.Current.ExternalSystems.Single(externalSystem => externalSystem.Id == selectedId);
  }

  private bool CanRemoveSelectedItem()
  {
    bool hasRemovableSelection = Selection.SingleBox is { Ownership: BoxOwnership.External } || Selection.SingleLine is not null;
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
