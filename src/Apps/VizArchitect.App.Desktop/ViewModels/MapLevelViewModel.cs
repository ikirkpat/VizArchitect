using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One level of the map: its boxes, the lines between them, what's selected, and its right-click
/// menus. Each level of the map (World, System, Component, and later ones) derives from this.
/// </summary>
/// <remarks>
/// A level reloads its boxes whenever the open system changes.
/// </remarks>
public abstract partial class MapLevelViewModel : ObservableObject
{
  [ObservableProperty]
  private LinkingViewModel? linking;

  private readonly List<CodeBoxRef> expanded = new List<CodeBoxRef>();
  private RelayCommand<BoxOpenRequest?>? openBox;
  private RelayCommand? openSelectedInNewTab;
  private RelayCommand? splitSelectedToNewWindow;
  private readonly List<CodeBoxRef> collapsed = new List<CodeBoxRef>();
  private readonly List<HiddenBoxViewModel> hidden = new List<HiddenBoxViewModel>();
  private readonly HashSet<string> shownByHand = new HashSet<string>();
  private readonly HashSet<string> shownRemovedByHand = new HashSet<string>();
  private HashSet<string> diffsOnlyHiddenKeys = new HashSet<string>();
  private HashSet<string> removedHiddenKeys = new HashSet<string>();
  private List<HiddenBoxViewModel> hiddenByView = new List<HiddenBoxViewModel>();
  private List<MapLineViewModel> allLines = new List<MapLineViewModel>();
  private HashSet<string> offScreenKeys = new HashSet<string>();
  private bool isDiffsOnly;
  private bool isPrimarilyNodes;
  private bool isShowingRemoved = true;
  private CodeBoxRef? cutNode;
  private bool isEveryBoxHiddenByView;
  private readonly HashSet<string> connectionsShownTo = new HashSet<string>();
  private readonly HashSet<string> connectionsShownFrom = new HashSet<string>();
  private readonly HashSet<(string Source, string Target)> connectionsShownBetween = new HashSet<(string Source, string Target)>();
  private bool areConnectionsHidden;
  private readonly Func<CodeSpotDto, Task>? openInEditor;
  private readonly List<ItemIdChange> pendingIdChanges = new List<ItemIdChange>();
  private bool isShown = true;
  private bool isOutOfDate;
  private int reloadNumber;
  private Task latestReload = Task.CompletedTask;
  private readonly CommentMenu commentMenu;
  private readonly RegionMenu regionMenu;
  private readonly RegionMoves regionMoves;
  private IReadOnlyList<MapMenuItemViewModel>? ownMapMenuItems;
  private MenuWithRegionItems? lastMenuWithRegionItems;
  private RegionTargetsDto? regionTargets;
  private int regionDragNumber;

  /// <summary>
  /// Creates a level of the open system's map whose boxes have no code to open.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="dialogs">Shows dialogs and messages.</param>
  /// <param name="activity">Runs the level's slow work, with the map busy meanwhile.</param>
  protected MapLevelViewModel(IOpenSystem openSystem, IDialogService dialogs, MapActivity activity)
  {
    OpenSystem = openSystem;
    Dialogs = dialogs;
    Activity = activity;
    Selection = new MapSelection(() => AllBoxes, () => Lines);
    Selection.Changed += OnSelectionObjectChanged;
    commentMenu = new CommentMenu(openSystem, dialogs, SelectionPlace, InsidePlace);
    regionMenu = new RegionMenu(openSystem, dialogs, activity, () => ScopeRef, () => MenuSpot, SelectedRegionItems, SubRegionsShownInSelected, CanEdit);
    regionMoves = new RegionMoves(openSystem, dialogs, activity);
    Comments = new CommentThreadsViewModel(openSystem, dialogs, activity, () => ThreadView, () => AllBoxes.ToList(), () => Lines.ToList(), TargetOf, TargetOf);
    Comments.ThreadRevealed += OnThreadRevealed;
    openSystem.Changed += OnOpenSystemChanged;
    activity.PropertyChanged += OnActivityPropertyChanged;
  }

  /// <summary>
  /// Creates a level of the open system's map whose boxes can open their code in the code editor.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="dialogs">Shows dialogs and messages.</param>
  /// <param name="activity">Runs the level's slow work, with the map busy meanwhile.</param>
  /// <param name="openInEditor">Opens a box's code, or shows why it can't be opened.</param>
  protected MapLevelViewModel(IOpenSystem openSystem, IDialogService dialogs, MapActivity activity, Func<CodeSpotDto, Task> openInEditor)
    : this(openSystem, dialogs, activity)
  {
    this.openInEditor = openInEditor;
  }

  /// <summary>
  /// The system shown.
  /// </summary>
  public IOpenSystem OpenSystem { get; }

  /// <summary>
  /// Runs the map's slow work, with the map busy meanwhile. Shared by every level of the open
  /// system.
  /// </summary>
  public MapActivity Activity { get; }

  /// <summary>
  /// The boxes and lines selected on this level. Screen state: kept while the system is open.
  /// </summary>
  public MapSelection Selection { get; }

  /// <summary>
  /// The open plan's comment threads on this level, matched to what it draws, and which markers
  /// are open. Read again after each reload; none with no plan open.
  /// </summary>
  public CommentThreadsViewModel Comments { get; }

  /// <summary>
  /// Raised when the user asks for a change to how this level is shown that only the map can make,
  /// such as fitting every box in view.
  /// </summary>
  public event EventHandler<MapViewRequest>? ViewRequested;

  /// <summary>
  /// One box per item on this level.
  /// </summary>
  public ObservableCollection<MapBoxViewModel> Boxes { get; } = new ObservableCollection<MapBoxViewModel>();

  /// <summary>
  /// The level's hidden onion layers that aren't in a region. They aren't drawn, but their room stays
  /// empty.
  /// </summary>
  public IReadOnlyList<MapBoxViewModel> HiddenLayers { get; private set; } = Array.Empty<MapBoxViewModel>();

  /// <summary>
  /// One line per link between the items on this level.
  /// </summary>
  public ObservableCollection<MapLineViewModel> Lines { get; } = new ObservableCollection<MapLineViewModel>();

  /// <summary>
  /// Every box on this level, with the boxes shown inside expanded ones.
  /// </summary>
  public IEnumerable<MapBoxViewModel> AllBoxes => Boxes.SelectMany(box => box.WithDescendants());

  /// <summary>
  /// Whether the map folds a run of expanded boxes that each show only the next into one box.
  /// Only levels that show code do: code levels and component levels.
  /// </summary>
  public virtual bool FoldsBoxes => false;

  /// <summary>
  /// Whether the box is drawn picked out as another copy of what the selected box stands for. Only
  /// a method flow, which draws a member as often as it's used, has copies.
  /// </summary>
  public virtual bool IsHighlighted(MapBoxViewModel box) => false;

  /// <summary>
  /// Whether the line goes to or from a selected box shown on the level, or a box shown inside one.
  /// False when no box is selected.
  /// </summary>
  public bool IsConnectedToSelection(MapLineViewModel line)
  {
    HashSet<string> selectedKeys = Selection.ShownBoxes()
      .SelectMany(box => box.WithDescendants())
      .Select(box => box.Key)
      .ToHashSet();
    return selectedKeys.Contains(line.SourceKey) || selectedKeys.Contains(line.TargetKey);
  }

  /// <summary>
  /// The boxes hidden on this level: the ones hidden with Hide, in the order they were hidden, then
  /// the ones Diffs Only hides, in map order. Screen state: kept while the system is open, never saved.
  /// </summary>
  public IReadOnlyList<HiddenBoxViewModel> HiddenBoxes => hidden.Concat(hiddenByView).ToList();

  /// <summary>
  /// The warning shown above the map while a mismatched line is selected: which build unit its far
  /// end is in, and when that build unit's code was last generated. For a selected line whose code
  /// uses a build unit no saved link joins it to, says so. For a selected line whose change in the
  /// open plan no longer lines up, says why. Null otherwise.
  /// </summary>
  public string? MismatchText
  {
    get
    {
      MapLineViewModel? line = Selection.SingleLine;
      if (line?.IsMissingReference == true)
      {
        return MissingReferenceText(line);
      }

      MismatchDto? mismatch = line?.Mismatch;
      if (mismatch is null)
      {
        return line?.PlanProblem;
      }

      if (!mismatch.CanRefresh)
      {
        return string.Format(CultureInfo.CurrentCulture, MapText.MismatchGoneFormat, mismatch.BuildUnitName);
      }

      string generated = BoxStatus.Of(mismatch.LastGeneratedAt, null, false).StatusText;
      return string.Format(CultureInfo.CurrentCulture, MapText.MismatchFormat, mismatch.BuildUnitName, generated);
    }
  }

  /// <summary>
  /// Whether the warning above the map offers Refresh: only for a mismatched line, since refreshing
  /// doesn't add a missing reference.
  /// </summary>
  public bool IsMismatchRefreshShown => Selection.SingleLine?.Mismatch is not null;

  /// <summary>
  /// The entries of the menu shown when empty space on this level is right-clicked: the level's
  /// own, Add Region where the level holds regions, and Comment while a plan is open.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> MapMenuItems
  {
    get
    {
      // Made once and kept, so the menu isn't rebuilt after every change.
      ownMapMenuItems ??= LevelMapMenuItems.Concat(regionMenu.MapItems()).ToList();

      return commentMenu.WithInsideItem(ownMapMenuItems);
    }
  }

  /// <summary>
  /// Where a menu was last opened, for what it adds to go there; null before one's been opened.
  /// </summary>
  public MapDropSpot? MenuSpot { get; set; }

  /// <summary>
  /// The entries of the menu shown when a box on this level is right-clicked. With several shown
  /// items selected, the entries that act on all of them; otherwise the level's own, and Revert
  /// Change when the open plan changes the selected box. A region has its own.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> BoxMenuItems
  {
    get
    {
      if (HasSeveralSelected())
      {
        return commentMenu.WithSelectionItem(WithRegionItems(SelectionMenuItems));
      }

      // The level's own list is kept as is when nothing is added, so the menu isn't rebuilt.
      MapBoxViewModel? box = Selection.SingleBox;
      if (box?.IsRegion == true)
      {
        IReadOnlyList<MapMenuItemViewModel> regionItems = WithRevert(WithOpenAndExpand(regionMenu.RegionItems()), box);
        return commentMenu.WithSelectionItem(regionItems);
      }

      IReadOnlyList<MapMenuItemViewModel> items = WithRegionItems(WithShowConnectedNodes(LevelBoxMenuItems, box));
      return commentMenu.WithSelectionItem(WithRevert(items, box));
    }
  }

  /// <summary>
  /// The entries of the menu shown when a line on this level is right-clicked. With several shown
  /// items selected, the entries that act on all of them; otherwise the level's own, and Revert
  /// Change when the open plan changes the selected link.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> LineMenuItems
  {
    get
    {
      if (HasSeveralSelected())
      {
        return commentMenu.WithSelectionItem(WithRegionItems(SelectionMenuItems));
      }

      MapLineViewModel? line = Selection.SingleLine;
      IReadOnlyList<MapMenuItemViewModel> items = IsRegionConnectionSelected() ? RegionConnectionMenuItems() : LevelLineMenuItems;
      if (IsChangedByOpenPlan(line?.PlanLook) && line?.Link is not null)
      {
        items = items.Append(new MapMenuItemViewModel(MapText.RevertChange, RevertSelectedLineChangeCommand)).ToList();
      }

      if (line is not null && TargetOf(line) is null)
      {
        return items;
      }

      return commentMenu.WithSelectionItem(items);
    }
  }

  private IReadOnlyList<MapMenuItemViewModel> WithOpenAndExpand(IReadOnlyList<MapMenuItemViewModel> regionItems)
  {
    if (regionItems.Count == 0)
    {
      return regionItems;
    }

    return new[]
    {
      new MapMenuItemViewModel(MapText.Open, OpenBoxCommand),
      OpenInNewTabMenuItem(),
      SplitToNewWindowMenuItem(),
      ExpandOrCollapseMenuItem(),
    }.Concat(regionItems).ToList();
  }

  private IReadOnlyList<MapMenuItemViewModel> WithRegionItems(IReadOnlyList<MapMenuItemViewModel> items)
  {
    IReadOnlyList<MapMenuItemViewModel> regionItems = regionMenu.NodeItems();
    if (regionItems.Count == 0)
    {
      return items;
    }

    // The last list is kept while it's made of the same ones, so an open menu isn't rebuilt.
    MenuWithRegionItems? last = lastMenuWithRegionItems;
    if (last is null || !ReferenceEquals(last.Items, items) || !ReferenceEquals(last.RegionItems, regionItems))
    {
      last = new MenuWithRegionItems(items, regionItems, items.Concat(regionItems).ToList());
      lastMenuWithRegionItems = last;
    }

    return last.All;
  }

  /// <summary>
  /// The entries that act on every shown selected item, for the menu of a selection of several.
  /// </summary>
  public virtual IReadOnlyList<MapMenuItemViewModel> SelectionMenuItems => RemoveSelectionMenuItems();

  /// <summary>
  /// Whether a menu has anything to show. A menu with no entries isn't opened; one whose entries
  /// are all off still is.
  /// </summary>
  public bool HasMenuItems(IReadOnlyList<MapMenuItemViewModel> menu) => menu.Count > 0;

  /// <summary>
  /// Selects what a right-click on a box (or on empty space, for null) acts on: a box already
  /// selected keeps the whole selection; any other box becomes the only one selected.
  /// </summary>
  public void SelectForMenu(MapBoxViewModel? box)
  {
    if (box is not null && Selection.Contains(box.Key))
    {
      return;
    }

    if (box is null)
    {
      Selection.Clear();
      return;
    }

    Selection.Replace(box);
  }

  /// <summary>
  /// Selects what a right-click on a line acts on: a line already selected keeps the whole
  /// selection; any other line becomes the only item selected.
  /// </summary>
  public void SelectForMenu(MapLineViewModel line)
  {
    if (Selection.Contains(line))
    {
      return;
    }

    Selection.Replace(line);
  }

  /// <summary>
  /// The level's own entries of the empty-space menu.
  /// </summary>
  protected abstract IReadOnlyList<MapMenuItemViewModel> LevelMapMenuItems { get; }

  /// <summary>
  /// The level's own entries of the box menu.
  /// </summary>
  protected abstract IReadOnlyList<MapMenuItemViewModel> LevelBoxMenuItems { get; }

  /// <summary>
  /// Which threads the level shows, and what a comment on its empty space is inside: the world
  /// view, or the system, component, code box or member the level looks at.
  /// </summary>
  protected abstract ThreadViewRef ThreadView { get; }

  /// <summary>
  /// The level's own entries of the line menu. None on levels without lines.
  /// </summary>
  protected virtual IReadOnlyList<MapMenuItemViewModel> LevelLineMenuItems { get; } = Array.Empty<MapMenuItemViewModel>();

  /// <summary>
  /// Whether the system can only be looked at: another app holds its edit lock. Every item that
  /// changes the system is off (adding, editing, removing, generating code and linking); opening,
  /// expanding and hiding stay on.
  /// </summary>
  public bool IsReadOnly => !OpenSystem.CanEdit;

  /// <summary>
  /// What's shown on the level while it has no boxes: how to add one.
  /// </summary>
  public abstract string EmptyHint { get; }

  /// <summary>
  /// Whether the level has no boxes, so its <see cref="ShownEmptyHint"/> is shown.
  /// </summary>
  public bool IsEmpty => Boxes.Count == 0;

  /// <summary>
  /// What's shown on the level while it has no boxes: that nothing in the plan changes here when
  /// Show Only Diffs is on and it and Show Removed hid every box; otherwise the level's own
  /// <see cref="EmptyHint"/>.
  /// </summary>
  public string ShownEmptyHint => isEveryBoxHiddenByView ? MapText.DiffsOnlyEmptyHint : EmptyHint;

  /// <inheritdoc />
  /// <remarks>A change to <see cref="EmptyHint"/> changes <see cref="ShownEmptyHint"/> too.</remarks>
  protected override void OnPropertyChanged(PropertyChangedEventArgs e)
  {
    base.OnPropertyChanged(e);
    if (e.PropertyName == nameof(EmptyHint))
    {
      OnPropertyChanged(nameof(ShownEmptyHint));
    }
  }

  /// <summary>
  /// How far down the map this level is: 0 for the world view, one more for each level below.
  /// </summary>
  public abstract int Depth { get; }

  /// <summary>
  /// Opens a box's item to show the level below it, if it has one, the way the request says. Run
  /// by a double-click (with or without the command key), a middle-click and the box menu's opens.
  /// </summary>
  public IRelayCommand<BoxOpenRequest?> OpenBoxCommand
  {
    get
    {
      openBox ??= new RelayCommand<BoxOpenRequest?>(OpenRequested, CanOpenRequested);

      return openBox;
    }
  }

  /// <summary>
  /// Opens the one selected box's item in a new tab in front, as the box menu's Open in New Tab
  /// does.
  /// </summary>
  public IRelayCommand OpenSelectedInNewTabCommand
  {
    get
    {
      openSelectedInNewTab ??= new RelayCommand(() => OpenSelected(OpenWay.NewTabInFront), CanOpenSelected);

      return openSelectedInNewTab;
    }
  }

  /// <summary>
  /// The box menu's Open in New Tab, which goes right after its Open.
  /// </summary>
  protected MapMenuItemViewModel OpenInNewTabMenuItem() => new MapMenuItemViewModel(MapText.OpenInNewTab, OpenSelectedInNewTabCommand);

  /// <summary>
  /// Opens the one selected box's item in a new window, from the box menu.
  /// </summary>
  public IRelayCommand SplitSelectedToNewWindowCommand
  {
    get
    {
      splitSelectedToNewWindow ??= new RelayCommand(() => OpenSelected(OpenWay.NewWindow), CanOpenSelected);

      return splitSelectedToNewWindow;
    }
  }

  /// <summary>
  /// The box menu's Split to New Window, which goes right after its Open in New Tab.
  /// </summary>
  protected MapMenuItemViewModel SplitToNewWindowMenuItem() => new MapMenuItemViewModel(MapText.SplitToNewWindow, SplitSelectedToNewWindowCommand);

  /// <summary>
  /// Opens a place in a new tab or a new window, or a region in any way. Set by the map; null for a
  /// level on its own, which opens every place in place, and no regions.
  /// </summary>
  public Action<MapPlace, OpenWay>? OpenElsewhere { get; set; }

  /// <summary>
  /// Opens a box's item, the way given. A null box opens the one selected box, where the level
  /// allows it.
  /// </summary>
  protected abstract void OpenBox(MapBoxViewModel? box, OpenWay way);

  /// <summary>
  /// Whether a box's item opens. A null box asks about the one selected box, where the level
  /// allows it.
  /// </summary>
  protected abstract bool CanOpenBox(MapBoxViewModel? box);

  /// <summary>
  /// Opens the one selected box's item, the way given.
  /// </summary>
  protected void OpenSelected(OpenWay way)
  {
    MapBoxViewModel? selected = Selection.SingleBox;
    OpenItemOf(selected, way);
  }

  // A region opens the same way on every level; anything else is up to the level.
  private void OpenItemOf(MapBoxViewModel? box, OpenWay way)
  {
    if (RegionToOpen(box) is ItemId regionId)
    {
      OpenElsewhere?.Invoke(MapPlace.ForRegion(regionId), way);
      return;
    }

    OpenBox(box, way);
  }

  private bool CanOpenItemOf(MapBoxViewModel? box) => RegionToOpen(box) is null ? CanOpenBox(box) : OpenElsewhere is not null;

  private ItemId? RegionToOpen(MapBoxViewModel? box) => (box ?? Selection.SingleBox)?.RegionId;

  private bool CanOpenSelected()
  {
    MapBoxViewModel? selected = Selection.SingleBox;

    return CanOpenItemOf(selected);
  }

  private void OpenRequested(BoxOpenRequest? request)
  {
    MapBoxViewModel? box = request?.Box;
    OpenWay way = request?.Way ?? OpenWay.InPlace;
    OpenItemOf(box, way);
  }

  private bool CanOpenRequested(BoxOpenRequest? request)
  {
    MapBoxViewModel? box = request?.Box;

    return CanOpenItemOf(box);
  }

  /// <summary>
  /// Opens a place the way given: in place through the level's own open, otherwise through
  /// <see cref="OpenElsewhere"/>.
  /// </summary>
  /// <param name="place">The place the box opens.</param>
  /// <param name="way">Where it opens.</param>
  /// <param name="openInPlace">The level's own open, in the tab shown.</param>
  protected void OpenAt(MapPlace place, OpenWay way, Action openInPlace)
  {
    if (way == OpenWay.InPlace || OpenElsewhere is null)
    {
      openInPlace();
      return;
    }

    OpenElsewhere(place, way);
  }

  /// <summary>
  /// Tells the box opens to check again whether they can run.
  /// </summary>
  protected void NotifyCanOpenBoxChanged()
  {
    OpenBoxCommand.NotifyCanExecuteChanged();
    OpenSelectedInNewTabCommand.NotifyCanExecuteChanged();
    SplitSelectedToNewWindowCommand.NotifyCanExecuteChanged();
  }

  /// <summary>
  /// The level's own remove for one selected item, which asks first when it removes a box.
  /// <see cref="RemoveSelectedCommand"/> runs it when one item is selected.
  /// </summary>
  protected abstract IAsyncRelayCommand RemoveOneCommand { get; }

  /// <summary>
  /// The source points a box's item has: where links can start from. None on levels whose items
  /// can't be linked, and while the level is read only. A region has its own on every level.
  /// </summary>
  public IReadOnlyList<SourcePointDto> SourcePointsOf(MapBoxViewModel box)
  {
    if (IsReadOnly)
    {
      return Array.Empty<SourcePointDto>();
    }

    return box.IsRegion ? OpenSystem.SourcePointsOn(ItemKind.Region) : ItemSourcePointsOf(box);
  }

  /// <summary>
  /// Starts drawing a link from a box's source point: selects the box at once, and asks Core in the
  /// background what each other box can make of it. Only called on levels whose items have source
  /// points.
  /// </summary>
  public virtual void StartLinking(MapBoxViewModel box, SourcePointDto sourcePoint)
  {
    if (IsReadOnly)
    {
      return;
    }

    Selection.Replace(box);
    LinkingViewModel linking = new LinkingViewModel(box, sourcePoint);
    Linking = linking;
    _ = FillTargets(linking, EndOf(box));
  }

  /// <summary>
  /// Where the last palette drop on this level was, for the box it adds to go there; null once
  /// the map has placed it, or with no drop pending.
  /// </summary>
  public MapDropSpot? PendingDropSpot { get; private set; }

  /// <summary>
  /// Takes in a palette entry dropped at <paramref name="spot"/>, on <paramref name="into"/>, on
  /// <paramref name="onLine"/>, or on empty space, and gives where its draft goes once applied. A
  /// region is saved with its spot, so it isn't left pending.
  /// </summary>
  public PlanDraftPlace DropFromPalette(PaletteItemViewModel item, MapDropSpot spot, MapBoxViewModel? into, MapLineViewModel? onLine = null)
  {
    if (item.Kind == PaletteItemKind.Region && ScopeRef is CodeScopeRef level)
    {
      return PlanDraftPlace.ForRegion(level, spot);
    }

    PendingDropSpot = spot;
    return onLine is null ? DraftPlaceFor(item, into) : DraftPlaceOnLine(item, onLine);
  }

  /// <summary>
  /// Gives the pending drop spot to the map, which places the next new box there.
  /// </summary>
  public MapDropSpot? TakePendingDropSpot()
  {
    MapDropSpot? spot = PendingDropSpot;
    PendingDropSpot = null;
    return spot;
  }

  /// <summary>
  /// Finishes the link being drawn on a box: links to it if it can be the target, cancels if it
  /// can't, and keeps linking if it's the link's own source. Does nothing when no link is being
  /// drawn.
  /// </summary>
  public async Task FinishLinkingOn(MapBoxViewModel box)
  {
    LinkingViewModel? linking = Linking;
    if (linking is null)
    {
      return;
    }

    await linking.TargetsReady;
    if (Linking != linking)
    {
      return;
    }

    LinkTargetDto? verdict = linking.VerdictFor(box);
    if (verdict is null)
    {
      return;
    }

    CancelLinking();
    if (verdict.Value.Pair is not LinkPairDto pair)
    {
      return;
    }

    LinkEndRef target = EndOf(box);
    IntegrationRef link = LinkFrom(linking, target, pair);
    await AddLink(link);
  }

  /// <summary>
  /// Finishes the link being drawn on empty space: asks for a new item there and links to it, or
  /// makes nothing if the user backs out. A link from a region is only cancelled, since a region
  /// isn't added this way. Does nothing when no link is being drawn.
  /// </summary>
  public async Task FinishLinkingInEmptySpace()
  {
    LinkingViewModel? linking = Linking;
    if (linking is null)
    {
      return;
    }

    await linking.TargetsReady;
    if (Linking != linking)
    {
      return;
    }

    CancelLinking();
    if (linking.Source.IsRegion || linking.Targets!.Pairs.Count == 0)
    {
      return;
    }

    LinkEndRef? target = await AddItemForLink();
    if (target is null)
    {
      return;
    }

    LinkPairDto firstPair = linking.Targets.Pairs[0];
    IntegrationRef link = LinkFrom(linking, target.Value, firstPair);
    await AddLink(link);
  }

  /// <summary>
  /// Asks the map to zoom and pan so every box on this level is in view.
  /// </summary>
  public void RequestFitToView() => ViewRequested?.Invoke(this, MapViewRequest.FitToView);

  /// <summary>
  /// Asks the map to lay every box on this level out again, then fit them all in view.
  /// </summary>
  public void RequestResetLayout() => ViewRequested?.Invoke(this, MapViewRequest.ResetLayout);

  /// <summary>
  /// How far the map last showed this level zoomed and panned; null before it was shown. The map
  /// notes it as it changes.
  /// </summary>
  public MapViewSpot? View { get; private set; }

  /// <summary>
  /// The view the map is asked to go back to with <see cref="RestoreView"/>; null until then.
  /// </summary>
  public MapViewSpot? PendingView { get; private set; }

  /// <summary>
  /// Notes how far the map shows this level zoomed and panned now. Called by the map.
  /// </summary>
  public void NoteView(MapViewSpot view) => View = view;

  /// <summary>
  /// Asks the map to zoom and pan this level back to a view kept earlier.
  /// </summary>
  public void RestoreView(MapViewSpot view)
  {
    PendingView = view;
    ViewRequested?.Invoke(this, MapViewRequest.RestoreView);
  }

  /// <summary>
  /// Selects the box with this key, without moving the view. Does nothing when the level has no
  /// such box.
  /// </summary>
  public void Select(string key)
  {
    MapBoxViewModel? box = AllBoxes.FirstOrDefault(candidate => candidate.Key == key);
    if (box is null)
    {
      return;
    }

    Selection.Replace(box);
  }

  /// <summary>
  /// The map level this is, as Core names it: what a region made here is kept with. Null for a
  /// level that holds no regions.
  /// </summary>
  public abstract CodeScopeRef? ScopeRef { get; }

  /// <summary>
  /// The level View → Find searches from: null for the world and system levels, which search the
  /// whole system as their inside.
  /// </summary>
  public virtual CodeScopeRef? FindScope => null;

  /// <summary>
  /// Selects the box with this key and asks the map to center on it, showing it first if it's
  /// hidden. Does nothing when the level has no such box.
  /// </summary>
  public void SelectAndCenter(string key)
  {
    ShowIfHidden(new[] { key });

    MapBoxViewModel? box = AllBoxes.FirstOrDefault(candidate => candidate.Key == key);
    if (box is null)
    {
      return;
    }

    Selection.Replace(box);
    ViewRequested?.Invoke(this, MapViewRequest.CenterOnSelectedBox);
  }

  /// <summary>
  /// Shows a thread from the comments list: brings back its target boxes that are hidden, then,
  /// once its targets are matched to what's drawn, opens it alone at its marker, selects the boxes
  /// and lines it's on and asks to center on them. An inside thread selects nothing.
  /// </summary>
  public void Reveal(ListedThreadDto listed)
  {
    List<string> targetKeys = listed.Thread.Place.Targets
      .Select(PlanItemRefs.BoxKeyOf)
      .OfType<string>()
      .ToList();
    ShowIfHidden(targetKeys);
    Comments.Reveal(listed.Thread.Id);
  }

  // Shows again the boxes with these keys that are hidden; the rest are left as they are.
  private void ShowIfHidden(IReadOnlyCollection<string> keys)
  {
    List<HiddenBoxViewModel> hiddenBoxes = HiddenBoxes.Where(hiddenBox => keys.Contains(hiddenBox.Key)).ToList();
    if (hiddenBoxes.Count == 0)
    {
      return;
    }

    Show(hiddenBoxes);
  }

  // A revealed thread's drawn boxes and lines become the selection, and the map centers on them.
  private void OnThreadRevealed(object? sender, ThreadMatch? match)
  {
    if (match is null)
    {
      return;
    }

    Selection.Replace(match.BoxKeys, match.Lines);
    ViewRequested?.Invoke(this, MapViewRequest.CenterOnSelectedBox);
  }

  /// <summary>
  /// Whether View → Diffs → Show Only Diffs is on: the level also hides every box Core marks outside
  /// the open plan's diffs (<see cref="MapBoxViewModel.DiffMarks"/>), apart from the ones brought back
  /// by hand. Turning it off shows those boxes again and forgets which were brought back; boxes
  /// hidden with Hide stay hidden. Screen state, never saved.
  /// </summary>
  public bool IsDiffsOnly
  {
    get => isDiffsOnly;
    set
    {
      if (!SetProperty(ref isDiffsOnly, value))
      {
        return;
      }

      if (!value)
      {
        shownByHand.Clear();
      }

      ReloadWhenShown();
    }
  }

  /// <summary>
  /// Whether View → Diffs → Primarily Nodes is on: while <see cref="IsDiffsOnly"/>, the level
  /// hides the boxes Core marks outside the primary diffs (<see cref="DiffMarksDto.OutsidePrimary"/>
  /// in <see cref="MapBoxViewModel.DiffMarks"/>) instead, which also leaves out the
  /// unchanged targets of changed lines. Screen state, never saved.
  /// </summary>
  public bool IsPrimarilyNodes
  {
    get => isPrimarilyNodes;
    set
    {
      if (!SetProperty(ref isPrimarilyNodes, value))
      {
        return;
      }

      if (IsDiffsOnly)
      {
        ReloadWhenShown();
      }
    }
  }

  /// <summary>
  /// Whether View → Diffs → Show Removed is on. Set on every level by the map; it starts on.
  /// Turning it on or off reloads the level, whether or not <see cref="IsDiffsOnly"/> is on.
  /// Turning it on forgets the removed boxes brought back by hand. Screen state, never saved.
  /// </summary>
  public bool IsShowingRemoved
  {
    get => isShowingRemoved;
    set
    {
      if (!SetProperty(ref isShowingRemoved, value))
      {
        return;
      }

      if (value)
      {
        shownRemovedByHand.Clear();
      }

      ReloadWhenShown();
    }
  }

  /// <summary>
  /// The code item cut for a move, whose box is marked <see cref="MapBoxViewModel.IsCut"/> on
  /// this level; null when nothing is cut. Set on every level by the map.
  /// </summary>
  public CodeBoxRef? CutNode
  {
    get => cutNode;
    set
    {
      if (SetProperty(ref cutNode, value))
      {
        MarkCutBox();
      }
    }
  }

  /// <summary>
  /// Turns Diffs Only off on every level, as Show All Hidden does while it's on. Set by the map;
  /// null for a level on its own, which turns it off only on itself.
  /// </summary>
  public Action? TurnOffDiffsOnly { get; set; }

  /// <summary>
  /// Turns Show Removed back on for every level, as Show All Hidden does while it's off. Set by the map;
  /// null for a level on its own, which turns it on only on itself.
  /// </summary>
  public Action? TurnOnShowRemoved { get; set; }

  /// <summary>
  /// Whether the level is on screen. A hidden level doesn't rebuild when the system changes; it
  /// catches up when it's shown again. True when created.
  /// </summary>
  public bool IsShown
  {
    get => isShown;
    set
    {
      if (!SetProperty(ref isShown, value) || !value || !isOutOfDate)
      {
        return;
      }

      RequestReload();
    }
  }

  /// <summary>
  /// Stops following the open system's changes, for a level that's gone for good.
  /// </summary>
  public void Close()
  {
    OpenSystem.Changed -= OnOpenSystemChanged;
    Activity.PropertyChanged -= OnActivityPropertyChanged;
    IsClosed = true;
  }

  /// <summary>
  /// Whether the level is gone for good, so Back and Forward refuse it without showing it.
  /// </summary>
  public bool IsClosed { get; private set; }

  /// <summary>
  /// Whether a map action is running. The level's commands wait until it's done, and the map
  /// takes only pan and zoom meanwhile.
  /// </summary>
  public bool IsBusy => Activity.IsBusy;

  /// <summary>
  /// Rebuilds the level from the open system, for a change to how it's shown that the open system
  /// doesn't know about.
  /// </summary>
  public void Refresh() => ReloadWhenShown();

  /// <summary>
  /// Stops drawing a link without making anything. The source stays selected.
  /// </summary>
  public void CancelLinking() => Linking = null;

  /// <summary>
  /// Shows hidden boxes again, with their lines, right away. A box Diffs Only hid stays shown while
  /// it's on, and a box Show Removed hid stays shown, with its wholly removed lines, while it's off.
  /// Boxes not hidden are ignored.
  /// </summary>
  public void Show(IEnumerable<HiddenBoxViewModel> boxes)
  {
    List<HiddenBoxViewModel> shown = boxes.ToList();
    int removedCount = hidden.RemoveAll(shown.Contains);
    List<string> broughtBack = hiddenByView
      .Where(shown.Contains)
      .Select(box => box.Key)
      .ToList();

    if (removedCount == 0 && broughtBack.Count == 0)
    {
      return;
    }

    BringBackHiddenByView(broughtBack);
    OnHiddenChanged();
  }

  /// <summary>
  /// Asks the user things.
  /// </summary>
  protected IDialogService Dialogs { get; }

  /// <summary>
  /// The boxes expanded in place on this level. Screen state: kept while the system is open.
  /// </summary>
  protected IReadOnlyCollection<CodeBoxRef> Expanded => expanded;

  /// <summary>
  /// The boxes collapsed on this level, so the ones that start open (the context boxes around nodes
  /// from outside the scope) stay closed. Screen state: kept while the system is open.
  /// </summary>
  protected IReadOnlyCollection<CodeBoxRef> Collapsed => collapsed;

  /// <summary>
  /// The line menu's Refresh entry when the selected line is mismatched with a build unit that's
  /// still there; otherwise nothing.
  /// </summary>
  protected IEnumerable<MapMenuItemViewModel> RefreshMenuItems()
  {
    if (!CanRefreshMismatched())
    {
      yield break;
    }

    yield return new MapMenuItemViewModel(MapText.Refresh, RefreshMismatchedCommand);
  }

  /// <summary>
  /// The line menu's Show Breakdown entry when the selected line is a roll-up; otherwise nothing.
  /// </summary>
  protected IEnumerable<MapMenuItemViewModel> BreakdownMenuItems()
  {
    if (!IsRollUpSelected())
    {
      yield break;
    }

    yield return new MapMenuItemViewModel(MapText.ShowBreakdown, ShowBreakdownCommand);
  }

  /// <summary>
  /// The source points a box's item has. Levels whose items can be linked override it.
  /// </summary>
  protected virtual IReadOnlyList<SourcePointDto> ItemSourcePointsOf(MapBoxViewModel box) => Array.Empty<SourcePointDto>();

  /// <summary>
  /// Whether the system can be changed from this level now: no other app holds its edit lock.
  /// Every command that changes the system checks it.
  /// </summary>
  protected bool CanEdit() => !IsReadOnly && !IsBusy;

  /// <summary>
  /// Generates (or refreshes) a build unit's code, showing the map as busy. Levels that show code
  /// lines override it; it does nothing elsewhere.
  /// </summary>
  protected virtual Task GenerateBuildUnit(BuildUnitRef buildUnit) => Task.CompletedTask;

  /// <summary>
  /// The box menu entry that expands the selected box, or collapses it when it's expanded.
  /// </summary>
  protected MapMenuItemViewModel ExpandOrCollapseMenuItem()
  {
    if (Selection.SingleBox?.ShowsContents == true)
    {
      return new MapMenuItemViewModel(MapText.Collapse, CollapseCommand);
    }

    return new MapMenuItemViewModel(MapText.Expand, ExpandCommand);
  }

  /// <summary>
  /// The box menu entry that hides the selected box.
  /// </summary>
  protected MapMenuItemViewModel HideMenuItem() => new MapMenuItemViewModel(MapText.Hide, HideCommand);

  /// <summary>The box menu's Show Connections To This: enabled while connections are hidden.</summary>
  protected MapMenuItemViewModel ShowConnectionsToMenuItem() => new MapMenuItemViewModel(MapText.ShowConnectionsTo, ShowConnectionsToCommand);

  /// <summary>The box menu's Show Connections From This: enabled while connections are hidden.</summary>
  protected MapMenuItemViewModel ShowConnectionsFromMenuItem() => new MapMenuItemViewModel(MapText.ShowConnectionsFrom, ShowConnectionsFromCommand);

  /// <summary>
  /// The link end a box's item is. Only called on levels whose items have source points, which
  /// override it.
  /// </summary>
  protected virtual LinkEndRef LinkEndOf(MapBoxViewModel box)
  {
    throw new NotSupportedException("Items on this level can't be linked.");
  }

  /// <summary>
  /// The item a box on this level is, as a plan names it, for Revert Change; null on levels whose
  /// boxes a plan can't revert.
  /// </summary>
  protected virtual PlanItemRef? PlanItemOf(MapBoxViewModel box) => null;

  /// <summary>
  /// What a comment on a box is on, or null when the box can't be commented on.
  /// </summary>
  protected NoteTargetRef? TargetOf(MapBoxViewModel box)
  {
    PlanItemRef? itemOnLevel = PlanItemOf(box);
    return PlanItemRefs.NoteTargetOf(box, itemOnLevel);
  }

  /// <summary>
  /// What a comment on a line is on: the line between its two boxes, with its pattern; null when
  /// either box can't be commented on.
  /// </summary>
  protected virtual NoteTargetRef? TargetOf(MapLineViewModel line)
  {
    MapBoxViewModel? source = AllBoxes.FirstOrDefault(box => box.Key == line.SourceKey);
    MapBoxViewModel? target = AllBoxes.FirstOrDefault(box => box.Key == line.TargetKey);
    if (source is null || target is null || TargetOf(source)?.Item is not PlanItemRef from || TargetOf(target)?.Item is not PlanItemRef to)
    {
      return null;
    }

    NoteLineRef noteLine = PlanItemRefs.NoteLineOf(line, from, to, OpenSystem.IntegrationPatterns);
    return NoteTargetRef.ForLine(noteLine);
  }

  /// <summary>
  /// Where a palette draft dropped on this level goes once applied: nowhere in particular, unless
  /// the level says otherwise.
  /// </summary>
  protected virtual PlanDraftPlace DraftPlaceFor(PaletteItemViewModel item, MapBoxViewModel? into) => PlanDraftPlace.None;

  /// <summary>
  /// Where a palette draft dropped on a line goes once applied: where one dropped on empty space
  /// would, unless the level says otherwise.
  /// </summary>
  protected virtual PlanDraftPlace DraftPlaceOnLine(PaletteItemViewModel item, MapLineViewModel line) => DraftPlaceFor(item, null);

  /// <summary>
  /// Asks the user for a new item to link to, adds it, and gives its link end, or null if the user
  /// backs out. Only called on levels whose items have source points, which override it.
  /// </summary>
  protected virtual Task<LinkEndRef?> AddItemForLink() => Task.FromResult<LinkEndRef?>(null);

  /// <summary>
  /// The line for a link, from its source's box to its target's box, labeled with its pattern.
  /// </summary>
  protected static MapLineViewModel LineFor(IntegrationDto integration)
  {
    IntegrationRef link = integration.Link;
    string sourceKey = link.Source.Id!.Value;
    string targetKey = link.Target.Id!.Value;
    bool isRemoved = integration.PlanStatus?.Statuses.Contains(PlanStatus.Removed) == true;
    return new MapLineViewModel(link, sourceKey, targetKey, integration.PatternName, planStatus: integration.PlanStatus, isWhollyRemoved: isRemoved);
  }

  /// <summary>
  /// The line for links found in code, between two boxes on a code map, labeled with its pattern
  /// and count: the links' own pattern, or the one they roll up into from inside closed boxes. A
  /// plain rolled-up line, which no pattern can join, has no label.
  /// </summary>
  /// <param name="line">The line Core gave.</param>
  /// <param name="keyOf">The key of the box shown for a code box.</param>
  protected static MapLineViewModel LineFor(CodeLineDto line, Func<CodeBoxRef, string> keyOf)
  {
    string sourceKey = keyOf(line.From);
    string targetKey = keyOf(line.To);
    string label = line.PatternName ?? string.Empty;

    return new MapLineViewModel(
      line.Link,
      sourceKey,
      targetKey,
      label,
      line.Count,
      line.Mismatch,
      line.ArrowHead,
      line.IsRollUp,
      line.Breakdown,
      line.IsMissingReference,
      line.LinkPoints,
      line.PlanStatus,
      isWhollyRemoved: line.IsWhollyRemoved);
  }

  /// <summary>
  /// Rebuilds the boxes from the open system. Slow reads go through <see cref="Activity"/>'s
  /// background run; the boxes are replaced back on the UI thread.
  /// </summary>
  /// <param name="idChanges">
  /// The items whose IDs changed since the last reload, oldest first. Read to keep their boxes' spots.
  /// </param>
  protected abstract Task ReloadAsync(IReadOnlyList<ItemIdChange> idChanges);

  /// <summary>
  /// What the level asks Core to show, on levels that show a code map (component and code levels),
  /// which override it. Built on the UI thread.
  /// </summary>
  protected virtual CodeMapRequest MapRequest()
  {
    throw new NotSupportedException("This level doesn't show a code map.");
  }

  /// <summary>
  /// The level's boxes for a code map Core gave, before any hiding, as a reload builds them. None
  /// on levels that don't show a code map. Safe to run off the UI thread.
  /// </summary>
  /// <param name="map">The code map Core gave for <see cref="MapRequest"/>.</param>
  /// <param name="idChanges">The ID changes since the last reload, oldest first.</param>
  protected virtual IReadOnlyList<MapBoxViewModel> BoxesOf(CodeMapDto map, IReadOnlyList<ItemIdChange> idChanges) => Array.Empty<MapBoxViewModel>();

  /// <summary>
  /// Shows a code map Core gave, with the boxes <see cref="BoxesOf"/> built for it, as a reload
  /// does. Does nothing on levels that don't show a code map. Run on the UI thread.
  /// </summary>
  protected virtual void ApplyMap(CodeMapDto map, IReadOnlyList<MapBoxViewModel> boxes)
  {
  }

  /// <summary>
  /// Whether the level opens boxes in place, so Expand Diffs can open the plan's diff boxes on it:
  /// component and code levels.
  /// </summary>
  protected virtual bool OpensDiffs => false;

  /// <summary>
  /// Whether a plan is open.
  /// </summary>
  protected bool IsPlanOpen => OpenSystem.OpenPlanId is not null;

  /// <summary>
  /// View → Diffs → Expand Diffs: opens every shown diff box with a shown box inside it, at every
  /// depth, never closing one, then fits the level in view. Only on levels that open boxes in
  /// place, while a plan is open.
  /// </summary>
  [RelayCommand(CanExecute = nameof(CanExpandDiffs))]
  private Task ExpandDiffs() => OpenDiffs(Array.Empty<CodeBoxRef>());

  private bool CanExpandDiffs() => OpensDiffs && IsPlanOpen && !IsBusy;

  /// <summary>
  /// Box menu → Expand Diffs From Here: opens only the diff boxes holding something linked, at any
  /// distance, to the shown selected build units and code boxes of the system's own code, or
  /// inside them, then fits the level in view. The rest of the selection is ignored.
  /// </summary>
  [RelayCommand(CanExecute = nameof(CanExpandDiffsFromHere))]
  private Task ExpandDiffsFromHere()
  {
    List<CodeBoxRef> starting = Selection.ShownBoxes()
      .Where(box => box.IsSystemCode)
      .Select(StartingRefOf)
      .ToList();

    return OpenDiffs(starting);
  }

  private bool CanExpandDiffsFromHere() => CanExpandDiffs() && HasSystemCodeSelected();

  // The box a selected box of the system's own code starts Expand Diffs From Here from: the
  // build unit or code node it stands for.
  private CodeBoxRef StartingRefOf(MapBoxViewModel box) => BoxRefOf(box)!.Value;

  /// <summary>
  /// The build unit or code node a box stands for, as Core names it, or null for a box that
  /// stands for neither. Core names the boxes on the call stack this way.
  /// </summary>
  protected virtual CodeBoxRef? BoxRefOf(MapBoxViewModel box) => box.Node;

  /// <summary>
  /// The item a box stands for when it's put in a region, or null for a box that can't be in one.
  /// </summary>
  protected virtual CodeBoxRef? RegionItemOf(MapBoxViewModel box) => BoxRefOf(box);

  // The items of every shown selected box, or null when one can't be in a region.
  private IReadOnlyList<CodeBoxRef>? SelectedRegionItems() => RegionItemsOf(Selection.ShownBoxes());

  // How many sub-regions the level shows in the selected region.
  private int SubRegionsShownInSelected()
  {
    return Selection.SingleBox?.Children.Count(child => child.RegionLook?.SubRegionOrder is not null) ?? 0;
  }

  private IReadOnlyList<CodeBoxRef>? RegionItemsOf(IEnumerable<MapBoxViewModel> boxes)
  {
    List<CodeBoxRef> items = new List<CodeBoxRef>();
    foreach (MapBoxViewModel box in boxes)
    {
      if (RegionItemOf(box) is not CodeBoxRef item)
      {
        return null;
      }

      items.Add(item);
    }

    return items;
  }

  /// <summary>
  /// Expand Diffs From Here, while a plan is open on a level that opens boxes in place and a
  /// shown selected box is the system's own code; otherwise nothing.
  /// </summary>
  protected IEnumerable<MapMenuItemViewModel> DiffMenuItems()
  {
    if (!OpensDiffs || !IsPlanOpen || !HasSystemCodeSelected())
    {
      return Array.Empty<MapMenuItemViewModel>();
    }

    return new[] { new MapMenuItemViewModel(MapText.ExpandDiffsFromHere, ExpandDiffsFromHereCommand) };
  }

  // Whether a shown selected box is a build unit or code box of the system's own code.
  private bool HasSystemCodeSelected() => Selection.ShownBoxes().Any(box => box.IsSystemCode);

  // Asks Core for the level with the plan's diff boxes opened (only those holding something
  // reached from the starting boxes, when there are any), keeps the ones the level shows with
  // something shown inside, then fits the level in view.
  private async Task OpenDiffs(IReadOnlyList<CodeBoxRef> starting)
  {
    await Activity.Run(() => ReadAndKeepDiffs(starting));
    ViewRequested?.Invoke(this, MapViewRequest.FitToView);
  }

  private async Task ReadAndKeepDiffs(IReadOnlyList<CodeBoxRef> starting)
  {
    int number = NextReloadNumber();
    LevelHiding hiding = HidingNow();
    DiffOpeningRequest openDiffs = new DiffOpeningRequest(starting);
    CodeMapRequest request = MapRequest() with { OpenDiffs = openDiffs };
    KeptDiffs read;
    try
    {
      read = await Activity.RunInBackground(() => ReadKeptDiffs(request, hiding));
    }
    catch (DomainRuleException exception)
    {
      await Dialogs.ShowError(exception.Message);
      return;
    }

    if (!IsLatestReload(number))
    {
      return;
    }

    await ApplyKeptDiffs(read);
  }

  // Off the UI thread: reads the opened map, builds its boxes, works out which hidden boxes on
  // the call stack come back, then which opened boxes the level keeps once they're back.
  private KeptDiffs ReadKeptDiffs(CodeMapRequest request, LevelHiding hiding)
  {
    CodeMapDto map = OpenSystem.CodeMapFor(request);
    IReadOnlyList<MapBoxViewModel> boxes = BoxesOf(map, Array.Empty<ItemIdChange>());
    IReadOnlyList<CodeBoxRef> callStack = map.CallStack ?? Array.Empty<CodeBoxRef>();
    BroughtBackBoxes broughtBack = HiddenCallStack.BroughtBack(boxes, callStack, BoxRefOf, hiding);
    LevelHiding hidingAfter = hiding.With(broughtBack);

    IReadOnlyList<CodeBoxRef> opened = map.OpenedDiffs ?? Array.Empty<CodeBoxRef>();
    IReadOnlyList<CodeBoxRef> kept = DiffOpenings.KeptOf(boxes, opened, hidingAfter.IsHidden);
    bool isEveryOneKept = kept.Count == opened.Count;

    return new KeptDiffs(map, boxes, broughtBack, kept, isEveryOneKept);
  }

  // Brings back the hidden boxes on the call stack and adds the kept boxes to the open ones,
  // then shows the map read when it opened nothing more; otherwise reads the level again without
  // the dropped ones.
  private async Task ApplyKeptDiffs(KeptDiffs read)
  {
    ApplyBroughtBack(read.BroughtBack);

    foreach (CodeBoxRef box in read.Kept.Where(box => !expanded.Contains(box)))
    {
      expanded.Add(box);
      collapsed.Remove(box);
    }

    if (read.IsEveryOneKept)
    {
      ApplyMap(read.Map, read.Boxes);
      return;
    }

    await ReloadAsync(Array.Empty<ItemIdChange>());
  }

  // Changes the hiding sets to bring back the hidden boxes on the call stack: out of Hide's list
  // (with the boxes off the call stack inside them hidden in their place) and into the sets
  // brought back by hand. The map shown next applies them.
  private void ApplyBroughtBack(BroughtBackBoxes broughtBack)
  {
    if (broughtBack.IsEmpty)
    {
      return;
    }

    hidden.RemoveAll(box => broughtBack.UnhiddenKeys.Contains(box.Key));
    shownByHand.UnionWith(broughtBack.DiffsOnlyKeys);
    shownRemovedByHand.UnionWith(broughtBack.RemovedKeys);

    foreach (MapBoxViewModel box in broughtBack.NewlyHidden)
    {
      AddToHidden(box);
    }

    NotifyHiddenBoxesChanged();
  }

  // An opened map, its boxes, how the hiding changes to bring back the hidden boxes on the call
  // stack, and which of the boxes Core opened the level keeps.
  private sealed record KeptDiffs(
    CodeMapDto Map,
    IReadOnlyList<MapBoxViewModel> Boxes,
    BroughtBackBoxes BroughtBack,
    IReadOnlyList<CodeBoxRef> Kept,
    bool IsEveryOneKept);

  /// <summary>
  /// Starts rebuilding the level, with the map busy until it's done. The ID changes kept while the
  /// level was hidden go with it.
  /// </summary>
  protected void RequestReload()
  {
    List<ItemIdChange> idChanges = pendingIdChanges.ToList();
    pendingIdChanges.Clear();
    isOutOfDate = false;
    latestReload = Activity.Run(() => ReloadAsync(idChanges));
    _ = ReadCommentsAfter(latestReload);
  }

  // The comments are read once the level's boxes and lines are in, to be matched to them.
  private async Task ReadCommentsAfter(Task reload)
  {
    await reload;
    await Comments.Reload();
  }

  /// <summary>
  /// Reads the level's comment threads again now if it's shown, after a note was written;
  /// otherwise marks it out of date, so it reads them when it's shown again.
  /// </summary>
  public void ReloadComments()
  {
    if (!IsShown)
    {
      isOutOfDate = true;
      return;
    }

    _ = Comments.Reload();
  }

  /// <summary>
  /// Rebuilds the level now if it's shown; otherwise marks it out of date, so it rebuilds when
  /// it's shown again.
  /// </summary>
  protected void ReloadWhenShown()
  {
    if (!IsShown)
    {
      isOutOfDate = true;
      return;
    }

    RequestReload();
  }

  /// <summary>
  /// Takes the next reload number. A reload applies what it read only while its number is still
  /// <see cref="IsLatestReload"/>, so an older read finishing late doesn't undo a newer one.
  /// </summary>
  protected int NextReloadNumber() => ++reloadNumber;

  /// <summary>
  /// Whether the reload with this number is the latest one started.
  /// </summary>
  protected bool IsLatestReload(int number) => number == reloadNumber;

  /// <summary>
  /// The item a box stands for, to remove it with the rest of a selection; null when it can't be
  /// removed on this level now. Never asked about a region, which every level can remove.
  /// </summary>
  protected virtual PlanItemRef? RemoveRefOf(MapBoxViewModel box) => null;

  /// <summary>
  /// The build unit a box stands for, own or another component's, so it can be moved; null for any
  /// other box, or on a level that doesn't move build units.
  /// </summary>
  protected virtual BuildUnitRef? BuildUnitOf(MapBoxViewModel box) => null;

  /// <summary>
  /// Move to Component… when every shown selected box is a build unit (selected lines don't count);
  /// otherwise nothing.
  /// </summary>
  protected IReadOnlyList<MapMenuItemViewModel> MoveToComponentMenuItems()
  {
    if (SelectedBuildUnits() is null)
    {
      return Array.Empty<MapMenuItemViewModel>();
    }

    return new[] { new MapMenuItemViewModel(MapText.MoveToComponent, MoveToComponentCommand, MapText.MoveToComponentShortcutKey) };
  }

  /// <summary>
  /// Remove for several selected items, when every one of them can be removed; otherwise nothing.
  /// </summary>
  protected IReadOnlyList<MapMenuItemViewModel> RemoveSelectionMenuItems()
  {
    if (!HasSeveralSelected() || RemoveRefsOfSelection() is null)
    {
      return Array.Empty<MapMenuItemViewModel>();
    }

    return new[] { new MapMenuItemViewModel(MapText.RemoveSelected, RemoveSelectedCommand) };
  }

  /// <summary>
  /// The box for a code box: a package group's box given a new ID keeps its spot and stays open
  /// or closed as it was.
  /// </summary>
  /// <param name="box">The code box.</param>
  /// <param name="idChanges">The ID changes since the last reload, oldest first.</param>
  protected MapBoxViewModel CodeBoxFor(CodeBoxDto box, IReadOnlyList<ItemIdChange> idChanges)
  {
    if (box.Region is not null)
    {
      return RegionBoxFor(box, idChanges, child => CodeBoxFor(child, idChanges));
    }

    if (box.Ref.Key is not null || box.Ref.Owner.PackageGroupId is not ItemId groupId)
    {
      return MapBoxViewModel.ForCode(box);
    }

    string? previousId = PreviousKeyOf(idChanges, ItemKind.PackageGroup, null, groupId);
    if (previousId is null)
    {
      return MapBoxViewModel.ForCode(box);
    }

    CodeBoxRef previous = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(ItemId.Parse(previousId)));
    ReplaceIn(expanded, previous, box.Ref);
    ReplaceIn(collapsed, previous, box.Ref);
    return MapBoxViewModel.ForCode(box, MapBoxViewModel.KeyOf(previous));
  }

  /// <summary>
  /// The box for a region, with the boxes in it. After the region's ID changed, it keeps its spot.
  /// </summary>
  /// <param name="box">The region's box.</param>
  /// <param name="idChanges">The ID changes since the last reload, oldest first.</param>
  /// <param name="nodeBoxFor">Makes the level's own box for a node placed in it.</param>
  protected MapBoxViewModel RegionBoxFor(
    CodeBoxDto box,
    IReadOnlyList<ItemIdChange> idChanges,
    Func<CodeBoxDto, MapBoxViewModel> nodeBoxFor)
  {
    List<MapBoxViewModel> children = new List<MapBoxViewModel>();
    foreach (CodeBoxDto child in box.Children)
    {
      children.Add(child.Region is null ? nodeBoxFor(child) : RegionBoxFor(child, idChanges, nodeBoxFor));
    }

    string? previousId = PreviousKeyOf(idChanges, ItemKind.Region, null, box.Ref.Owner.RegionId!);
    if (previousId is null)
    {
      return MapBoxViewModel.ForRegion(box, null, children);
    }

    CodeBoxRef previous = CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(ItemId.Parse(previousId)));
    return MapBoxViewModel.ForRegion(box, MapBoxViewModel.KeyOf(previous), children);
  }

  /// <summary>
  /// The boxes of a level that names its items' boxes by their IDs: its regions with the items
  /// placed in them, then every item that isn't in one. Items in a closed region aren't shown.
  /// </summary>
  /// <param name="map">The code map Core gave.</param>
  /// <param name="idChanges">The ID changes since the last reload, oldest first.</param>
  /// <param name="items">A box for every item on the level, in order.</param>
  /// <param name="keyOf">The key of the item box a code box stands for.</param>
  protected IReadOnlyList<MapBoxViewModel> PlacedInRegions(
    CodeMapDto map,
    IReadOnlyList<ItemIdChange> idChanges,
    IReadOnlyList<MapBoxViewModel> items,
    Func<CodeBoxRef, string> keyOf)
  {
    Dictionary<string, MapBoxViewModel> itemsByKey = items.ToDictionary(item => item.Key);
    HashSet<string> placedKeys = new HashSet<string>();
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel>();
    foreach (CodeBoxDto region in map.Boxes.Where(box => box.Region is not null))
    {
      boxes.Add(RegionBoxFor(region, idChanges, PlacedBoxFor));
    }

    HashSet<string> hiddenKeys = HiddenInClosedRegions(map, items, keyOf);
    boxes.AddRange(items.Where(item => !placedKeys.Contains(item.Key) && !hiddenKeys.Contains(item.Key)));
    return boxes;

    MapBoxViewModel PlacedBoxFor(CodeBoxDto node)
    {
      string key = keyOf(node.Ref);
      if (!itemsByKey.TryGetValue(key, out MapBoxViewModel? item))
      {
        return CodeBoxFor(node, idChanges);
      }

      placedKeys.Add(key);
      return item;
    }
  }

  // Core leaves out only the items a closed region hides, so with one closed, they're the ones it didn't give.
  private static HashSet<string> HiddenInClosedRegions(CodeMapDto map, IReadOnlyList<MapBoxViewModel> items, Func<CodeBoxRef, string> keyOf)
  {
    if (!map.Boxes.Any(HoldsAClosedRegion))
    {
      return new HashSet<string>();
    }

    HashSet<string> givenKeys = map.Boxes.SelectMany(ItemsIn).Select(box => keyOf(box.Ref)).ToHashSet();
    return items.Select(item => item.Key).Where(key => !givenKeys.Contains(key)).ToHashSet();
  }

  private static bool HoldsAClosedRegion(CodeBoxDto box) => box.Region is not null && (!box.IsExpanded || box.Children.Any(HoldsAClosedRegion));

  /// <summary>
  /// The box itself, or, when it's a region, everything placed in it, however deep.
  /// </summary>
  protected static IEnumerable<CodeBoxDto> ItemsIn(CodeBoxDto box)
  {
    return box.Region is null ? new[] { box } : box.Children.SelectMany(ItemsIn);
  }

  /// <summary>
  /// Reads a code map, or an empty one when Core refuses it.
  /// </summary>
  protected CodeMapDto CodeMapOrEmpty(CodeMapRequest request)
  {
    try
    {
      return OpenSystem.CodeMapFor(request);
    }
    catch (DomainRuleException)
    {
      return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
    }
  }

  /// <summary>
  /// The key a box had before the ID changes, when its item's ID changed, or null. The map keeps
  /// the box where it was by that key.
  /// </summary>
  /// <param name="idChanges">The ID changes since the last reload, oldest first.</param>
  /// <param name="kind">What kind of item the box shows.</param>
  /// <param name="componentId">For a build unit, its component's ID; otherwise null.</param>
  /// <param name="id">The item's ID now.</param>
  protected static string? PreviousKeyOf(IReadOnlyList<ItemIdChange> idChanges, ItemKind kind, ItemId? componentId, ItemId id)
  {
    ItemId current = id;
    bool isChanged = false;
    for (int index = idChanges.Count - 1; index >= 0; index--)
    {
      ItemIdChange idChange = idChanges[index];
      if (idChange.Kind == kind && idChange.ComponentId == componentId && idChange.Id == current)
      {
        current = idChange.PreviousId;
        isChanged = true;
      }
    }

    return isChanged ? current.Value : null;
  }

  /// <summary>
  /// Called when the selected box changes, so commands that need a selection can update.
  /// </summary>
  protected abstract void OnSelectionChanged();

  // Marks the cut item's box and the boxes inside it, which move with it.
  private void MarkCutBox()
  {
    foreach (MapBoxViewModel box in Boxes)
    {
      MarkCut(box, false);
    }
  }

  private void MarkCut(MapBoxViewModel box, bool isInsideCut)
  {
    box.IsCut = isInsideCut || (cutNode is not null && box.Node == cutNode);
    foreach (MapBoxViewModel child in box.Children)
    {
      MarkCut(child, box.IsCut);
    }
  }

  /// <summary>
  /// Replaces the boxes with new ones. The selection keeps its keys, so a box with the same key is
  /// still selected. Hidden boxes, and the boxes inside them, are left out: the ones hidden with
  /// Hide; while <see cref="IsDiffsOnly"/>, the ones marked outside the plan's diffs that weren't
  /// brought back by hand; and, while <see cref="IsShowingRemoved"/> is off, the ones the plan
  /// removes.
  /// </summary>
  protected void ReplaceBoxes(IEnumerable<MapBoxViewModel> boxes)
  {
    List<MapBoxViewModel> allBoxes = boxes.ToList();
    diffsOnlyHiddenKeys = DiffsOnlyHiddenKeysOf(allBoxes);
    removedHiddenKeys = RemovedHiddenKeysOf(allBoxes);
    HashSet<string> viewHiddenKeys = diffsOnlyHiddenKeys.Union(removedHiddenKeys).ToHashSet();
    HashSet<string> hiddenKeys = HiddenKeysNow(viewHiddenKeys);
    offScreenKeys = OffScreenKeysOf(allBoxes, hiddenKeys);
    HiddenLayers = MapBoxViewModel.HiddenLayersOf(allBoxes, hiddenKeys);

    Boxes.Clear();
    foreach (MapBoxViewModel box in allBoxes.Where(candidate => !hiddenKeys.Contains(candidate.Key)))
    {
      Boxes.Add(box.Without(hiddenKeys));
    }

    MarkCutBox();
    isEveryBoxHiddenByView = IsDiffsOnly && Boxes.Count == 0 && allBoxes.Any(box => viewHiddenKeys.Contains(box.Key));
    hiddenByView = HiddenByViewOf(allBoxes, viewHiddenKeys);
    Comments.Rematch();
    NotifyHiddenBoxesChanged();
    OnPropertyChanged(nameof(IsEmpty));
    OnPropertyChanged(nameof(ShownEmptyHint));
    NotifySelectionChanged();
  }

  /// <summary>
  /// Replaces the lines with new ones. The selection keeps the lines it holds, so the line for the
  /// same link is still selected. Lines to or from a box left out by the last
  /// <see cref="ReplaceBoxes"/> are left out too, and, while <see cref="IsShowingRemoved"/> is off,
  /// wholly removed lines, unless an end is a removed box brought back by hand.
  /// </summary>
  protected void ReplaceLines(IEnumerable<MapLineViewModel> lines)
  {
    allLines = lines.ToList();
    ConnectionsShown shown = ShownConnections();
    Lines.Clear();
    foreach (MapLineViewModel line in allLines.Where(IsOnScreen).Where(IsNotHiddenByShowRemoved).Where(shown.Includes))
    {
      Lines.Add(line);
    }

    Comments.Rematch();
    NotifySelectionChanged();
  }

  /// <summary>
  /// Removes the selected line's link, without asking. Run by the line menu's Remove, and by Delete
  /// and Backspace while a line is selected.
  /// </summary>
  [RelayCommand(CanExecute = nameof(HasSelectedHandMadeLine))]
  protected async Task RemoveIntegration()
  {
    IntegrationRef link = Selection.SingleLine!.Link!.Value;

    try
    {
      await Activity.WriteInBackground(() => OpenSystem.RemoveIntegration(link));
    }
    catch (DomainRuleException exception)
    {
      await Dialogs.ShowError(exception.Message);
    }
  }

  /// <summary>
  /// Moves the packages whose boxes were dropped into the group whose box they were dropped on, and
  /// opens that group when it's closed; with no group, takes them out of the group they're in. The
  /// level's scope becomes the group's home. Does nothing in read-only mode, and shows a rule error.
  /// </summary>
  /// <param name="packageKeys">The keys of the dropped package boxes.</param>
  /// <param name="targetGroupKey">The key of the group box they were dropped on, or null.</param>
  public async Task DropPackages(IReadOnlyList<string> packageKeys, string? targetGroupKey)
  {
    if (!CanEdit())
    {
      return;
    }

    List<MapBoxViewModel> shown = AllBoxes.ToList();
    List<string> names = shown
      .Where(box => packageKeys.Contains(box.Key) && box.PackageName is not null)
      .Select(box => box.PackageName!)
      .Distinct()
      .ToList();
    MapBoxViewModel? target = shown.FirstOrDefault(box => box.Key == targetGroupKey && box.IsPackageGroup);
    if (names.Count == 0 || (targetGroupKey is not null && target is null))
    {
      return;
    }

    try
    {
      ItemId? groupId = target?.PackageGroupId;
      CodeScopeRef? home = FindScope;
      List<CodeBoxRef> packages = shown
        .Where(box => packageKeys.Contains(box.Key) && box.PackageName is not null && box.Node is not null)
        .Select(box => box.Node!.Value)
        .ToList();
      if (target is not null && !await regionMoves.ConfirmDrops(packages, target.Node!.Value))
      {
        return;
      }

      if (target is not null && !target.IsExpanded)
      {
        expanded.Add(target.Node!.Value);
        collapsed.Remove(target.Node!.Value);
      }

      await Activity.WriteInBackground(() => OpenSystem.MovePackagesToGroup(names, groupId, home));
    }
    catch (DomainRuleException exception)
    {
      await Dialogs.ShowError(exception.Message);
    }
  }

  /// <summary>
  /// Asks before build units move into a component that's in a region, when some would leave their own
  /// regions. Gives whether to go on.
  /// </summary>
  /// <exception cref="DomainRuleException">Core can't read the move.</exception>
  protected Task<bool> ConfirmBuildUnitDrops(IReadOnlyList<BuildUnitRef> buildUnits, ItemId componentId)
  {
    List<CodeBoxRef> nodes = buildUnits
      .Select(buildUnit => CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id)))
      .ToList();
    return regionMoves.ConfirmDrops(nodes, CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(componentId)));
  }

  /// <summary>
  /// Starts a drag of boxes: asks Core, aside, which regions they may go in, so
  /// <see cref="IsRegionRefused"/> can answer while the drag goes on. Does nothing when a dragged box
  /// can't be in a region.
  /// </summary>
  /// <param name="keys">The keys of the dragged boxes.</param>
  public async Task StartRegionDrag(IReadOnlyList<string> keys)
  {
    regionTargets = null;
    int number = ++regionDragNumber;
    if (!CanEdit() || !AllBoxes.Any(box => box.IsRegion) || RegionItemsWithKeys(keys) is not IReadOnlyList<CodeBoxRef> items)
    {
      return;
    }

    try
    {
      RegionTargetsDto targets = await Activity.RunAside(() => OpenSystem.RegionTargetsFor(items));
      if (number == regionDragNumber)
      {
        regionTargets = targets;
      }
    }
    catch (DomainRuleException)
    {
      // An item that's gone gives no answer; the drop checks again.
    }
  }

  /// <summary>
  /// Whether Core refuses to put the dragged boxes in a region. False until it has answered
  /// <see cref="StartRegionDrag"/>.
  /// </summary>
  /// <param name="regionKey">The key of the region's box.</param>
  public bool IsRegionRefused(string regionKey)
  {
    ItemId? regionId = RegionIdOf(regionKey);
    return regionId is not null && regionTargets?.RefusedReasons.GetValueOrDefault(regionId) is not null;
  }

  /// <summary>
  /// Whether Core refuses to put the dragged region in a hollow one's middle. False until it has
  /// answered <see cref="StartRegionDrag"/>.
  /// </summary>
  /// <param name="regionKey">The key of the hollow region's box.</param>
  public bool IsMiddleRefused(string regionKey)
  {
    ItemId? regionId = RegionIdOf(regionKey);
    return regionId is not null && regionTargets?.MiddleRefusedReasons.GetValueOrDefault(regionId) is not null;
  }

  /// <summary>
  /// Forgets what Core said about a drag that ended.
  /// </summary>
  public void EndRegionDrag()
  {
    regionTargets = null;
    regionDragNumber++;
  }

  /// <summary>
  /// Puts the items whose boxes were dropped on a region in it, or takes them out of theirs, and ends
  /// the drag. On an opened region's level, empty space is in that region. Does nothing in read-only mode, or when a box can't be in a region; a refusal is shown
  /// as an error. Gives whether they moved.
  /// </summary>
  /// <param name="keys">The keys of the dropped boxes.</param>
  /// <param name="regionKey">The key of the region's box; null to take them out.</param>
  /// <param name="places">Where the regions among them were dropped; null leaves that to the map's layout.</param>
  public async Task<bool> DropInRegion(IReadOnlyList<string> keys, string? regionKey, IReadOnlyList<RegionPlaceDto>? places = null)
  {
    EndRegionDrag();
    MapBoxViewModel? region = AllBoxes.FirstOrDefault(box => box.Key == regionKey);
    bool isRegionGone = regionKey is not null && region?.RegionId is null;
    if (!CanEdit() || isRegionGone || ScopeRef is not CodeScopeRef level || RegionItemsWithKeys(keys) is not IReadOnlyList<CodeBoxRef> items)
    {
      return false;
    }

    ItemId? regionId = region?.RegionId ?? level.Box?.Owner.RegionId;
    return await regionMoves.Move(items, regionId, level, places ?? Array.Empty<RegionPlaceDto>());
  }

  /// <summary>
  /// Puts a region dropped on a hollow one's middle in it, and ends the drag. Asks first when that
  /// removes connections. Does nothing in read-only mode; a refusal is shown as an error. Gives whether
  /// it moved.
  /// </summary>
  /// <param name="key">The key of the dropped region's box.</param>
  /// <param name="outerKey">The key of the hollow region's box.</param>
  public async Task<bool> DropInMiddle(string key, string outerKey)
  {
    EndRegionDrag();
    if (!CanEdit() || ScopeRef is not CodeScopeRef level || RegionIdOf(key) is not ItemId id || RegionIdOf(outerKey) is not ItemId outerId)
    {
      return false;
    }

    return await regionMoves.Surround(id, outerId, level);
  }

  /// <summary>
  /// Gives a sub-region a new place among the others on this level, and ends the drag. Does nothing in
  /// read-only mode; a refusal is shown as an error. Gives whether it moved.
  /// </summary>
  /// <param name="key">The key of the sub-region's box.</param>
  /// <param name="afterKey">The key of the one it goes after; null to go first.</param>
  public async Task<bool> MoveSubRegion(string key, string? afterKey)
  {
    EndRegionDrag();
    if (!CanEdit() || ScopeRef is not CodeScopeRef level || RegionIdOf(key) is not ItemId id)
    {
      return false;
    }

    ItemId? afterId = RegionIdOf(afterKey);
    return await regionMoves.Write(() => OpenSystem.MoveSubRegion(id, afterId, level));
  }

  /// <summary>
  /// Saves where regions were dragged to on this level, and how they were sized and turned, as one
  /// change. Does nothing in read-only mode; a refusal is shown as an error. Gives whether they were
  /// saved.
  /// </summary>
  /// <param name="places">The arrangements.</param>
  public async Task<bool> ArrangeRegions(IReadOnlyList<RegionPlaceDto> places)
  {
    EndRegionDrag();
    if (!CanEdit() || places.Count == 0 || ScopeRef is not CodeScopeRef level)
    {
      return false;
    }

    return await regionMoves.Write(() => OpenSystem.ArrangeRegions(level, places));
  }

  /// <summary>
  /// Whether <see cref="ResetRegions"/> has anything to do now: the system can be changed, and a region
  /// is arranged on this level.
  /// </summary>
  public bool CanResetRegions()
  {
    return CanEdit()
      && ScopeRef is CodeScopeRef level
      && OpenSystem.Current.Regions.Any(region => region.Levels.Any(saved => saved.Level == level));
  }

  /// <summary>
  /// Clears how regions are arranged on this level, as one change, and waits until the level shows
  /// them that way. Does nothing when <see cref="CanResetRegions"/> says there's nothing to do; a
  /// refusal is shown as an error.
  /// </summary>
  public async Task ResetRegions()
  {
    if (!CanResetRegions())
    {
      return;
    }

    CodeScopeRef level = ScopeRef!.Value;
    await regionMoves.Write(() => OpenSystem.ResetRegions(level, null));
    await latestReload;
  }

  private ItemId? RegionIdOf(string? key) => AllBoxes.FirstOrDefault(box => box.Key == key)?.RegionId;

  private IReadOnlyList<CodeBoxRef>? RegionItemsWithKeys(IReadOnlyList<string> keys)
  {
    return RegionItemsOf(AllBoxes.Where(box => keys.Contains(box.Key)).ToList());
  }

  /// <summary>
  /// Moves code items' boxes dropped onto another code box into that box, under the open plan, as
  /// Paste would, and opens the box so they show inside it. An item inside another dropped one
  /// moves with it, and one already in the box stays. Does nothing on a level that doesn't move
  /// code on a drop, with no plan open, or in read-only mode; a refusal is shown as an error, and
  /// then none moves.
  /// </summary>
  /// <param name="itemKeys">The keys of the dropped code items' boxes.</param>
  /// <param name="targetKey">The key of the box they were dropped on.</param>
  public async Task DropCodeItems(IReadOnlyList<string> itemKeys, string targetKey)
  {
    if (!MovesCodeOnDrop || !CanEdit())
    {
      return;
    }

    List<MapBoxViewModel> shown = AllBoxes.ToList();
    List<MapBoxViewModel> items = shown.Where(box => itemKeys.Contains(box.Key) && box.Node?.Key is not null).ToList();
    MapBoxViewModel? target = shown.FirstOrDefault(box => box.Key == targetKey);
    if (target?.Node is not CodeBoxRef into)
    {
      return;
    }

    List<CodeBoxRef> nodes = CodeMoveMenu.ItemsToMove(items, target).Select(item => item.Node!.Value).ToList();
    if (nodes.Count == 0)
    {
      return;
    }

    OpenToShowMoved(into);
    await MoveCodeItems(nodes, into);
  }

  /// <summary>
  /// Opens the box items are moved into, when it's on this level and closed, so they show inside it
  /// once the move reloads the level. Nothing happens for a box that isn't shown.
  /// </summary>
  /// <param name="into">The box the items move into.</param>
  protected void OpenToShowMoved(CodeBoxRef into)
  {
    MapBoxViewModel? box = AllBoxes.FirstOrDefault(candidate => candidate.Node == into);
    if (box is null || box.IsExpanded)
    {
      return;
    }

    expanded.Add(into);
    collapsed.Remove(into);
  }

  /// <summary>
  /// Whether dropping a code item's box onto another box moves it there now: on a code level, under
  /// a plan. False on other levels.
  /// </summary>
  public virtual bool MovesCodeOnDrop => false;

  /// <summary>
  /// Moves dropped code items into the box they were dropped on. Does nothing on levels that don't
  /// move code on a drop.
  /// </summary>
  protected virtual Task MoveCodeItems(IReadOnlyList<CodeBoxRef> nodes, CodeBoxRef into) => Task.CompletedTask;

  /// <summary>
  /// Removes the selection. One item goes through the level's own remove, which asks first for a
  /// box; several go together as one change, without asking, unless regions nested in them go too. Any
  /// a rule refuses are shown as an error. Bound to the Delete and Backspace keys.
  /// </summary>
  [RelayCommand(CanExecute = nameof(CanRemoveSelection))]
  private async Task RemoveSelected()
  {
    if (!HasSeveralSelected())
    {
      await RemoveCommandForOne().ExecuteAsync(null);
      return;
    }

    IReadOnlyList<PlanItemRef> items = RemoveRefsOfSelection()!;
    List<ItemId> regionIds = items.Where(item => item.Kind == ItemKind.Region && item.Link is null).Select(item => item.Id!).ToList();
    if (regionIds.Count > 0)
    {
      await regionMoves.Remove(regionIds, () => OpenSystem.RemoveItems(items));
      return;
    }

    try
    {
      await Activity.WriteInBackground(() => OpenSystem.RemoveItems(items));
    }
    catch (DomainRuleException exception)
    {
      await Dialogs.ShowError(exception.Message);
    }
  }

  /// <summary>
  /// Asks which component to move the selected build units into, and moves them there, with or
  /// without a plan. Selected lines are ignored. Bound to Ctrl+M.
  /// </summary>
  [RelayCommand(CanExecute = nameof(CanMoveToComponent))]
  private async Task MoveToComponent()
  {
    IReadOnlyList<BuildUnitRef> buildUnits = SelectedBuildUnits()!;
    MoveToComponentDialogViewModel dialog = new MoveToComponentDialogViewModel(OpenSystem, buildUnits, regionMoves);
    dialog.Activity = Activity;
    await Dialogs.ShowDialog(dialog);
  }

  private bool CanMoveToComponent() => SelectedBuildUnits() is not null && Linking is null && CanEdit();

  private IReadOnlyList<BuildUnitRef>? SelectedBuildUnits() => BuildUnitsOf(Selection.ShownBoxes());

  /// <summary>
  /// The build unit each box stands for, or null when there's no box or one isn't a build unit.
  /// </summary>
  public IReadOnlyList<BuildUnitRef>? BuildUnitsOf(IEnumerable<MapBoxViewModel> boxes)
  {
    List<BuildUnitRef> buildUnits = new List<BuildUnitRef>();
    foreach (MapBoxViewModel box in boxes)
    {
      if (BuildUnitOf(box) is not BuildUnitRef buildUnit)
      {
        return null;
      }

      buildUnits.Add(buildUnit);
    }

    return buildUnits.Count == 0 ? null : buildUnits;
  }

  private bool CanRemoveSelection()
  {
    if (!HasSeveralSelected())
    {
      return RemoveCommandForOne().CanExecute(null);
    }

    return RemoveRefsOfSelection() is not null && Linking is null && CanEdit();
  }

  private IReadOnlyList<MapMenuItemViewModel> RegionConnectionMenuItems()
  {
    return new[] { new MapMenuItemViewModel(MapText.RemoveIntegration, RemoveIntegrationCommand) };
  }

  // A region, and a connection between regions, are removed the same way on every level.
  private IAsyncRelayCommand RemoveCommandForOne()
  {
    if (Selection.SingleBox?.IsRegion == true)
    {
      return regionMenu.RemoveCommand;
    }

    return IsRegionConnectionSelected() ? RemoveIntegrationCommand : RemoveOneCommand;
  }

  private bool IsRegionConnectionSelected() => Selection.SingleLine?.Link?.Source.Kind == ItemKind.Region;

  // Every shown selected box's item and hand-made line's link, or null when one can't be removed.
  private IReadOnlyList<PlanItemRef>? RemoveRefsOfSelection()
  {
    List<PlanItemRef> items = new List<PlanItemRef>();
    foreach (MapBoxViewModel box in Selection.ShownBoxes())
    {
      PlanItemRef? ownItem = box.IsRegion ? PlanItemRef.ForRegion(box.Node!.Value.Owner.RegionId!) : RemoveRefOf(box);
      if (ownItem is not PlanItemRef item)
      {
        return null;
      }

      items.Add(item);
    }

    foreach (MapLineViewModel line in Selection.ShownLines())
    {
      if (line.Link is not IntegrationRef link)
      {
        return null;
      }

      items.Add(PlanItemRef.ForLink(link));
    }

    return items;
  }

  private void OnSelectionObjectChanged(object? sender, EventArgs args) => NotifySelectionChanged();

  private static void ReplaceIn(List<CodeBoxRef> boxes, CodeBoxRef old, CodeBoxRef replacement)
  {
    if (boxes.Remove(old))
    {
      boxes.Add(replacement);
    }
  }

  // Commands that need a selection also wait until no link is being drawn.
  partial void OnLinkingChanged(LinkingViewModel? value) => NotifySelectionChanged();

  [RelayCommand(CanExecute = nameof(CanEdit))]
  private async Task RevertSelectedBoxChange()
  {
    if (Selection.SingleBox is MapBoxViewModel box && PlanItemOf(box) is PlanItemRef item)
    {
      await PlanReverter.Revert(OpenSystem, Dialogs, Activity, item);
    }
  }

  [RelayCommand(CanExecute = nameof(CanEdit))]
  private async Task RevertSelectedLineChange()
  {
    if (Selection.SingleLine?.Link is IntegrationRef link)
    {
      await PlanReverter.Revert(OpenSystem, Dialogs, Activity, PlanItemRef.ForLink(link));
    }
  }

  // The box's menu, with Revert Change when the open plan changes it.
  private IReadOnlyList<MapMenuItemViewModel> WithRevert(IReadOnlyList<MapMenuItemViewModel> items, MapBoxViewModel? box)
  {
    if (box is null || !IsChangedByOpenPlan(box.PlanLook) || PlanItemOf(box) is null)
    {
      return items;
    }

    return items.Append(new MapMenuItemViewModel(MapText.RevertChange, RevertSelectedBoxChangeCommand)).ToList();
  }

  private bool HasSeveralSelected() => Selection.ShownBoxes().Count + Selection.ShownLines().Count > 1;

  private bool IsChangedByOpenPlan(PlanLook? look) => OpenSystem.OpenPlanId is not null && look is PlanLook shown && shown != PlanLook.None;

  // Run when the selection, or the boxes and lines it's read against, change.
  private void NotifySelectionChanged()
  {
    OnPropertyChanged(nameof(Selection));
    OnPropertyChanged(nameof(BoxMenuItems));
    OnPropertyChanged(nameof(MismatchText));
    OnPropertyChanged(nameof(IsMismatchRefreshShown));
    RemoveIntegrationCommand.NotifyCanExecuteChanged();
    RemoveSelectedCommand.NotifyCanExecuteChanged();
    RefreshMismatchedCommand.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(LineMenuItems));
    ExpandCommand.NotifyCanExecuteChanged();
    CollapseCommand.NotifyCanExecuteChanged();
    ToggleExpandCommand.NotifyCanExecuteChanged();
    HideCommand.NotifyCanExecuteChanged();
    ShowConnectedNodesCommand.NotifyCanExecuteChanged();
    OpenInEditorCommand.NotifyCanExecuteChanged();
    ShowConnectionsToCommand.NotifyCanExecuteChanged();
    ShowConnectionsFromCommand.NotifyCanExecuteChanged();
    ShowBreakdownCommand.NotifyCanExecuteChanged();
    ExpandDiffsCommand.NotifyCanExecuteChanged();
    ExpandDiffsFromHereCommand.NotifyCanExecuteChanged();
    HideEverythingElseCommand.NotifyCanExecuteChanged();
    MoveToComponentCommand.NotifyCanExecuteChanged();
    regionMenu.NotifyCanExecuteChanged();
    OnSelectionChanged();
  }

  // Says between which boxes the selected rolled-up line runs, the saved link it shows if any, and
  // how many of its links follow each pattern, with their own patterns under those they rolled up
  // through.
  [RelayCommand(CanExecute = nameof(IsRollUpSelected))]
  private async Task ShowBreakdown()
  {
    MapLineViewModel line = Selection.SingleLine!;
    List<string> messageLines = new List<string> { BreakdownHeading(line) };
    if (line.LinkPoints is not null)
    {
      string savedLink = string.Format(CultureInfo.CurrentCulture, MapText.BreakdownSavedLinkFormat, line.LinkPoints.SourcePointName, line.LinkPoints.TargetPointName);
      messageLines.Add(savedLink);
    }

    messageLines.AddRange(line.Breakdown.Select(BreakdownLine));
    string message = string.Join(Environment.NewLine, messageLines);
    await Dialogs.ShowInfo(DialogText.BreakdownTitle, message);
  }

  private string BreakdownHeading(MapLineViewModel line)
  {
    string fromName = NameOfBox(line.SourceKey);
    string toName = NameOfBox(line.TargetKey);

    return string.Format(
      CultureInfo.CurrentCulture,
      MapText.BreakdownHeadingFormat,
      line.Count,
      fromName,
      toName);
  }

  private static string BreakdownLine(PatternCountDto count)
  {
    if (count.Parts.Count == 0)
    {
      return PatternCountText(count);
    }

    string parts = string.Join(MapText.BreakdownPartsSeparator, count.Parts.Select(PatternCountText));
    return string.Format(CultureInfo.CurrentCulture, MapText.BreakdownWithPartsFormat, count.PatternName, count.Count, parts);
  }

  private static string PatternCountText(PatternCountDto count)
  {
    return string.Format(CultureInfo.CurrentCulture, DialogText.LinkCountLineFormat, count.PatternName, count.Count);
  }

  private bool IsRollUpSelected() => Selection.SingleLine?.IsRollUp == true;

  private string NameOfBox(string key) => AllBoxes.First(box => box.Key == key).Name;

  private string MissingReferenceText(MapLineViewModel line)
  {
    string userName = NameOfBox(line.SourceKey);
    string usedName = NameOfBox(line.TargetKey);
    return string.Format(CultureInfo.CurrentCulture, MapText.MissingReferenceFormat, userName, usedName);
  }

  // The menu with Show Connected Nodes right after Hide (or last, on a level whose menu has no
  // Hide) while the box has a hidden neighbor; the menu as it is otherwise.
  private IReadOnlyList<MapMenuItemViewModel> WithShowConnectedNodes(IReadOnlyList<MapMenuItemViewModel> items, MapBoxViewModel? box)
  {
    if (box is null || HiddenNeighborLinesOf(box).Count == 0)
    {
      return items;
    }

    List<MapMenuItemViewModel> withItem = items.ToList();
    int hideAt = withItem.FindIndex(item => ReferenceEquals(item.Command, HideCommand));
    int insertAt = hideAt < 0 ? withItem.Count : hideAt + 1;
    withItem.Insert(insertAt, new MapMenuItemViewModel(MapText.ShowConnectedNodes, ShowConnectedNodesCommand));
    return withItem;
  }

  // The lines joining the box, or a box inside it, to a box hidden with Hide or by Diffs Only,
  // each with the hidden box's key: one step out, either direction.
  private List<(MapLineViewModel Line, string HiddenKey)> HiddenNeighborLinesOf(MapBoxViewModel box)
  {
    HashSet<string> boxKeys = box.WithDescendants().Select(inside => inside.Key).ToHashSet();
    HashSet<string> hiddenKeys = HiddenBoxes.Select(hiddenBox => hiddenBox.Key).ToHashSet();
    List<(MapLineViewModel Line, string HiddenKey)> found = new List<(MapLineViewModel Line, string HiddenKey)>();
    foreach (MapLineViewModel line in allLines)
    {
      if (boxKeys.Contains(line.SourceKey) && hiddenKeys.Contains(line.TargetKey))
      {
        found.Add((line, line.TargetKey));
      }
      else if (boxKeys.Contains(line.TargetKey) && hiddenKeys.Contains(line.SourceKey))
      {
        found.Add((line, line.SourceKey));
      }
    }

    return found;
  }

  // The box menu's Show Connected Nodes: brings back the hidden boxes joined to the selected box
  // (or a box inside it) by a line, one step out, whether Hide, Diffs Only or Show Removed hid them.
  // A box Diffs Only hid stays shown while it's on, and one Show Removed hid while it's off. While
  // connections are hidden, the lines to them come back too.
  [RelayCommand(CanExecute = nameof(CanShowConnectedNodes))]
  private void ShowConnectedNodes()
  {
    List<(MapLineViewModel Line, string HiddenKey)> neighborLines = HiddenNeighborLinesOf(Selection.SingleBox!);
    HashSet<string> neighborKeys = neighborLines.Select(found => found.HiddenKey).ToHashSet();
    hidden.RemoveAll(box => neighborKeys.Contains(box.Key));
    List<string> broughtBack = hiddenByView.Select(box => box.Key).Where(neighborKeys.Contains).ToList();
    BringBackHiddenByView(broughtBack);
    if (areConnectionsHidden)
    {
      connectionsShownBetween.UnionWith(neighborLines.Select(found => (found.Line.SourceKey, found.Line.TargetKey)));
    }

    OnHiddenChanged();
  }

  private bool CanShowConnectedNodes() => Selection.SingleBox is MapBoxViewModel box && !IsBusy && HiddenNeighborLinesOf(box).Count > 0;

  // The keys of every box hidden now: the ones hidden with Hide, and the ones Diffs Only hides.
  private HashSet<string> HiddenKeysNow(HashSet<string> viewHiddenKeys)
  {
    HashSet<string> keys = hidden.Select(box => box.Key).ToHashSet();
    keys.UnionWith(viewHiddenKeys);
    return keys;
  }

  // The keys of the boxes Diffs Only hides now, however deep: the ones marked outside the plan's
  // diffs (the primary diffs, with Primarily Nodes on) that weren't brought back by hand. None
  // while it's off.
  private HashSet<string> DiffsOnlyHiddenKeysOf(List<MapBoxViewModel> boxes)
  {
    LevelHiding hiding = LiveHiding();

    return boxes
      .SelectMany(box => box.WithDescendants())
      .Where(hiding.IsHiddenByDiffsOnly)
      .Select(box => box.Key)
      .ToHashSet();
  }

  // The keys of the boxes Show Removed hides now, however deep: the ones the plan removes that
  // weren't brought back by hand. None while it's on.
  private HashSet<string> RemovedHiddenKeysOf(List<MapBoxViewModel> boxes)
  {
    LevelHiding hiding = LiveHiding();

    return boxes
      .SelectMany(box => box.WithDescendants())
      .Where(hiding.IsHiddenByShowRemoved)
      .Select(box => box.Key)
      .ToHashSet();
  }

  // The level's hiding rule over its own sets, for use right away on the UI thread.
  private LevelHiding LiveHiding()
  {
    HashSet<string> hiddenKeys = hidden.Select(box => box.Key).ToHashSet();
    return new LevelHiding(hiddenKeys, IsDiffsOnly, IsPrimarilyNodes, IsShowingRemoved, shownByHand, shownRemovedByHand);
  }

  // The level's hiding rule as it is now, over copies of its sets, so it can be read off the UI
  // thread while the level changes.
  private LevelHiding HidingNow()
  {
    HashSet<string> hiddenKeys = hidden.Select(box => box.Key).ToHashSet();
    HashSet<string> shownByHandCopy = shownByHand.ToHashSet();
    HashSet<string> shownRemovedByHandCopy = shownRemovedByHand.ToHashSet();

    return new LevelHiding(
      hiddenKeys,
      IsDiffsOnly,
      IsPrimarilyNodes,
      IsShowingRemoved,
      shownByHandCopy,
      shownRemovedByHandCopy);
  }

  private bool IsNotHiddenByShowRemoved(MapLineViewModel line)
  {
    if (IsShowingRemoved || !line.IsWhollyRemoved)
    {
      return true;
    }

    return shownRemovedByHand.Contains(line.SourceKey) || shownRemovedByHand.Contains(line.TargetKey);
  }

  // Keeps boxes Diffs Only or Show Removed hid shown: each goes into the set of every one of the
  // two that hides it now.
  private void BringBackHiddenByView(IReadOnlyList<string> keys)
  {
    shownByHand.UnionWith(keys.Where(diffsOnlyHiddenKeys.Contains));
    shownRemovedByHand.UnionWith(keys.Where(removedHiddenKeys.Contains));
  }

  // The boxes Diffs Only hides, as Show Hidden lists them, in map order: none already hidden with Hide.
  private List<HiddenBoxViewModel> HiddenByViewOf(List<MapBoxViewModel> boxes, HashSet<string> viewHiddenKeys)
  {
    HashSet<string> hiddenByHandKeys = hidden.Select(box => box.Key).ToHashSet();
    return boxes
      .SelectMany(box => box.WithDescendants())
      .Where(box => viewHiddenKeys.Contains(box.Key) && !hiddenByHandKeys.Contains(box.Key))
      .Select(HiddenBoxViewModel.Of)
      .ToList();
  }

  // The hidden boxes' keys, with the keys of every box inside them.
  private static HashSet<string> OffScreenKeysOf(List<MapBoxViewModel> boxes, HashSet<string> hiddenKeys)
  {
    HashSet<string> keys = boxes
      .SelectMany(box => box.WithDescendants())
      .Where(box => hiddenKeys.Contains(box.Key))
      .SelectMany(box => box.WithDescendants())
      .Select(box => box.Key)
      .ToHashSet();

    keys.UnionWith(hiddenKeys);
    return keys;
  }

  private bool IsOnScreen(MapLineViewModel line)
  {
    return !offScreenKeys.Contains(line.SourceKey) && !offScreenKeys.Contains(line.TargetKey);
  }

  // Takes the selected box off the level, with the boxes inside it and every line to any of them.
  // It stays selected, so it's drawn selected again when it's shown. Run by the box menu's Hide
  // and Ctrl+H.
  [RelayCommand(CanExecute = nameof(CanHide))]
  private void Hide()
  {
    AddToHidden(Selection.SingleBox!);
    OnHiddenChanged();
  }

  private bool CanHide() => Selection.SingleBox is not null && !IsBusy;

  // Box menu → Hide Everything Else: hides every shown box but the shown selected build units and
  // code boxes of the system's own code, the boxes around them and the boxes inside them. Each
  // goes into Hide's list, so Show Hidden… and Show All Hidden bring it back. The map doesn't move.
  [RelayCommand(CanExecute = nameof(CanHideEverythingElse))]
  private void HideEverythingElse()
  {
    HashSet<string> keptKeys = Selection.ShownBoxes()
      .Where(box => box.IsSystemCode)
      .Select(box => box.Key)
      .ToHashSet();

    foreach (MapBoxViewModel box in EverythingElse.BoxesToHide(Boxes, keptKeys))
    {
      AddToHidden(box);
    }

    OnHiddenChanged();
  }

  private bool CanHideEverythingElse() => HasSystemCodeSelected() && !IsBusy;

  /// <summary>
  /// Hide Everything Else, when a shown selected box is the system's own code; otherwise nothing.
  /// </summary>
  protected IEnumerable<MapMenuItemViewModel> HideEverythingElseMenuItems()
  {
    if (!HasSystemCodeSelected())
    {
      return Array.Empty<MapMenuItemViewModel>();
    }

    return new[] { new MapMenuItemViewModel(MapText.HideEverythingElse, HideEverythingElseCommand) };
  }

  // Puts a box into Hide's list, dropping it from the boxes Diffs Only or Show Removed would hide
  // that were brought back by hand.
  private void AddToHidden(MapBoxViewModel box)
  {
    shownByHand.Remove(box.Key);
    shownRemovedByHand.Remove(box.Key);
    hidden.Add(HiddenBoxViewModel.Of(box));
  }

  // Opens the selected box's code in the code editor, or says why it can't. Run by the box menu's
  // Open in Editor and Ctrl+G. It only reads, so it stays on while the system is read only.
  [RelayCommand(CanExecute = nameof(CanOpenInEditor))]
  private Task OpenInEditor()
  {
    CodeSpotDto spot = Selection.SingleBox!.Spot!;
    return openInEditor!(spot);
  }

  private bool CanOpenInEditor() => openInEditor is not null && Selection.SingleBox?.Spot is not null;

  /// <summary>
  /// Open in Editor, with its shortcut, for a box menu, when the selected box has code to open
  /// (even code Core says can't be opened, so picking it says why); nothing otherwise.
  /// </summary>
  protected IEnumerable<MapMenuItemViewModel> OpenInEditorMenuItems()
  {
    if (!CanOpenInEditor())
    {
      yield break;
    }

    yield return new MapMenuItemViewModel(MapText.OpenInEditor, OpenInEditorCommand, MapText.OpenInEditorShortcutKey);
  }

  // View → Show Hidden: finds hidden boxes by name and shows the ones picked.
  [RelayCommand(CanExecute = nameof(HasHiddenBoxes))]
  private async Task ShowHidden()
  {
    ShowHiddenDialogViewModel dialog = new ShowHiddenDialogViewModel(this);
    await Dialogs.ShowDialog(dialog);
  }

  // View → Show All Hidden: shows every hidden box; while Diffs Only is on, turns it off on every
  // level, and while Show Removed is off, turns it back on for every level.
  [RelayCommand(CanExecute = nameof(HasHiddenBoxes))]
  private void ShowAllHidden()
  {
    hidden.Clear();
    shownByHand.Clear();
    shownRemovedByHand.Clear();
    if (IsDiffsOnly)
    {
      TurnOffDiffsOnlyEverywhere();
    }

    if (!IsShowingRemoved)
    {
      TurnOnShowRemovedEverywhere();
    }

    OnHiddenChanged();
  }

  private void TurnOnShowRemovedEverywhere()
  {
    if (TurnOnShowRemoved is null)
    {
      IsShowingRemoved = true;
      return;
    }

    TurnOnShowRemoved();
  }

  private void TurnOffDiffsOnlyEverywhere()
  {
    if (TurnOffDiffsOnly is null)
    {
      IsDiffsOnly = false;
      return;
    }

    TurnOffDiffsOnly();
  }

  private bool HasHiddenBoxes() => hidden.Count > 0 || hiddenByView.Count > 0;

  /// <summary>
  /// A copy of how this level looks to the architect, for the same level of a new window.
  /// </summary>
  public virtual LevelViewState ViewStateCopy()
  {
    List<HiddenBoxViewModel> hiddenCopy = hidden.ToList();
    List<string> shownByHandCopy = shownByHand.ToList();
    List<string> shownRemovedByHandCopy = shownRemovedByHand.ToList();
    List<CodeBoxRef> expandedCopy = expanded.ToList();
    List<CodeBoxRef> collapsedCopy = collapsed.ToList();
    List<string> connectionsShownToCopy = connectionsShownTo.ToList();
    List<string> connectionsShownFromCopy = connectionsShownFrom.ToList();
    List<(string Source, string Target)> connectionsShownBetweenCopy = connectionsShownBetween.ToList();
    IReadOnlyList<string> noFlowCollapsed = Array.Empty<string>();
    IReadOnlyList<string> noFlowOpened = Array.Empty<string>();

    return new LevelViewState(
      hiddenCopy,
      shownByHandCopy,
      shownRemovedByHandCopy,
      expandedCopy,
      collapsedCopy,
      areConnectionsHidden,
      connectionsShownToCopy,
      connectionsShownFromCopy,
      connectionsShownBetweenCopy,
      noFlowCollapsed,
      noFlowOpened);
  }

  /// <summary>
  /// Makes this level look as another window's same level did, then rebuilds it when it's shown.
  /// From then on, each changes on its own.
  /// </summary>
  public virtual void ApplyViewState(LevelViewState state)
  {
    Refill(hidden, state.Hidden);
    Refill(shownByHand, state.ShownByHand);
    Refill(shownRemovedByHand, state.ShownRemovedByHand);
    Refill(expanded, state.Expanded);
    Refill(collapsed, state.Collapsed);
    areConnectionsHidden = state.AreConnectionsHidden;
    Refill(connectionsShownTo, state.ConnectionsShownTo);
    Refill(connectionsShownFrom, state.ConnectionsShownFrom);
    Refill(connectionsShownBetween, state.ConnectionsShownBetween);

    NotifyHiddenBoxesChanged();
    ShowConnectionsToCommand.NotifyCanExecuteChanged();
    ShowConnectionsFromCommand.NotifyCanExecuteChanged();

    ReloadWhenShown();
  }

  /// <summary>
  /// Empties a set of a level's view state and fills it with another's.
  /// </summary>
  protected static void Refill<T>(ICollection<T> kept, IEnumerable<T> copied)
  {
    kept.Clear();
    foreach (T item in copied)
    {
      kept.Add(item);
    }
  }

  // View → Hide All Connections (Ctrl+'): takes every line off this level, until View → Show All
  // Connections, except the ones a box's Show Connections actions bring back. Kept while the
  // system is open, like hidden boxes, and never saved.
  [RelayCommand]
  private void HideAllConnections()
  {
    areConnectionsHidden = true;
    connectionsShownTo.Clear();
    connectionsShownFrom.Clear();
    connectionsShownBetween.Clear();
    OnConnectionsChanged();
  }

  // View → Show All Connections: every line on this level again.
  [RelayCommand]
  private void ShowAllConnections()
  {
    areConnectionsHidden = false;
    connectionsShownTo.Clear();
    connectionsShownFrom.Clear();
    connectionsShownBetween.Clear();
    OnConnectionsChanged();
  }

  // The box menu's Show Connections To This: brings back the lines ending at the selected box or
  // a box inside it.
  [RelayCommand(CanExecute = nameof(CanShowConnectionsOfSelected))]
  private void ShowConnectionsTo()
  {
    connectionsShownTo.Add(Selection.SingleBox!.Key);
    OnConnectionsChanged();
  }

  // The box menu's Show Connections From This: brings back the lines starting at the selected box
  // or a box inside it.
  [RelayCommand(CanExecute = nameof(CanShowConnectionsOfSelected))]
  private void ShowConnectionsFrom()
  {
    connectionsShownFrom.Add(Selection.SingleBox!.Key);
    OnConnectionsChanged();
  }

  private bool CanShowConnectionsOfSelected() => areConnectionsHidden && Selection.SingleBox is not null;

  private void OnConnectionsChanged()
  {
    ShowConnectionsToCommand.NotifyCanExecuteChanged();
    ShowConnectionsFromCommand.NotifyCanExecuteChanged();
    RequestReload();
  }

  // Which lines show: all of them, or, while connections are hidden, only the ones ending at (or
  // starting from) a box whose connections were brought back, or a box inside one.
  private ConnectionsShown ShownConnections()
  {
    if (!areConnectionsHidden)
    {
      return ConnectionsShown.All;
    }

    HashSet<string> targetKeys = KeysWithin(connectionsShownTo);
    HashSet<string> sourceKeys = KeysWithin(connectionsShownFrom);
    return new ConnectionsShown(false, targetKeys, sourceKeys, connectionsShownBetween);
  }

  private HashSet<string> KeysWithin(HashSet<string> boxKeys)
  {
    return AllBoxes
      .Where(box => boxKeys.Contains(box.Key))
      .SelectMany(box => box.WithDescendants())
      .Select(box => box.Key)
      .ToHashSet();
  }

  private void OnHiddenChanged()
  {
    NotifyHiddenBoxesChanged();
    RequestReload();
  }

  private void NotifyHiddenBoxesChanged()
  {
    ShowHiddenCommand.NotifyCanExecuteChanged();
    ShowAllHiddenCommand.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(HiddenBoxes));
  }

  /// <summary>
  /// Shows what's under a box: on code levels, its contents inside it.
  /// </summary>
  protected virtual void ShowContentsOf(MapBoxViewModel box)
  {
    expanded.Add(box.Node!.Value);
    collapsed.Remove(box.Node!.Value);
    RequestReload();
  }

  /// <summary>
  /// Hides what's under a box: on code levels, its contents inside it.
  /// </summary>
  protected virtual void HideContentsOf(MapBoxViewModel box)
  {
    expanded.Remove(box.Node!.Value);
    collapsed.Add(box.Node!.Value);
    RequestReload();
  }

  // Shows what's under a box: the box clicked, or the selected one.
  [RelayCommand(CanExecute = nameof(CanExpand))]
  private void Expand(MapBoxViewModel? box) => ShowContentsOf((box ?? Selection.SingleBox)!);

  [RelayCommand(CanExecute = nameof(CanCollapse))]
  private void Collapse(MapBoxViewModel? box) => HideContentsOf((box ?? Selection.SingleBox)!);

  // Ctrl+E: expands the selected box, or collapses it when it's expanded.
  [RelayCommand(CanExecute = nameof(CanToggleExpand))]
  private void ToggleExpand()
  {
    if (Selection.SingleBox!.ShowsContents)
    {
      Collapse(null);
      return;
    }

    Expand(null);
  }

  private bool CanToggleExpand() => CanExpand(null) || CanCollapse(null);

  private bool CanExpand(MapBoxViewModel? box)
  {
    MapBoxViewModel? target = box ?? Selection.SingleBox;
    return target?.HasToggle == true && !target.ShowsContents && !IsBusy;
  }

  private bool CanCollapse(MapBoxViewModel? box)
  {
    MapBoxViewModel? target = box ?? Selection.SingleBox;
    return target?.HasToggle == true && target.ShowsContents && !IsBusy;
  }

  // Refreshes the build unit the selected line's far end is in, so the mismatch can clear.
  [RelayCommand(CanExecute = nameof(CanRefreshMismatched))]
  private async Task RefreshMismatched()
  {
    MismatchDto mismatch = Selection.SingleLine!.Mismatch!;
    await GenerateBuildUnit(mismatch.BuildUnit);
  }

  private bool CanRefreshMismatched() => Selection.SingleLine?.Mismatch?.CanRefresh == true && CanEdit();

  // Lines of links found in code stand for no one link, so there's nothing to remove.
  private bool HasSelectedHandMadeLine() => Selection.SingleLine?.Link is not null && CanEdit();

  // Works out the link's verdicts off the UI thread. They're drawn only if it's still the link
  // being drawn: any change ends linking, and what Core said may no longer hold. A rule Core says
  // the start breaks ends linking and is shown.
  private async Task FillTargets(LinkingViewModel linking, LinkEndRef source)
  {
    ItemId sourcePointId = linking.SourcePoint.Id;
    LinkTargetsDto targets;
    try
    {
      targets = await Activity.RunInBackground(() => OpenSystem.LinkTargetsFor(source, sourcePointId));
    }
    catch (DomainRuleException exception)
    {
      linking.Abandon();
      EndLinking(linking);
      await Dialogs.ShowError(exception.Message);
      return;
    }

    linking.Fill(targets);
    if (Linking != linking)
    {
      return;
    }

    OnPropertyChanged(nameof(Linking));
  }

  private void EndLinking(LinkingViewModel linking)
  {
    if (Linking != linking)
    {
      return;
    }

    CancelLinking();
  }

  // A region is the same link end on every level; what any other box is depends on the level.
  private LinkEndRef EndOf(MapBoxViewModel box)
  {
    return box.RegionId is ItemId regionId ? LinkEndRef.ForRegion(regionId) : LinkEndOf(box);
  }

  private IntegrationRef LinkFrom(LinkingViewModel linking, LinkEndRef target, LinkPairDto pair)
  {
    LinkEndRef source = EndOf(linking.Source);

    return new IntegrationRef(
      source,
      linking.SourcePoint.Id,
      target,
      pair.TargetPointId,
      pair.PatternId);
  }

  private async Task AddLink(IntegrationRef link)
  {
    try
    {
      await Activity.WriteInBackground(() => OpenSystem.AddIntegration(link));
    }
    catch (DomainRuleException exception)
    {
      await Dialogs.ShowError(exception.Message);
    }
  }

  // While a map action runs, the commands wait: each one checks again when it starts or ends.
  private void OnActivityPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
  {
    if (args.PropertyName != nameof(MapActivity.IsBusy))
    {
      return;
    }

    OnPropertyChanged(nameof(IsBusy));
    NotifySelectionChanged();
  }

  // Any change to the system ends a link being drawn: what Core said it could reach may no longer
  // hold.
  // A comment on the selection is on every shown selected box and line it can name.
  private ThreadPlaceDto? SelectionPlace()
  {
    IEnumerable<NoteTargetRef?> boxTargets = Selection.ShownBoxes().Select(TargetOf);
    IEnumerable<NoteTargetRef?> lineTargets = Selection.ShownLines().Select(TargetOf);
    List<NoteTargetRef> targets = boxTargets.Concat(lineTargets).OfType<NoteTargetRef>().ToList();
    return targets.Count == 0 ? null : ThreadPlaceDto.OnItems(targets);
  }

  // A comment on empty space is inside what the level looks at.
  private ThreadPlaceDto InsidePlace()
  {
    if (ThreadView.Scope is PlanItemRef scope)
    {
      return ThreadPlaceDto.InsideOf(scope);
    }

    return ThreadPlaceDto.InsideWorld();
  }

  private void OnOpenSystemChanged(object? sender, OpenSystemChangedEventArgs args)
  {
    CancelLinking();
    if (args.IdChange is ItemIdChange idChange)
    {
      pendingIdChanges.Add(idChange);
    }

    ReloadWhenShown();
    OnPropertyChanged(nameof(IsReadOnly));
    OnPropertyChanged(nameof(MapMenuItems));
    NotifySelectionChanged();
  }

  // The lines a level shows while its connections may be hidden.
  private sealed record ConnectionsShown(
    bool IsEveryLine,
    HashSet<string> TargetKeys,
    HashSet<string> SourceKeys,
    IReadOnlySet<(string Source, string Target)> Pairs)
  {
    public static ConnectionsShown All { get; } = new ConnectionsShown(
      true,
      new HashSet<string>(),
      new HashSet<string>(),
      new HashSet<(string Source, string Target)>());

    public bool Includes(MapLineViewModel line)
    {
      if (IsEveryLine || TargetKeys.Contains(line.TargetKey) || SourceKeys.Contains(line.SourceKey))
      {
        return true;
      }

      return Pairs.Contains((line.SourceKey, line.TargetKey));
    }
  }

  // A level's menu entries with the region ones after them.
  private sealed record MenuWithRegionItems(
    IReadOnlyList<MapMenuItemViewModel> Items,
    IReadOnlyList<MapMenuItemViewModel> RegionItems,
    IReadOnlyList<MapMenuItemViewModel> All);
}
