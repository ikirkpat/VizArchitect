using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One code level of the map: the inside of a build unit, a package, or a namespace, folder, file
/// or type in one. Core works out what it shows (<see cref="IOpenSystem.CodeMapFor"/>); this level
/// only draws it. Code can't be added, renamed or removed here. Opening a member with a method flow
/// shows its flow.
/// </summary>
public partial class CodeLevelViewModel : MapLevelViewModel
{
  private const int DepthOfComponentLevel = 2;

  private readonly Action<CodeScopeRef> openCode;
  private readonly Action<CodeBoxRef> openFlow;
  private readonly Func<IReadOnlyList<BuildUnitRef>, Task> generateCode;
  private readonly Func<CodeShowOptions> showOptions;
  private readonly PackageGroupMenu groupMenu;
  private readonly CodeMoveMenu? moveMenu;
  private IReadOnlyList<CodeCrumbDto> path = Array.Empty<CodeCrumbDto>();
  private bool isScopeGone;

  /// <summary>
  /// Creates the level showing the inside of a scope.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="scope">What the level shows the inside of.</param>
  /// <param name="dialogs">Asks the user things.</param>
  /// <param name="openCode">Shows another code level.</param>
  /// <param name="generateCode">Generates build units' code, showing the map as busy.</param>
  /// <param name="showOptions">What the View menu says to show: platform libraries, external packages.</param>
  /// <param name="openInEditor">Opens a box's code in the code editor, or shows why it can't be opened.</param>
  /// <param name="activity">Runs the level's slow work, with the map busy meanwhile.</param>
  /// <param name="openFlow">Shows a member's method flow; nothing happens when it's null.</param>
  /// <param name="moveMenu">Cuts and pastes code items for a move, shared with the map; with none, the level offers neither.</param>
  public CodeLevelViewModel(
    IOpenSystem openSystem,
    CodeScopeRef scope,
    IDialogService dialogs,
    Action<CodeScopeRef> openCode,
    Func<IReadOnlyList<BuildUnitRef>, Task> generateCode,
    Func<CodeShowOptions> showOptions,
    Func<CodeSpotDto, Task> openInEditor,
    MapActivity activity,
    Action<CodeBoxRef>? openFlow = null,
    CodeMoveMenu? moveMenu = null)
    : base(openSystem, dialogs, activity, openInEditor)
  {
    groupMenu = new PackageGroupMenu(openSystem, dialogs, activity, () => FindScope, CanEdit);
    this.moveMenu = moveMenu;
    Scope = scope;
    this.openCode = openCode;
    this.openFlow = openFlow ?? (member => { });
    this.generateCode = generateCode;
    this.showOptions = showOptions;

    RequestReload();
  }

  /// <summary>
  /// What the level shows the inside of.
  /// </summary>
  public CodeScopeRef Scope { get; private protected set; }

  /// <inheritdoc />
  public override CodeScopeRef? FindScope => Scope;

  /// <inheritdoc />
  public override CodeScopeRef? ScopeRef => Scope;

  /// <inheritdoc />
  public override bool FoldsBoxes => true;

  /// <inheritdoc />
  protected override bool OpensDiffs => true;

  /// <summary>
  /// The way down to the level, as Core worked it out at the last reload.
  /// </summary>
  public IReadOnlyList<CodeCrumbDto> Path
  {
    get => path;
    private set => SetProperty(ref path, value);
  }

  /// <summary>
  /// Whether the scope is no longer in the system, so the level can't show anything.
  /// </summary>
  public bool IsScopeGone
  {
    get => isScopeGone;
    private set => SetProperty(ref isScopeGone, value);
  }

  /// <inheritdoc />
  protected override IReadOnlyList<MapMenuItemViewModel> LevelMapMenuItems { get; } = Array.Empty<MapMenuItemViewModel>();

  /// <inheritdoc />
  /// <remarks>The box looked into. A code node's kind isn't known here; Core names it by its kind in the code.</remarks>
  protected override ThreadViewRef ThreadView
  {
    get
    {
      PlanItemRef scope = ScopeItem();
      CodeGrouping grouping = showOptions().Grouping;

      return new ThreadViewRef(scope, grouping);
    }
  }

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
        OpenMenuItem(),
        OpenInNewTabMenuItem(),
        SplitToNewWindowMenuItem(),
        ExpandOrCollapseMenuItem(),
      };

      items.AddRange(DiffMenuItems());

      items.AddRange(groupMenu.GroupPackagesItems(Selection));
      items.AddRange(groupMenu.GroupItems(Selection));

      items.AddRange(OpenInEditorMenuItems());
      items.AddRange(moveMenu?.ItemsFor(Selection.SingleBox, OpenToShowMoved) ?? Array.Empty<MapMenuItemViewModel>());
      items.AddRange(MoveToComponentMenuItems());
      if (IsPlanOpen)
      {
        items.Add(new MapMenuItemViewModel(MapText.RemoveCodeItem, RemoveSelectedCommand));
      }

      items.Add(HideMenuItem());
      items.AddRange(HideEverythingElseMenuItems());
      items.Add(ShowConnectionsToMenuItem());
      items.Add(ShowConnectionsFromMenuItem());
      return items;
    }
  }

  /// <inheritdoc />
  /// <remarks>Refresh on a mismatched line, and Show Breakdown on a rolled-up one.</remarks>
  protected override IReadOnlyList<MapMenuItemViewModel> LevelLineMenuItems => RefreshMenuItems().Concat(BreakdownMenuItems()).ToList();

  /// <inheritdoc />
  /// <remarks>Another build unit's box, shown on this level because of a link.</remarks>
  protected override BuildUnitRef? BuildUnitOf(MapBoxViewModel box)
  {
    if (box.Node is not CodeBoxRef node || node.Key is not null)
    {
      return null;
    }

    return node.Owner.BuildUnit;
  }

  /// <inheritdoc />
  public override string EmptyHint
  {
    get
    {
      if (ScopeBuildUnit()?.HasCode == false)
      {
        return MapText.NeverGeneratedHint;
      }

      return MapText.NoPublicCodeHint;
    }
  }

  /// <inheritdoc />
  public override int Depth => DepthOfComponentLevel + Math.Max(Path.Count, 1);

  /// <inheritdoc />
  /// <remarks>Only a plan removes code items and packages.</remarks>
  protected override IAsyncRelayCommand RemoveOneCommand => RemoveCodeItemCommand;

  /// <inheritdoc />
  /// <remarks>Types and members show their points, though links come only from the code.</remarks>
  protected override IReadOnlyList<SourcePointDto> ItemSourcePointsOf(MapBoxViewModel box)
  {
    switch (box.Shape)
    {
      case BoxShape.Type:
        return OpenSystem.SourcePointsOn(ItemKind.Type);
      case BoxShape.Member:
        return OpenSystem.SourcePointsOn(ItemKind.Member);
      default:
        return Array.Empty<SourcePointDto>();
    }
  }

  /// <inheritdoc />
  /// <remarks>Links between code are drawn by hand only in a plan: otherwise this says so instead. Regions can always be connected.</remarks>
  public override void StartLinking(MapBoxViewModel box, SourcePointDto sourcePoint)
  {
    if (IsPlanOpen || box.IsRegion)
    {
      base.StartLinking(box, sourcePoint);
      return;
    }

    Selection.Replace(box);
    ShowFromCodeOnlyCommand.Execute(null);
  }

  /// <inheritdoc />
  protected override LinkEndRef LinkEndOf(MapBoxViewModel box)
  {
    ItemKind kind = box.Shape == BoxShape.Member ? ItemKind.Member : ItemKind.Type;
    return LinkEndRef.ForCode(kind, box.Node!.Value.Owner, box.Node.Value.Key!);
  }

  /// <inheritdoc />
  /// <remarks>Dropped on a box, the draft goes inside it; otherwise inside the level's own node.</remarks>
  protected override PlanDraftPlace DraftPlaceFor(PaletteItemViewModel item, MapBoxViewModel? into)
  {
    CodeBoxRef scopeBox = Scope.Box!.Value;
    CodeKey? parent = into?.Node?.Key ?? scopeBox.Key;
    return PlanDraftPlace.InCode(scopeBox.Owner, parent);
  }

  /// <inheritdoc />
  protected override PlanItemRef? PlanItemOf(MapBoxViewModel box)
  {
    return box.Node is CodeBoxRef node ? PlanItemRefs.OfCodeBox(node, box.CodeKind) : null;
  }

  /// <inheritdoc />
  /// <remarks>Package groups; under a plan, code items and packages too.</remarks>
  protected override PlanItemRef? RemoveRefOf(MapBoxViewModel box)
  {
    if (box.Node is not CodeBoxRef node)
    {
      return null;
    }

    return box.IsPackageGroup || IsPlanOpen ? PlanItemRefs.OfCodeBox(node, box.CodeKind) : null;
  }

  /// <inheritdoc />
  protected override async Task ReloadAsync(IReadOnlyList<ItemIdChange> idChanges)
  {
    int number = NextReloadNumber();
    CodeMapRequest request = MapRequest();
    CodeMapDto map;
    try
    {
      map = await Activity.RunInBackground(() => OpenSystem.CodeMapFor(request));
    }
    catch (DomainRuleException)
    {
      if (!IsLatestReload(number))
      {
        return;
      }

      IsScopeGone = true;
      ReplaceBoxes(Array.Empty<MapBoxViewModel>());
      return;
    }

    if (!IsLatestReload(number))
    {
      return;
    }

    IReadOnlyList<MapBoxViewModel> boxes = BoxesOf(map, idChanges);
    ApplyMap(map, boxes);
  }

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    OpenCodeBoxCommand.NotifyCanExecuteChanged();
    NotifyCanOpenBoxChanged();
    RemoveCodeItemCommand.NotifyCanExecuteChanged();
    CutCommand.NotifyCanExecuteChanged();
    PasteCommand.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(BoxMenuItems));
  }

  /// <inheritdoc />
  protected override Task GenerateBuildUnit(BuildUnitRef buildUnit) => generateCode(new[] { buildUnit });

  /// <summary>
  /// The code level's own Open, for its box menu.
  /// </summary>
  protected MapMenuItemViewModel OpenMenuItem() => new MapMenuItemViewModel(MapText.Open, OpenCodeBoxCommand);

  /// <inheritdoc />
  protected override CodeMapRequest MapRequest()
  {
    CodeShowOptions options = showOptions();
    List<CodeBoxRef> collapsedCopy = Collapsed.ToList();
    CodeGrouping grouping = options.Grouping;

    return new CodeMapRequest(
      Scope,
      Expanded.ToList(),
      options.ShowsPlatformLibraries,
      options.ShowsExternalPackages,
      options.ShowsOtherBuildUnits,
      collapsedCopy,
      Grouping: grouping,
      ShowsRegions: options.ShowsRegions);
  }

  /// <inheritdoc />
  protected override IReadOnlyList<MapBoxViewModel> BoxesOf(CodeMapDto map, IReadOnlyList<ItemIdChange> idChanges)
  {
    return map.Boxes.Select(box => CodeBoxFor(box, idChanges)).ToList();
  }

  /// <inheritdoc />
  protected override void ApplyMap(CodeMapDto map, IReadOnlyList<MapBoxViewModel> boxes)
  {
    IsScopeGone = false;
    ReplaceBoxes(boxes);
    ReplaceLines(map.Lines.Select(line => LineFor(line, MapBoxViewModel.KeyOf)));
    Path = map.Path;
    OnPropertyChanged(nameof(EmptyHint));
  }

  [RelayCommand(CanExecute = nameof(CanOpenCodeBox))]
  private void OpenCodeBox(MapBoxViewModel? box) => OpenBox(box, OpenWay.InPlace);

  private bool CanOpenCodeBox(MapBoxViewModel? box) => CanOpenBox(box);

  /// <inheritdoc />
  /// <remarks>
  /// A box with contents shows them, and a member with a method flow shows its flow. A member
  /// without one says why, such as its build unit needing a refresh, instead of doing nothing.
  /// </remarks>
  protected override void OpenBox(MapBoxViewModel? box, OpenWay way)
  {
    MapBoxViewModel? opened = box ?? Selection.SingleBox;
    if (opened?.Node is not CodeBoxRef node)
    {
      return;
    }

    if (opened.HasFlow)
    {
      OpenFlow(node, way);
      return;
    }

    if (HasLevel(opened))
    {
      CodeScopeRef scope = CodeScopeRef.ForBox(node);
      MapPlace place = MapPlace.ForCode(scope);
      OpenAt(place, way, () => openCode(scope));
      return;
    }

    ShowWhyNoFlow(node, way);
  }

  /// <inheritdoc />
  protected override bool CanOpenBox(MapBoxViewModel? box)
  {
    MapBoxViewModel? opened = box ?? Selection.SingleBox;
    return opened is not null && (HasLevel(opened) || opened.HasFlow || opened.Shape == BoxShape.Member);
  }

  /// <summary>
  /// Whether a box opens as a level showing what's inside it.
  /// </summary>
  protected virtual bool HasLevel(MapBoxViewModel box) => box.CanExpand;

  private void OpenFlow(CodeBoxRef member, OpenWay way)
  {
    MapPlace place = MapPlace.ForFlow(member);
    OpenAt(place, way, () => openFlow(member));
  }

  // Core knows why a member has no flow to show; should it build one after all, it opens.
  private void ShowWhyNoFlow(CodeBoxRef member, OpenWay way)
  {
    try
    {
      OpenSystem.MethodFlowFor(new MethodFlowRequest(member, Array.Empty<string>(), Array.Empty<string>(), false, false));
    }
    catch (DomainRuleException exception)
    {
      _ = Dialogs.ShowError(exception.Message);
      return;
    }

    OpenFlow(member, way);
  }

  [RelayCommand]
  private Task ShowFromCodeOnly() => Dialogs.ShowError(MapText.FromCodeOnly);

  // Ctrl+X: cuts the selected code item for a move under the open plan.
  [RelayCommand(CanExecute = nameof(CanCut))]
  private void Cut()
  {
    if (Selection.SingleBox is MapBoxViewModel box)
    {
      moveMenu?.Cut(box);
    }
  }

  // Ctrl+V: pastes the cut item into the selected box, or the level's scope with nothing selected.
  // Enabled whenever something is cut, so a refusal is shown rather than nothing happening.
  [RelayCommand(CanExecute = nameof(CanPaste))]
  private async Task Paste()
  {
    if (CodeMoveMenu.TargetOf(Selection.SingleBox, Scope) is CodeBoxRef target && moveMenu is not null)
    {
      await moveMenu.Paste(target, OpenToShowMoved);
    }
  }

  /// <inheritdoc />
  public override bool MovesCodeOnDrop => moveMenu is not null && IsPlanOpen;

  /// <inheritdoc />
  protected override async Task MoveCodeItems(IReadOnlyList<CodeBoxRef> nodes, CodeBoxRef into)
  {
    if (moveMenu is not null)
    {
      await moveMenu.MoveAll(nodes, into);
    }
  }

  private bool CanPaste() => moveMenu?.HasCut == true && IsPlanOpen;

  private bool CanCut() => moveMenu is not null && IsPlanOpen && Selection.SingleBox is MapBoxViewModel box && CodeMoveMenu.CanMove(box);

  // The item the level looks into: its box, or the component or system for a scope with none.
  private PlanItemRef ScopeItem()
  {
    if (Scope.Box is CodeBoxRef box)
    {
      return PlanItemRefs.OfCodeBox(box, null);
    }

    if (Scope.ComponentId is ItemId componentId)
    {
      return PlanItemRef.ForComponent(componentId);
    }

    return PlanItemRef.ForSystem(OpenSystem.Current.Id);
  }

  // Removes the selected code item, or package, in the open plan.
  [RelayCommand(CanExecute = nameof(CanRemoveCodeItem))]
  private async Task RemoveCodeItem()
  {
    if (Selection.SingleBox?.Node is not CodeBoxRef node)
    {
      return;
    }

    try
    {
      if (node.Key is null)
      {
        string packageKey = node.Owner.PackageKey!;
        await Activity.WriteInBackground(() => OpenSystem.RemoveExternalPackage(packageKey));
        return;
      }

      await Activity.WriteInBackground(() => OpenSystem.RemoveCodeNode(node));
    }
    catch (DomainRuleException exception)
    {
      await Dialogs.ShowError(exception.Message);
    }
  }

  private bool CanRemoveCodeItem()
  {
    if (!IsPlanOpen || !CanEdit() || Selection.SingleBox?.Node is not CodeBoxRef node)
    {
      return false;
    }

    return node.Key is not null || node.Owner.PackageKey is not null;
  }

  private BuildUnitDto? ScopeBuildUnit()
  {
    if (Scope.Box?.Owner.BuildUnit is not BuildUnitRef buildUnit)
    {
      return null;
    }

    return OpenSystem.Current.Components
      .Where(component => component.Id == buildUnit.ComponentId)
      .SelectMany(component => component.BuildUnits)
      .FirstOrDefault(candidate => candidate.Id == buildUnit.Id);
  }
}
