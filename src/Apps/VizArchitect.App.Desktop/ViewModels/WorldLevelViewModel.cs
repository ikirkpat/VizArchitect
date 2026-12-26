using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The world view, the top level of the map: a box for the open system, a gray box per external
/// system it talks to, the regions they're placed in, and a line per link between them. Only the
/// open system's box can be opened.
/// </summary>
public partial class WorldLevelViewModel : MapLevelViewModel
{
  private readonly Action showSystemLevel;
  private readonly Func<CodeShowOptions> showOptions;
  private readonly NodeMenus nodeMenus;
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
  /// <param name="showOptions">What the View menu says to show: regions; null for what it starts with.</param>
  public WorldLevelViewModel(
    IOpenSystem openSystem,
    IDialogService dialogs,
    Action showSystemLevel,
    MapActivity activity,
    Func<CodeShowOptions>? showOptions = null)
    : base(openSystem, dialogs, activity)
  {
    this.showSystemLevel = showSystemLevel;
    this.showOptions = showOptions ?? (() => CodeShowOptions.Default);

    nodeMenus = new NodeMenus(openSystem, dialogs, activity, SelectedExternalSystem, SelectedExternalSystem, CanEdit, CanRemoveNow);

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
    externalSystemMenuItems = nodeMenus.ExternalSystemEditItems()
      .Append(HideMenuItem())
      .Append(ShowConnectionsToMenuItem())
      .Append(ShowConnectionsFromMenuItem())
      .Append(nodeMenus.ExternalSystemRemoveItem())
      .ToList();
    LevelLineMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.RemoveIntegration, RemoveIntegrationCommand),
    };

    RequestReload();
  }

  /// <summary>Edits the selected external system in a dialog.</summary>
  public IAsyncRelayCommand EditExternalSystemCommand => nodeMenus.EditExternalSystemCommand;

  /// <summary>Renames the selected external system in a dialog.</summary>
  public IAsyncRelayCommand RenameExternalSystemCommand => nodeMenus.RenameExternalSystemCommand;

  /// <summary>Removes the selected external system, after asking.</summary>
  public IAsyncRelayCommand RemoveExternalSystemCommand => nodeMenus.RemoveExternalSystemCommand;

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
  public override CodeScopeRef? ScopeRef => CodeScopeRef.ForWorld();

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
  protected override CodeBoxRef? RegionItemOf(MapBoxViewModel box)
  {
    if (box.Id is not ItemId id)
    {
      return base.RegionItemOf(box);
    }

    CodeOwnerRef owner = box.Ownership == BoxOwnership.External ? CodeOwnerRef.ForExternalSystem(id) : CodeOwnerRef.ForSystem(id);
    return CodeBoxRef.ForOwner(owner);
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
    if (box.Node is CodeBoxRef region)
    {
      return PlanItemRefs.OfCodeBox(region, null);
    }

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
      diffMarks: system.DiffMarks);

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
        diffMarks: externalSystem.DiffMarks);

      boxes.Add(box);
    }

    CodeMapDto regionMap = RegionMap();
    IReadOnlyList<MapBoxViewModel> shownBoxes = PlacedInRegions(regionMap, idChanges, boxes, KeyOfBox);
    HashSet<string> shownKeys = shownBoxes.SelectMany(box => box.WithDescendants()).Select(box => box.Key).ToHashSet();
    IEnumerable<MapLineViewModel> systemLines = LinesBetweenSystems().Where(line => shownKeys.Contains(line.SourceKey) && shownKeys.Contains(line.TargetKey));
    ReplaceBoxes(shownBoxes);
    ReplaceLines(systemLines.Concat(LinesWithRegions(regionMap)));
    return Task.CompletedTask;
  }

  // Core is asked for the world view's regions only while they show.
  private CodeMapDto RegionMap()
  {
    if (!showOptions().ShowsRegions)
    {
      return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
    }

    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForWorld(), Array.Empty<CodeBoxRef>(), false, Collapsed: Collapsed.ToList(), ShowsRegions: true);
    return CodeMapOrEmpty(request);
  }

  // The map also has the lines between systems, which this level draws from the system itself.
  private static IEnumerable<MapLineViewModel> LinesWithRegions(CodeMapDto regionMap)
  {
    return regionMap.Lines
      .Where(line => line.From.Owner.RegionId is not null || line.To.Owner.RegionId is not null)
      .Select(line => LineFor(line, KeyOfBox));
  }

  // A system's box is named by its ID, a region's by its code box.
  private static string KeyOfBox(CodeBoxRef box)
  {
    ItemId? systemId = box.Owner.ExternalSystemId ?? box.Owner.SystemId;
    return systemId?.Value ?? MapBoxViewModel.KeyOf(box);
  }

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    OpenSelectedSystemCommand.NotifyCanExecuteChanged();
    NotifyCanOpenBoxChanged();
    nodeMenus.NotifyCanExecuteChanged();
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

  /// <inheritdoc />
  protected override void OpenBox(MapBoxViewModel? box, OpenWay way) => OpenAt(MapPlace.SystemLevel, way, showSystemLevel);

  /// <inheritdoc />
  protected override bool CanOpenBox(MapBoxViewModel? box) => CanOpenSystemBox(box);

  [RelayCommand(CanExecute = nameof(IsOpenSystemSelected))]
  private void OpenSelectedSystem() => showSystemLevel();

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

    await RemoveExternalSystemCommand.ExecuteAsync(null);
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
  private static bool CanOpenSystemBox(MapBoxViewModel? box) => box is { Ownership: not BoxOwnership.External, IsRegion: false };

  private bool IsOpenSystemSelected() => CanOpenSystemBox(Selection.SingleBox);

  private bool CanAddExternalSystem() => CanEdit();

  private bool CanRemoveNow() => CanEdit() && Linking is null;

  private CodeOwnerRef? SelectedExternalSystem()
  {
    return Selection.SingleBox is { Ownership: BoxOwnership.External, Id: ItemId id } ? CodeOwnerRef.ForExternalSystem(id) : null;
  }

  private bool CanRemoveSelectedItem()
  {
    bool hasRemovableSelection = Selection.SingleBox is { Ownership: BoxOwnership.External } || Selection.SingleLine is not null;
    return hasRemovableSelection && Linking is null && CanEdit();
  }

  private IEnumerable<MapLineViewModel> LinesBetweenSystems()
  {
    return OpenSystem.Current.Integrations
      .Where(integration => integration.Link.Source.Kind is ItemKind.System or ItemKind.ExternalSystem)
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
