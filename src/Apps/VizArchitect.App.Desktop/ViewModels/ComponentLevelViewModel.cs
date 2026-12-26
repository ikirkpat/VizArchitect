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
  private readonly Func<IReadOnlyList<BuildUnitRef>, Task> generateCode;
  private readonly Action<CodeScopeRef> openCode;
  private readonly Func<CodeShowOptions> showOptions;
  private readonly PackageGroupMenu groupMenu;
  private readonly NodeMenus nodeMenus;

  // Where the build units being dragged may go, once Core answers; null until then.
  private BuildUnitMoveTargetsDto? moveTargets;
  private int dragNumber;

  /// <summary>
  /// Creates the level of the component with the given ID.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="componentId">The component shown.</param>
  /// <param name="dialogs">Asks the user things.</param>
  /// <param name="generateCode">Generates build units' code, showing the map as busy.</param>
  /// <param name="openCode">Shows a code level, such as a build unit's.</param>
  /// <param name="showOptions">What the View menu says to show: platform libraries, external packages.</param>
  /// <param name="openInEditor">Opens a build unit's code in the code editor, or shows why it can't be opened.</param>
  /// <param name="activity">Runs the level's slow work, with the map busy meanwhile.</param>
  public ComponentLevelViewModel(
    IOpenSystem openSystem,
    ItemId componentId,
    IDialogService dialogs,
    Func<IReadOnlyList<BuildUnitRef>, Task> generateCode,
    Action<CodeScopeRef> openCode,
    Func<CodeShowOptions> showOptions,
    Func<CodeSpotDto, Task> openInEditor,
    MapActivity activity)
    : base(openSystem, dialogs, activity, openInEditor)
  {
    groupMenu = new PackageGroupMenu(openSystem, dialogs, activity, () => FindScope, CanEdit);
    nodeMenus = new NodeMenus(openSystem, dialogs, activity, SelectedOwnBuildUnit, SelectedRemovableBuildUnit, CanEdit, CanRemoveNow, generateCode);
    ComponentId = componentId;
    this.generateCode = generateCode;
    this.openCode = openCode;
    this.showOptions = showOptions;

    LevelMapMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.AddBuildUnit, AddBuildUnitCommand),
    };

    RequestReload();
  }

  /// <summary>
  /// The ID of the component shown.
  /// </summary>
  public ItemId ComponentId { get; private set; }

  /// <summary>Edits the selected build unit in a dialog.</summary>
  public IAsyncRelayCommand EditBuildUnitCommand => nodeMenus.EditBuildUnitCommand;

  /// <summary>Renames the selected build unit in a dialog.</summary>
  public IAsyncRelayCommand RenameBuildUnitCommand => nodeMenus.RenameBuildUnitCommand;

  /// <summary>Changes where the selected build unit's code is, in a dialog.</summary>
  public IAsyncRelayCommand EditCodeCommand => nodeMenus.EditCodeCommand;

  /// <summary>Generates or refreshes the selected build unit's code.</summary>
  public IAsyncRelayCommand GenerateCodeCommand => nodeMenus.GenerateCodeCommand;

  /// <summary>Removes the selected build unit, after asking.</summary>
  public IAsyncRelayCommand RemoveBuildUnitCommand => nodeMenus.RemoveBuildUnitCommand;

  /// <inheritdoc />
  protected override IReadOnlyList<MapMenuItemViewModel> LevelMapMenuItems { get; }

  /// <inheritdoc />
  /// <remarks>The component.</remarks>
  protected override ThreadViewRef ThreadView => new ThreadViewRef(PlanItemRef.ForComponent(ComponentId));

  /// <inheritdoc />
  /// <remarks>
  /// Group Packages when every selected box is a whole external package; Expand Diffs From Here
  /// (under a plan) and Hide Everything Else when one is the system's own code.
  /// </remarks>
  public override IReadOnlyList<MapMenuItemViewModel> SelectionMenuItems => groupMenu.GroupPackagesItems(Selection)
    .Concat(DiffMenuItems())
    .Concat(HideEverythingElseMenuItems())
    .Concat(MoveToComponentMenuItems())
    .Concat(RemoveSelectionMenuItems())
    .ToList();

  /// <inheritdoc />
  protected override IReadOnlyList<MapMenuItemViewModel> LevelBoxMenuItems
  {
    get
    {
      List<MapMenuItemViewModel> items = new List<MapMenuItemViewModel>
      {
        new MapMenuItemViewModel(MapText.Open, OpenSelectedBuildUnitCommand),
        OpenInNewTabMenuItem(),
        SplitToNewWindowMenuItem(),
      };

      items.AddRange(nodeMenus.BuildUnitEditItems());
      items.Add(ExpandOrCollapseMenuItem());
      items.AddRange(DiffMenuItems());
      items.AddRange(groupMenu.GroupItems(Selection));
      items.AddRange(OpenInEditorMenuItems());
      items.Add(HideMenuItem());
      items.AddRange(HideEverythingElseMenuItems());
      items.Add(ShowConnectionsToMenuItem());
      items.Add(ShowConnectionsFromMenuItem());
      items.AddRange(MoveToComponentMenuItems());
      items.Add(nodeMenus.BuildUnitRemoveItem());
      return items;
    }
  }

  /// <inheritdoc />
  /// <remarks>Remove for a hand-made link; Refresh for a mismatched code line; Show Breakdown for a rolled-up one.</remarks>
  protected override IReadOnlyList<MapMenuItemViewModel> LevelLineMenuItems
  {
    get
    {
      List<MapMenuItemViewModel> items = new List<MapMenuItemViewModel>();
      bool isCodeLine = Selection.SingleLine is not null && Selection.SingleLine.Link is null;
      if (!isCodeLine)
      {
        items.Add(new MapMenuItemViewModel(MapText.RemoveIntegration, RemoveIntegrationCommand));
      }

      items.AddRange(RefreshMenuItems());
      items.AddRange(BreakdownMenuItems());
      return items;
    }
  }

  /// <inheritdoc />
  public override CodeScopeRef? FindScope => CodeScopeRef.ForComponent(ComponentId);

  /// <inheritdoc />
  public override CodeScopeRef? ScopeRef => CodeScopeRef.ForComponent(ComponentId);

  /// <inheritdoc />
  /// <remarks>An open build unit folds with the code inside it, as on a code level.</remarks>
  public override bool FoldsBoxes => true;

  /// <inheritdoc />
  protected override bool OpensDiffs => true;

  /// <inheritdoc />
  /// <remarks>An own build unit's box, with or without code yet, stands for its build unit.</remarks>
  protected override CodeBoxRef? BoxRefOf(MapBoxViewModel box)
  {
    if (box.Id is not ItemId id)
    {
      return base.BoxRefOf(box);
    }

    return CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(ComponentId, id));
  }

  /// <summary>
  /// Starts a drag of build units' boxes: asks Core, aside, where they may go, so
  /// <see cref="MoveVerdictFor"/> can answer while the drag goes on. Does nothing when a dragged
  /// box isn't a build unit.
  /// </summary>
  /// <param name="keys">The keys of the dragged boxes.</param>
  public async Task StartBuildUnitDrag(IReadOnlyList<string> keys)
  {
    moveTargets = null;
    int number = ++dragNumber;
    if (BuildUnitsWithKeys(keys) is not IReadOnlyList<BuildUnitRef> buildUnits)
    {
      return;
    }

    try
    {
      BuildUnitMoveTargetsDto targets = await Activity.RunAside(() => OpenSystem.BuildUnitMoveTargetsFor(buildUnits));
      if (number == dragNumber)
      {
        moveTargets = targets;
      }
    }
    catch (DomainRuleException)
    {
      // A build unit that's gone gives no verdicts; the drop checks again.
    }
  }

  /// <summary>
  /// Whether the build units being dragged may move into the component: unknown until Core's
  /// answer to <see cref="StartBuildUnitDrag"/> is back.
  /// </summary>
  public BuildUnitMoveVerdict MoveVerdictFor(ItemId componentId)
  {
    if (moveTargets is null)
    {
      return BuildUnitMoveVerdict.Unknown;
    }

    bool isRefused = moveTargets.RefusedReasons.TryGetValue(componentId, out string? reason) && reason is not null;
    return isRefused ? BuildUnitMoveVerdict.Refused : BuildUnitMoveVerdict.Allowed;
  }

  /// <summary>
  /// Moves the build units whose boxes were dropped on a component into it, with or without a
  /// plan, and ends the drag. Does nothing in read-only mode, or when a dropped box isn't a build
  /// unit; a refusal is shown as an error, and then none moves.
  /// </summary>
  /// <param name="keys">The keys of the dropped boxes.</param>
  /// <param name="componentId">The component they were dropped on.</param>
  public async Task DropBuildUnits(IReadOnlyList<string> keys, ItemId componentId)
  {
    EndBuildUnitDrag();
    if (!CanEdit() || BuildUnitsWithKeys(keys) is not IReadOnlyList<BuildUnitRef> buildUnits)
    {
      return;
    }

    try
    {
      if (!await ConfirmBuildUnitDrops(buildUnits, componentId))
      {
        return;
      }

      await Activity.WriteInBackground(() => OpenSystem.MoveBuildUnits(buildUnits, componentId));
    }
    catch (DomainRuleException exception)
    {
      await Dialogs.ShowError(exception.Message);
    }
  }

  /// <summary>
  /// Forgets the verdicts of a drag that ended without a move.
  /// </summary>
  public void EndBuildUnitDrag()
  {
    moveTargets = null;
    dragNumber++;
  }

  /// <inheritdoc />
  /// <remarks>An own build unit's box by its ID; another component's build unit by its owner.</remarks>
  protected override BuildUnitRef? BuildUnitOf(MapBoxViewModel box)
  {
    if (box.Id is ItemId id)
    {
      return new BuildUnitRef(ComponentId, id);
    }

    return VisitingBuildUnitOf(box);
  }

  /// <inheritdoc />
  public override string EmptyHint => MapText.EmptyComponentHint;

  /// <inheritdoc />
  public override int Depth => 2;

  /// <inheritdoc />
  protected override IAsyncRelayCommand RemoveOneCommand => RemoveSelectedItemCommand;

  /// <inheritdoc />
  protected override IReadOnlyList<SourcePointDto> ItemSourcePointsOf(MapBoxViewModel box)
  {
    return OpenSystem.SourcePointsOn(ItemKind.BuildUnit);
  }

  /// <summary>
  /// Keeps showing the component after its ID changed to <paramref name="newId"/>.
  /// </summary>
  public void FollowIdChange(ItemId newId)
  {
    ComponentId = newId;
    ReloadWhenShown();
  }

  /// <inheritdoc />
  protected override LinkEndRef LinkEndOf(MapBoxViewModel box) => LinkEndRef.ForBuildUnit(ComponentId, box.Id!);

  /// <inheritdoc />
  protected override PlanDraftPlace DraftPlaceFor(PaletteItemViewModel item, MapBoxViewModel? into) => PlanDraftPlace.InComponent(ComponentId);

  /// <inheritdoc />
  protected override async Task<LinkEndRef?> AddItemForLink()
  {
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(OpenSystem, ComponentId, Dialogs);
    dialog.Activity = Activity;
    bool isAdded = await Dialogs.ShowDialog(dialog);
    if (!isAdded || dialog.AddedId is null)
    {
      return null;
    }

    return LinkEndRef.ForBuildUnit(ComponentId, dialog.AddedId);
  }

  /// <inheritdoc />
  protected override PlanItemRef? PlanItemOf(MapBoxViewModel box)
  {
    if (box.Node is CodeBoxRef node)
    {
      return PlanItemRefs.OfCodeBox(node, box.CodeKind);
    }

    return PlanItemRef.ForBuildUnit(ComponentId, box.Id!);
  }

  /// <inheritdoc />
  /// <remarks>
  /// The component's own build units, other components' build units shown here, and package
  /// groups; under a plan, packages too. Other code boxes belong to other levels.
  /// </remarks>
  protected override PlanItemRef? RemoveRefOf(MapBoxViewModel box)
  {
    if (box.Node is not CodeBoxRef node)
    {
      return PlanItemRef.ForBuildUnit(ComponentId, box.Id!);
    }

    if (box.IsPackageGroup || (OpenSystem.OpenPlanId is not null && box.PackageName is not null))
    {
      return PlanItemRefs.OfCodeBox(node, box.CodeKind);
    }

    if (VisitingBuildUnitOf(box) is BuildUnitRef visiting)
    {
      return PlanItemRef.ForBuildUnit(visiting.ComponentId, visiting.Id);
    }

    return IsOwnBuildUnit(node) ? PlanItemRefs.OfCodeBox(node, box.CodeKind) : null;
  }

  /// <inheritdoc />
  protected override async Task ReloadAsync(IReadOnlyList<ItemIdChange> idChanges)
  {
    // A change to the system may change where dragged build units may go.
    moveTargets = null;
    int number = NextReloadNumber();
    CodeMapDto codeMap = await ComponentCodeMap();
    if (!IsLatestReload(number))
    {
      return;
    }

    IReadOnlyList<MapBoxViewModel> boxes = BoxesOf(codeMap, idChanges);
    ApplyMap(codeMap, boxes);
  }

  /// <inheritdoc />
  /// <remarks>
  /// The component's build units, the packages their code uses, and every line (rolled-up code
  /// lines and saved links, merged where they join the same boxes), as Core works them out.
  /// </remarks>
  protected override CodeMapRequest MapRequest()
  {
    CodeShowOptions options = showOptions();
    List<CodeBoxRef> collapsedCopy = Collapsed.ToList();
    CodeGrouping grouping = options.Grouping;

    return new CodeMapRequest(
      CodeScopeRef.ForComponent(ComponentId),
      Expanded.ToList(),
      options.ShowsPlatformLibraries,
      options.ShowsExternalPackages,
      Collapsed: collapsedCopy,
      Grouping: grouping,
      ShowsRegions: options.ShowsRegions);
  }

  /// <inheritdoc />
  /// <remarks>
  /// The component's regions, a box per build unit of the component, with its code when Core shows
  /// any, then the other code boxes.
  /// </remarks>
  protected override IReadOnlyList<MapBoxViewModel> BoxesOf(CodeMapDto map, IReadOnlyList<ItemIdChange> idChanges)
  {
    Dictionary<ItemId, CodeBoxDto> codeBoxes = map.Boxes
      .SelectMany(ItemsIn)
      .Where(box => IsOwnBuildUnit(box.Ref))
      .ToDictionary(box => box.Ref.Owner.BuildUnit!.Value.Id);

    List<MapBoxViewModel> buildUnitBoxes = new List<MapBoxViewModel>();
    foreach (BuildUnitDto buildUnit in BuildUnits())
    {
      string? previousKey = PreviousKeyOf(idChanges, ItemKind.BuildUnit, buildUnit.ComponentId, buildUnit.Id);
      BoxStatus status = BoxStatus.Of(buildUnit.LastGeneratedAt, buildUnit.CodeProblem, buildUnit.IsMarkedNew);
      MapBoxViewModel box = new MapBoxViewModel(buildUnit.Id, buildUnit.Name, previousKey, BoxOwnership.Owned, status, buildUnit.PlanStatus);
      buildUnitBoxes.Add(codeBoxes.TryGetValue(buildUnit.Id, out CodeBoxDto? codeBox) ? box.WithCode(codeBox) : box);
    }

    IEnumerable<MapBoxViewModel> otherBoxes = map.Boxes
      .Where(box => box.Region is null && !IsOwnBuildUnit(box.Ref))
      .Select(box => CodeBoxFor(box, idChanges));

    return PlacedInRegions(map, idChanges, buildUnitBoxes, KeyOfCodeBox)
      .Concat(otherBoxes)
      .ToList();
  }

  /// <inheritdoc />
  protected override void ApplyMap(CodeMapDto map, IReadOnlyList<MapBoxViewModel> boxes)
  {
    IEnumerable<MapLineViewModel> codeLines = map.Lines.Select(line => LineFor(line, KeyOfCodeBox));
    ReplaceBoxes(boxes);
    ReplaceLines(codeLines);
  }

  // The component's code map, read off the UI thread. Empty if the component is gone.
  private async Task<CodeMapDto> ComponentCodeMap()
  {
    CodeMapRequest request = MapRequest();

    try
    {
      return await Activity.RunInBackground(() => OpenSystem.CodeMapFor(request));
    }
    catch (DomainRuleException)
    {
      return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
    }
  }

  private IReadOnlyList<BuildUnitRef>? BuildUnitsWithKeys(IReadOnlyList<string> keys)
  {
    IEnumerable<MapBoxViewModel> boxes = AllBoxes.Where(box => keys.Contains(box.Key));
    return BuildUnitsOf(boxes);
  }

  // A box that stands for a build unit of another component, shown here because of a link.
  private static BuildUnitRef? VisitingBuildUnitOf(MapBoxViewModel box)
  {
    if (box.Node is not CodeBoxRef node || node.Key is not null)
    {
      return null;
    }

    return node.Owner.BuildUnit;
  }

  // A code box that stands for one of this component's own build units, which already have boxes.
  private bool IsOwnBuildUnit(CodeBoxRef box)
  {
    return box.Key is null && box.Owner.BuildUnit?.ComponentId == ComponentId;
  }

  // On this level, a build unit of the component is drawn as its own box, keyed by its ID.
  private string KeyOfCodeBox(CodeBoxRef box)
  {
    if (IsOwnBuildUnit(box))
    {
      return box.Owner.BuildUnit!.Value.Id.Value;
    }

    return MapBoxViewModel.KeyOf(box);
  }

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    OpenSelectedBuildUnitCommand.NotifyCanExecuteChanged();
    NotifyCanOpenBoxChanged();
    nodeMenus.NotifyCanExecuteChanged();
    RemoveSelectedItemCommand.NotifyCanExecuteChanged();
    AddBuildUnitCommand.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(BoxMenuItems));
  }

  [RelayCommand(CanExecute = nameof(CanAddBuildUnit))]
  private async Task AddBuildUnit()
  {
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(OpenSystem, ComponentId, Dialogs);
    dialog.Activity = Activity;
    bool isAdded = await Dialogs.ShowDialog(dialog);
    if (!isAdded || dialog.AddedId is null)
    {
      return;
    }

    await nodeMenus.OfferToGenerate(new BuildUnitRef(ComponentId, dialog.AddedId), null);
  }

  /// <inheritdoc />
  /// <remarks>
  /// A build unit opens to its code level: its top namespaces or folders. A box from elsewhere (a
  /// package, or another component or its build unit) opens to its own level.
  /// </remarks>
  protected override void OpenBox(MapBoxViewModel? box, OpenWay way)
  {
    if (ScopeOpenedBy(box) is not CodeScopeRef scope)
    {
      return;
    }

    MapPlace place = MapPlace.ForCode(scope);
    OpenAt(place, way, () => openCode(scope));
  }

  /// <inheritdoc />
  protected override bool CanOpenBox(MapBoxViewModel? box) => box is not null;

  // The code level a box opens: its build unit's, or the inside of a node that has one.
  private CodeScopeRef? ScopeOpenedBy(MapBoxViewModel? box)
  {
    if (box?.Id is ItemId buildUnitId)
    {
      CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(ComponentId, buildUnitId);
      CodeBoxRef ownerBox = CodeBoxRef.ForOwner(owner);
      return CodeScopeRef.ForBox(ownerBox);
    }

    if (box?.Node is CodeBoxRef node && box.CanExpand)
    {
      return CodeScopeRef.ForBox(node);
    }

    return null;
  }

  [RelayCommand(CanExecute = nameof(CanActOnSelectedBox))]
  private void OpenSelectedBuildUnit() => OpenSelected(OpenWay.InPlace);

  /// <inheritdoc />
  protected override Task GenerateBuildUnit(BuildUnitRef buildUnit) => generateCode(new[] { buildUnit });

  // Delete and Backspace remove whichever is selected: a line straight away, a build unit after
  // asking.
  [RelayCommand(CanExecute = nameof(CanRemoveSelectedItem))]
  private async Task RemoveSelectedItem()
  {
    if (Selection.SingleLine is not null)
    {
      await RemoveIntegration();
      return;
    }

    await RemoveBuildUnitCommand.ExecuteAsync(null);
  }

  private bool CanActOnSelectedBox() => Selection.SingleBox is { IsRegion: false } && !IsBusy;

  private bool CanAddBuildUnit() => CanEdit();

  // Only this component's own build units can be edited and generated here.
  private CodeOwnerRef? SelectedOwnBuildUnit()
  {
    return Selection.SingleBox?.Id is ItemId id ? CodeOwnerRef.ForBuildUnit(ComponentId, id) : null;
  }

  // Another component's build unit shown here can be removed too.
  private CodeOwnerRef? SelectedRemovableBuildUnit()
  {
    return Selection.SingleBox is MapBoxViewModel box && BuildUnitOf(box) is BuildUnitRef buildUnit
      ? CodeOwnerRef.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id)
      : null;
  }

  private bool CanRemoveNow() => CanEdit() && Linking is null;

  private bool CanRemoveSelectedItem()
  {
    return RemoveBuildUnitCommand.CanExecute(null) || (Selection.SingleLine is not null && CanRemoveNow());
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
