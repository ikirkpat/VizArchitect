using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One level of the map: its boxes, the lines between them, the selected box, and its right-click
/// menus. Each level of the map (World, System, Component, and later ones) derives from this.
/// </summary>
/// <remarks>
/// A level reloads its boxes whenever the open system changes.
/// </remarks>
public abstract partial class MapLevelViewModel : ObservableObject
{
  [ObservableProperty]
  private MapBoxViewModel? selectedBox;

  [ObservableProperty]
  private LinkingViewModel? linking;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(MismatchText))]
  [NotifyPropertyChangedFor(nameof(IsMismatchRefreshShown))]
  private MapLineViewModel? selectedLine;

  private readonly List<CodeBoxRef> expanded = new List<CodeBoxRef>();
  private readonly List<CodeBoxRef> collapsed = new List<CodeBoxRef>();
  private readonly List<HiddenBoxViewModel> hidden = new List<HiddenBoxViewModel>();
  private HashSet<string> offScreenKeys = new HashSet<string>();
  private readonly HashSet<string> connectionsShownTo = new HashSet<string>();
  private readonly HashSet<string> connectionsShownFrom = new HashSet<string>();
  private bool areConnectionsHidden;
  private readonly Func<CodeSpotDto, Task>? openInEditor;
  private readonly List<ItemIdChange> pendingIdChanges = new List<ItemIdChange>();
  private bool isShown = true;
  private bool isOutOfDate;
  private int reloadNumber;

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
  /// Raised when the user asks for a change to how this level is shown that only the map can make,
  /// such as fitting every box in view.
  /// </summary>
  public event EventHandler<MapViewRequest>? ViewRequested;

  /// <summary>
  /// One box per item on this level.
  /// </summary>
  public ObservableCollection<MapBoxViewModel> Boxes { get; } = new ObservableCollection<MapBoxViewModel>();

  /// <summary>
  /// One line per link between the items on this level.
  /// </summary>
  public ObservableCollection<MapLineViewModel> Lines { get; } = new ObservableCollection<MapLineViewModel>();

  /// <summary>
  /// Every box on this level, with the boxes shown inside expanded ones.
  /// </summary>
  public IEnumerable<MapBoxViewModel> AllBoxes => Boxes.SelectMany(box => box.WithDescendants());

  /// <summary>
  /// Whether the box is drawn picked out as another copy of what the selected box stands for. Only
  /// a method flow, which draws a member as often as it's used, has copies.
  /// </summary>
  public virtual bool IsHighlighted(MapBoxViewModel box) => false;

  /// <summary>
  /// Whether the line goes to or from the selected box, or a box shown inside it. False when no
  /// box is selected.
  /// </summary>
  public bool IsConnectedToSelectedBox(MapLineViewModel line)
  {
    if (SelectedBox is null)
    {
      return false;
    }

    HashSet<string> selectedKeys = SelectedBox.WithDescendants().Select(box => box.Key).ToHashSet();
    return selectedKeys.Contains(line.SourceKey) || selectedKeys.Contains(line.TargetKey);
  }

  /// <summary>
  /// The boxes hidden on this level, in the order they were hidden. Screen state: kept while the
  /// system is open, never saved.
  /// </summary>
  public IReadOnlyList<HiddenBoxViewModel> HiddenBoxes => hidden;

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
      if (SelectedLine?.IsMissingReference == true)
      {
        return MissingReferenceText(SelectedLine);
      }

      MismatchDto? mismatch = SelectedLine?.Mismatch;
      if (mismatch is null)
      {
        return SelectedLine?.PlanProblem;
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
  public bool IsMismatchRefreshShown => SelectedLine?.Mismatch is not null;

  /// <summary>
  /// The entries of the menu shown when empty space on this level is right-clicked.
  /// </summary>
  public abstract IReadOnlyList<MapMenuItemViewModel> MapMenuItems { get; }

  /// <summary>
  /// The entries of the menu shown when a box on this level is right-clicked: the level's own,
  /// and Revert Change when the open plan changes the selected box.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> BoxMenuItems
  {
    get
    {
      // The level's own list is kept as is when nothing is added, so the menu isn't rebuilt.
      if (!IsChangedByOpenPlan(SelectedBox?.PlanLook) || SelectedBox is null || PlanItemOf(SelectedBox) is null)
      {
        return LevelBoxMenuItems;
      }

      return LevelBoxMenuItems.Append(new MapMenuItemViewModel(MapText.RevertChange, RevertSelectedBoxChangeCommand)).ToList();
    }
  }

  /// <summary>
  /// The entries of the menu shown when a line on this level is right-clicked: the level's own,
  /// and Revert Change when the open plan changes the selected link.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> LineMenuItems
  {
    get
    {
      if (!IsChangedByOpenPlan(SelectedLine?.PlanLook) || SelectedLine?.Link is null)
      {
        return LevelLineMenuItems;
      }

      return LevelLineMenuItems.Append(new MapMenuItemViewModel(MapText.RevertChange, RevertSelectedLineChangeCommand)).ToList();
    }
  }

  /// <summary>
  /// The level's own entries of the box menu.
  /// </summary>
  protected abstract IReadOnlyList<MapMenuItemViewModel> LevelBoxMenuItems { get; }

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
  /// Whether the level has no boxes, so its <see cref="EmptyHint"/> is shown.
  /// </summary>
  public bool IsEmpty => Boxes.Count == 0;

  /// <summary>
  /// How far down the map this level is: 0 for the world view, one more for each level below.
  /// </summary>
  public abstract int Depth { get; }

  /// <summary>
  /// Opens a box's item to show the level below it, if it has one. Run by a double-click and the
  /// box menu's Open.
  /// </summary>
  public abstract IRelayCommand<MapBoxViewModel?> OpenBoxCommand { get; }

  /// <summary>
  /// Removes the selected item, asking first. Bound to the Delete and Backspace keys.
  /// </summary>
  public abstract IAsyncRelayCommand RemoveSelectedCommand { get; }

  /// <summary>
  /// The source points a box's item has: where links can start from. None on levels whose items
  /// can't be linked, and none while the level is read only.
  /// </summary>
  public IReadOnlyList<SourcePointDto> SourcePointsOf(MapBoxViewModel box)
  {
    if (IsReadOnly)
    {
      return Array.Empty<SourcePointDto>();
    }

    return ItemSourcePointsOf(box);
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

    SelectedBox = box;
    LinkingViewModel linking = new LinkingViewModel(box, sourcePoint);
    Linking = linking;
    _ = FillTargets(linking, LinkEndOf(box));
  }

  /// <summary>
  /// Where the last palette drop on this level was, for the box it adds to go there; null once
  /// the map has placed it, or with no drop pending.
  /// </summary>
  public MapDropSpot? PendingDropSpot { get; private set; }

  /// <summary>
  /// Takes in a palette entry dropped at <paramref name="spot"/>, on <paramref name="into"/>, on
  /// <paramref name="onLine"/>, or on empty space, and gives where its draft goes once applied.
  /// </summary>
  public PlanDraftPlace DropFromPalette(PaletteItemViewModel item, MapDropSpot spot, MapBoxViewModel? into, MapLineViewModel? onLine = null)
  {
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

    LinkEndRef target = LinkEndOf(box);
    IntegrationRef link = LinkFrom(linking, target, pair);
    await AddLink(link);
  }

  /// <summary>
  /// Finishes the link being drawn on empty space: asks for a new item there and links to it, or
  /// makes nothing if the user backs out. Does nothing when no link is being drawn.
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
    if (linking.Targets!.Pairs.Count == 0)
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

    SelectedBox = box;
  }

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
    HiddenBoxViewModel? hiddenBox = hidden.FirstOrDefault(candidate => candidate.Key == key);
    if (hiddenBox is not null)
    {
      Show(new[] { hiddenBox });
    }

    MapBoxViewModel? box = AllBoxes.FirstOrDefault(candidate => candidate.Key == key);
    if (box is null)
    {
      return;
    }

    SelectedBox = box;
    ViewRequested?.Invoke(this, MapViewRequest.CenterOnSelectedBox);
  }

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
  /// Shows hidden boxes again, with their lines, right away. Boxes not hidden are ignored.
  /// </summary>
  public void Show(IEnumerable<HiddenBoxViewModel> boxes)
  {
    List<HiddenBoxViewModel> shown = boxes.ToList();
    int removedCount = hidden.RemoveAll(shown.Contains);
    if (removedCount == 0)
    {
      return;
    }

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
    if (SelectedBox?.ShowsContents == true)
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
  /// One line per pattern among these links, saying how many of them follow it. Shown in the
  /// question asked before removing an item that has links.
  /// </summary>
  protected static IEnumerable<string> LinkCountLines(IEnumerable<IntegrationDto> links)
  {
    foreach (IGrouping<string, IntegrationDto> pattern in links.GroupBy(link => link.PatternName))
    {
      int count = pattern.Count();
      yield return string.Format(CultureInfo.CurrentCulture, DialogText.LinkCountLineFormat, pattern.Key, count);
    }
  }

  /// <summary>
  /// The line for a link, from its source's box to its target's box, labeled with its pattern.
  /// </summary>
  protected static MapLineViewModel LineFor(IntegrationDto integration)
  {
    IntegrationRef link = integration.Link;
    string sourceKey = link.Source.Id!.Value;
    string targetKey = link.Target.Id!.Value;
    return new MapLineViewModel(link, sourceKey, targetKey, integration.PatternName, planStatus: integration.PlanStatus);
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
      line.PlanStatus);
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
  /// Starts rebuilding the level, with the map busy until it's done. The ID changes kept while the
  /// level was hidden go with it.
  /// </summary>
  protected void RequestReload()
  {
    List<ItemIdChange> idChanges = pendingIdChanges.ToList();
    pendingIdChanges.Clear();
    isOutOfDate = false;
    _ = Activity.Run(() => ReloadAsync(idChanges));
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

  /// <summary>
  /// Replaces the boxes with new ones, keeping the selection on the box with the same key. Hidden
  /// boxes, and the boxes inside them, are left out.
  /// </summary>
  protected void ReplaceBoxes(IEnumerable<MapBoxViewModel> boxes)
  {
    string? selectedKey = SelectedBox?.Key;
    List<MapBoxViewModel> allBoxes = boxes.ToList();
    HashSet<string> hiddenKeys = hidden.Select(box => box.Key).ToHashSet();
    offScreenKeys = OffScreenKeysOf(allBoxes, hiddenKeys);

    Boxes.Clear();
    foreach (MapBoxViewModel box in allBoxes.Where(candidate => !hiddenKeys.Contains(candidate.Key)))
    {
      Boxes.Add(box.Without(hiddenKeys));
    }

    SelectedBox = AllBoxes.FirstOrDefault(box => box.Key == selectedKey);
    OnPropertyChanged(nameof(IsEmpty));
  }

  /// <summary>
  /// Replaces the lines with new ones, keeping the selection on the line for the same link. Lines
  /// to or from a box left out by the last <see cref="ReplaceBoxes"/> are left out too.
  /// </summary>
  protected void ReplaceLines(IEnumerable<MapLineViewModel> lines)
  {
    MapLineViewModel? selected = SelectedLine;

    ConnectionsShown shown = ShownConnections();
    Lines.Clear();
    foreach (MapLineViewModel line in lines.Where(IsOnScreen).Where(shown.Includes))
    {
      Lines.Add(line);
    }

    SelectedLine = selected is null ? null : Lines.FirstOrDefault(line => line.IsSameLineAs(selected));
  }

  /// <summary>
  /// Removes the selected line's link, without asking. Run by the line menu's Remove, and by Delete
  /// and Backspace while a line is selected.
  /// </summary>
  [RelayCommand(CanExecute = nameof(HasSelectedHandMadeLine))]
  protected async Task RemoveIntegration()
  {
    IntegrationRef link = SelectedLine!.Link!.Value;

    try
    {
      OpenSystem.RemoveIntegration(link);
    }
    catch (DomainRuleException exception)
    {
      await Dialogs.ShowError(exception.Message);
    }
  }

  // One thing is selected at a time: a box or a line.
  partial void OnSelectedBoxChanged(MapBoxViewModel? value)
  {
    if (value is not null)
    {
      SelectedLine = null;
    }

    NotifySelectionChanged();
  }

  partial void OnSelectedLineChanged(MapLineViewModel? value)
  {
    if (value is not null)
    {
      SelectedBox = null;
    }

    NotifySelectionChanged();
  }

  // Commands that need a selection also wait until no link is being drawn.
  partial void OnLinkingChanged(LinkingViewModel? value) => NotifySelectionChanged();

  [RelayCommand(CanExecute = nameof(CanEdit))]
  private async Task RevertSelectedBoxChange()
  {
    if (SelectedBox is not null && PlanItemOf(SelectedBox) is PlanItemRef item)
    {
      await PlanReverter.Revert(OpenSystem, Dialogs, item);
    }
  }

  [RelayCommand(CanExecute = nameof(CanEdit))]
  private async Task RevertSelectedLineChange()
  {
    if (SelectedLine?.Link is IntegrationRef link)
    {
      await PlanReverter.Revert(OpenSystem, Dialogs, PlanItemRef.ForLink(link));
    }
  }

  private bool IsChangedByOpenPlan(PlanLook? look) => OpenSystem.OpenPlanId is not null && look is PlanLook shown && shown != PlanLook.None;

  private void NotifySelectionChanged()
  {
    OnPropertyChanged(nameof(BoxMenuItems));
    RemoveIntegrationCommand.NotifyCanExecuteChanged();
    RefreshMismatchedCommand.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(LineMenuItems));
    ExpandCommand.NotifyCanExecuteChanged();
    CollapseCommand.NotifyCanExecuteChanged();
    ToggleExpandCommand.NotifyCanExecuteChanged();
    HideCommand.NotifyCanExecuteChanged();
    OpenInEditorCommand.NotifyCanExecuteChanged();
    ShowConnectionsToCommand.NotifyCanExecuteChanged();
    ShowConnectionsFromCommand.NotifyCanExecuteChanged();
    ShowBreakdownCommand.NotifyCanExecuteChanged();
    OnSelectionChanged();
  }

  // Says between which boxes the selected rolled-up line runs, the saved link it shows if any, and
  // how many of its links follow each pattern, with their own patterns under those they rolled up
  // through.
  [RelayCommand(CanExecute = nameof(IsRollUpSelected))]
  private async Task ShowBreakdown()
  {
    MapLineViewModel line = SelectedLine!;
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

  private bool IsRollUpSelected() => SelectedLine?.IsRollUp == true;

  private string NameOfBox(string key) => AllBoxes.First(box => box.Key == key).Name;

  private string MissingReferenceText(MapLineViewModel line)
  {
    string userName = NameOfBox(line.SourceKey);
    string usedName = NameOfBox(line.TargetKey);
    return string.Format(CultureInfo.CurrentCulture, MapText.MissingReferenceFormat, userName, usedName);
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
  // Run by the box menu's Hide and Ctrl+H.
  [RelayCommand(CanExecute = nameof(CanHide))]
  private void Hide()
  {
    hidden.Add(HiddenBoxViewModel.Of(SelectedBox!));
    SelectedBox = null;
    OnHiddenChanged();
  }

  private bool CanHide() => SelectedBox is not null && !IsBusy;

  // Opens the selected box's code in the code editor, or says why it can't. Run by the box menu's
  // Open in Editor and Ctrl+G. It only reads, so it stays on while the system is read only.
  [RelayCommand(CanExecute = nameof(CanOpenInEditor))]
  private Task OpenInEditor()
  {
    CodeSpotDto spot = SelectedBox!.Spot!;
    return openInEditor!(spot);
  }

  private bool CanOpenInEditor() => openInEditor is not null && SelectedBox?.Spot is not null;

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

  // View → Show All Hidden.
  [RelayCommand(CanExecute = nameof(HasHiddenBoxes))]
  private void ShowAllHidden()
  {
    hidden.Clear();
    OnHiddenChanged();
  }

  private bool HasHiddenBoxes() => hidden.Count > 0;

  // View → Hide All Connections (Ctrl+'): takes every line off this level, until View → Show All
  // Connections, except the ones a box's Show Connections actions bring back. Kept while the
  // system is open, like hidden boxes, and never saved.
  [RelayCommand]
  private void HideAllConnections()
  {
    areConnectionsHidden = true;
    connectionsShownTo.Clear();
    connectionsShownFrom.Clear();
    OnConnectionsChanged();
  }

  // View → Show All Connections: every line on this level again.
  [RelayCommand]
  private void ShowAllConnections()
  {
    areConnectionsHidden = false;
    connectionsShownTo.Clear();
    connectionsShownFrom.Clear();
    OnConnectionsChanged();
  }

  // The box menu's Show Connections To This: brings back the lines ending at the selected box or
  // a box inside it.
  [RelayCommand(CanExecute = nameof(CanShowConnectionsOfSelected))]
  private void ShowConnectionsTo()
  {
    connectionsShownTo.Add(SelectedBox!.Key);
    OnConnectionsChanged();
  }

  // The box menu's Show Connections From This: brings back the lines starting at the selected box
  // or a box inside it.
  [RelayCommand(CanExecute = nameof(CanShowConnectionsOfSelected))]
  private void ShowConnectionsFrom()
  {
    connectionsShownFrom.Add(SelectedBox!.Key);
    OnConnectionsChanged();
  }

  private bool CanShowConnectionsOfSelected() => areConnectionsHidden && SelectedBox is not null;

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
    return new ConnectionsShown(false, targetKeys, sourceKeys);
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
    ShowHiddenCommand.NotifyCanExecuteChanged();
    ShowAllHiddenCommand.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(HiddenBoxes));
    RequestReload();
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
  private void Expand(MapBoxViewModel? box) => ShowContentsOf((box ?? SelectedBox)!);

  [RelayCommand(CanExecute = nameof(CanCollapse))]
  private void Collapse(MapBoxViewModel? box) => HideContentsOf((box ?? SelectedBox)!);

  // Ctrl+E: expands the selected box, or collapses it when it's expanded.
  [RelayCommand(CanExecute = nameof(CanToggleExpand))]
  private void ToggleExpand()
  {
    if (SelectedBox!.ShowsContents)
    {
      Collapse(null);
      return;
    }

    Expand(null);
  }

  private bool CanToggleExpand() => CanExpand(null) || CanCollapse(null);

  private bool CanExpand(MapBoxViewModel? box)
  {
    MapBoxViewModel? target = box ?? SelectedBox;
    return target?.HasToggle == true && !target.ShowsContents && !IsBusy;
  }

  private bool CanCollapse(MapBoxViewModel? box)
  {
    MapBoxViewModel? target = box ?? SelectedBox;
    return target?.HasToggle == true && target.ShowsContents && !IsBusy;
  }

  // Refreshes the build unit the selected line's far end is in, so the mismatch can clear.
  [RelayCommand(CanExecute = nameof(CanRefreshMismatched))]
  private async Task RefreshMismatched()
  {
    MismatchDto mismatch = SelectedLine!.Mismatch!;
    await GenerateBuildUnit(mismatch.BuildUnit);
  }

  private bool CanRefreshMismatched() => SelectedLine?.Mismatch?.CanRefresh == true && CanEdit();

  // Lines of links found in code stand for no one link, so there's nothing to remove.
  private bool HasSelectedHandMadeLine() => SelectedLine?.Link is not null && CanEdit();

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

  private IntegrationRef LinkFrom(LinkingViewModel linking, LinkEndRef target, LinkPairDto pair)
  {
    LinkEndRef source = LinkEndOf(linking.Source);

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
      OpenSystem.AddIntegration(link);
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
  private void OnOpenSystemChanged(object? sender, OpenSystemChangedEventArgs args)
  {
    CancelLinking();
    if (args.IdChange is ItemIdChange idChange)
    {
      pendingIdChanges.Add(idChange);
    }

    ReloadWhenShown();
    OnPropertyChanged(nameof(IsReadOnly));
    NotifySelectionChanged();
  }

  // The lines a level shows while its connections may be hidden.
  private sealed record ConnectionsShown(bool IsEveryLine, HashSet<string> TargetKeys, HashSet<string> SourceKeys)
  {
    public static ConnectionsShown All { get; } = new ConnectionsShown(true, new HashSet<string>(), new HashSet<string>());

    public bool Includes(MapLineViewModel line)
    {
      return IsEveryLine || TargetKeys.Contains(line.TargetKey) || SourceKeys.Contains(line.SourceKey);
    }
  }
}
