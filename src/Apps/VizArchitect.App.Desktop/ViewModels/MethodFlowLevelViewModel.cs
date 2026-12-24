using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One member's method flow: the member, fanning out to its steps in the order they're written,
/// each used member expanded into its own steps. Core works out the flow
/// (<see cref="IOpenSystem.MethodFlowFor"/>); this level only draws it, as one box per node, one
/// line per step down a branch, and a frame per run of a type's members. Under a plan, steps can
/// be dropped from the palette, moved onto another node, and removed.
/// </summary>
public sealed class MethodFlowLevelViewModel : MapLevelViewModel
{
  /// <summary>
  /// A flow with more nodes than this shows the loading bar at once, before it's laid out and
  /// drawn, since that holds up the UI thread for longer than the bar's usual delay.
  /// </summary>
  public const int BarAtOnceNodeCount = 1000;

  private const int DepthOfComponentLevel = 2;

  private readonly Func<CodeShowOptions> showOptions;
  private readonly Action<CodeScopeRef> openCode;
  private readonly HashSet<string> collapsed = new HashSet<string>(StringComparer.Ordinal);
  private readonly HashSet<string> opened = new HashSet<string>(StringComparer.Ordinal);
  private readonly AsyncRelayCommand removeSelectedStep;
  private Dictionary<string, FlowSpot> spots = new Dictionary<string, FlowSpot>(StringComparer.Ordinal);
  private IReadOnlyList<CodeCrumbDto> path = Array.Empty<CodeCrumbDto>();

  /// <summary>
  /// Creates the level showing a member's method flow.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="member">The member scoped into.</param>
  /// <param name="dialogs">Shows why the flow can't be shown.</param>
  /// <param name="showOptions">What the View menu says to show: platform libraries among them.</param>
  /// <param name="openInEditor">Opens a node's code in the code editor, or shows why it can't be opened.</param>
  /// <param name="activity">Runs the level's slow work, with the map busy meanwhile.</param>
  /// <param name="openCode">Shows a code level, for a class box opened to its type.</param>
  public MethodFlowLevelViewModel(
    IOpenSystem openSystem,
    CodeBoxRef member,
    IDialogService dialogs,
    Func<CodeShowOptions> showOptions,
    Func<CodeSpotDto, Task> openInEditor,
    MapActivity activity,
    Action<CodeScopeRef> openCode)
    : base(openSystem, dialogs, activity, openInEditor)
  {
    Member = member;
    this.showOptions = showOptions;
    this.openCode = openCode;
    removeSelectedStep = new AsyncRelayCommand(RemoveSelectedStep, CanRemoveSelectedStep);

    RequestReload();
  }

  /// <summary>
  /// The member scoped into.
  /// </summary>
  public CodeBoxRef Member { get; }

  /// <summary>
  /// The way down to the member, as Core worked it out at the last reload, ending with the member.
  /// </summary>
  public IReadOnlyList<CodeCrumbDto> Path
  {
    get => path;
    private set => SetProperty(ref path, value);
  }

  /// <summary>
  /// Why the flow can't show, as Core said at the last reload: the member is gone, or it has no
  /// flow to show; null after a good reload. Raised on every reload that fails, even for the same
  /// reason, so the map can act on each one.
  /// </summary>
  public string? GoneReason { get; private set; }

  /// <inheritdoc />
  protected override IReadOnlyList<MapMenuItemViewModel> LevelMapMenuItems { get; } = Array.Empty<MapMenuItemViewModel>();

  /// <inheritdoc />
  /// <remarks>None: a method flow holds steps, not boxes to put in regions.</remarks>
  public override CodeScopeRef? ScopeRef => null;

  /// <inheritdoc />
  /// <remarks>The member whose flow is shown.</remarks>
  protected override ThreadViewRef ThreadView
  {
    get
    {
      PlanItemRef member = PlanItemRef.ForBox(ItemKind.Member, Member);
      CodeGrouping grouping = showOptions().Grouping;

      return new ThreadViewRef(member, grouping);
    }
  }

  /// <inheritdoc />
  /// <remarks>Expand or Collapse on a node with steps under it, then Open in Editor, then Remove Step under a plan.</remarks>
  protected override IReadOnlyList<MapMenuItemViewModel> LevelBoxMenuItems
  {
    get
    {
      List<MapMenuItemViewModel> items = new List<MapMenuItemViewModel>();
      if (Selection.SingleBox?.HasToggle == true)
      {
        items.Add(ExpandOrCollapseMenuItem());
      }

      items.AddRange(OpenInEditorMenuItems());
      if (CanRemoveSelectedStep())
      {
        items.Add(new MapMenuItemViewModel(MapText.RemoveFlowStep, RemoveSelectedCommand));
      }

      return items;
    }
  }

  /// <inheritdoc />
  public override string EmptyHint => MapText.NoMethodFlowHint;

  /// <inheritdoc />
  public override int Depth => DepthOfComponentLevel + Math.Max(Path.Count, 1);

  /// <inheritdoc />
  /// <remarks>Removes the selected step from its member's flow, under a plan.</remarks>
  protected override IAsyncRelayCommand RemoveOneCommand => removeSelectedStep;

  // Steps change only under a plan, and not while another app holds the edit lock.
  private bool CanEditFlow => OpenSystem.OpenPlanId is not null && OpenSystem.CanEdit;

  /// <summary>
  /// What the selected box's copies share, or null with nothing selected: every box with this copy
  /// key is highlighted.
  /// </summary>
  public string? HighlightedCopyKey => Selection.SingleBox?.CopyKey;

  /// <inheritdoc />
  /// <remarks>Every copy of the selected node or class box is, the selected one among them.</remarks>
  public override bool IsHighlighted(MapBoxViewModel box)
  {
    return HighlightedCopyKey is not null && box.CopyKey == HighlightedCopyKey;
  }

  /// <inheritdoc />
  public override LevelViewState ViewStateCopy()
  {
    List<string> collapsedCopy = collapsed.ToList();
    List<string> openedCopy = opened.ToList();

    return base.ViewStateCopy() with { FlowCollapsed = collapsedCopy, FlowOpened = openedCopy };
  }

  /// <inheritdoc />
  public override void ApplyViewState(LevelViewState state)
  {
    Refill(collapsed, state.FlowCollapsed);
    Refill(opened, state.FlowOpened);

    base.ApplyViewState(state);
  }

  /// <summary>
  /// Shows what's under a closed node, or hides what's under an open one. A used member's own
  /// flow starts closed, so opening one remembers it as opened. What's opened and collapsed is kept
  /// while the system is open. Does nothing for a box that isn't a node.
  /// </summary>
  public void Toggle(MapBoxViewModel box)
  {
    if (box.FlowPath is not string nodePath)
    {
      return;
    }

    bool isUsedMember = box.FlowNode?.Kind == FlowNodeKind.MemberUse && box.FlowNode.Box is not null;
    if (box.IsFlowCollapsed)
    {
      Open(nodePath, isUsedMember);
    }
    else
    {
      Close(nodePath, isUsedMember);
    }

    RequestReload();
  }

  // A used member is opened by name, since its own flow starts closed; anything else just stops
  // being collapsed.
  private void Open(string nodePath, bool isUsedMember)
  {
    collapsed.Remove(nodePath);
    if (isUsedMember)
    {
      opened.Add(nodePath);
    }
  }

  // A used member the architect opened goes back to how it starts, closed; anything else is
  // collapsed.
  private void Close(string nodePath, bool isUsedMember)
  {
    if (isUsedMember && opened.Remove(nodePath))
    {
      return;
    }

    collapsed.Add(nodePath);
  }

  /// <summary>
  /// Moves the step <paramref name="step"/> stands for to right after the node
  /// <paramref name="onto"/> stands for, in the same member's flow. Does nothing with no plan
  /// open, while read only, or when either box isn't a node.
  /// </summary>
  public void MoveStep(MapBoxViewModel step, MapBoxViewModel onto)
  {
    if (!CanEditFlow || StepOf(step) is not FlowStepRef moved || PlaceAfter(onto) is not (CodeBoxRef member, FlowPlace place))
    {
      return;
    }

    if (member != moved.Member)
    {
      _ = Dialogs.ShowError(MapText.MoveStepToOtherFlowReason);
      return;
    }

    _ = Write(() => OpenSystem.MoveFlowStep(moved, place));
  }

  /// <inheritdoc />
  /// <remarks>A member use starts a draft, to pick its member; any other step is added right after the node it's dropped on.</remarks>
  protected override PlanDraftPlace DraftPlaceFor(PaletteItemViewModel item, MapBoxViewModel? into)
  {
    if (into is null || PlaceAfter(into) is not (CodeBoxRef member, FlowPlace place))
    {
      return PlanDraftPlace.NoDraft;
    }

    return DropAt(item, member, place);
  }

  /// <inheritdoc />
  /// <remarks>On a branch's line, the step goes first in that branch.</remarks>
  protected override PlanDraftPlace DraftPlaceOnLine(PaletteItemViewModel item, MapLineViewModel line)
  {
    if (line.IsArrowBack || PlaceFirstIn(line) is not (CodeBoxRef member, FlowPlace place))
    {
      return PlanDraftPlace.NoDraft;
    }

    return DropAt(item, member, place);
  }

  /// <inheritdoc />
  /// <remarks>A flow's lines join steps, not links, so they take no comments.</remarks>
  protected override NoteTargetRef? TargetOf(MapLineViewModel line) => null;

  /// <inheritdoc />
  /// <remarks>A step is its own plan item, so Revert Change undoes just that step's change.</remarks>
  protected override PlanItemRef? PlanItemOf(MapBoxViewModel box)
  {
    return StepOf(box) is FlowStepRef step ? PlanItemRef.ForFlowStep(step.Member, step.Key) : null;
  }

  /// <inheritdoc />
  protected override void ShowContentsOf(MapBoxViewModel box) => Toggle(box);

  /// <inheritdoc />
  protected override void HideContentsOf(MapBoxViewModel box) => Toggle(box);

  /// <inheritdoc />
  protected override async Task ReloadAsync(IReadOnlyList<ItemIdChange> idChanges)
  {
    int number = NextReloadNumber();
    CodeShowOptions options = showOptions();
    List<string> collapsedKeys = collapsed.ToList();
    List<string> openedKeys = opened.ToList();
    bool showsPlatformLibraries = options.ShowsPlatformLibraries;
    CodeGrouping grouping = options.Grouping;

    MethodFlowRequest request = new MethodFlowRequest(
      Member,
      collapsedKeys,
      openedKeys,
      false,
      showsPlatformLibraries,
      Grouping: grouping);

    DrawnFlow drawn;
    try
    {
      drawn = await Activity.RunInBackground(() => Draw(OpenSystem.MethodFlowFor(request)));
    }
    catch (DomainRuleException exception)
    {
      if (!IsLatestReload(number))
      {
        return;
      }

      ReplaceBoxes(Array.Empty<MapBoxViewModel>());
      ReplaceLines(Array.Empty<MapLineViewModel>());
      GoneReason = exception.Message;
      OnPropertyChanged(nameof(GoneReason));
      return;
    }

    if (!IsLatestReload(number))
    {
      return;
    }

    // Laying out and drawing a big flow holds up the UI thread, so the bar has to show first.
    if (drawn.Spots.Count > BarAtOnceNodeCount)
    {
      await Activity.ShowBarBeforeHeavyWork();
      if (!IsLatestReload(number))
      {
        return;
      }
    }

    if (GoneReason is not null)
    {
      GoneReason = null;
      OnPropertyChanged(nameof(GoneReason));
    }

    spots = drawn.Spots;
    ReplaceBoxes(drawn.Boxes);
    ReplaceLines(drawn.Lines);
    Path = drawn.Flow.Path;
    OnPropertyChanged(nameof(EmptyHint));
  }

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    NotifyCanOpenBoxChanged();
    removeSelectedStep.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(BoxMenuItems));
  }

  /// <inheritdoc />
  /// <remarks>
  /// Only a class box opens: it goes to its type's level, as the type's box does on the other
  /// levels. Only the system's own types have a level to go to; an outside package's type says
  /// why not. A node has nothing below it to open, since its steps are shown under it.
  /// </remarks>
  protected override void OpenBox(MapBoxViewModel? box, OpenWay way)
  {
    MapBoxViewModel? opened = box ?? Selection.SingleBox;
    if (opened?.Shape != BoxShape.ClassBox || opened.Node is not CodeBoxRef type)
    {
      return;
    }

    if (type.Owner.BuildUnit is null)
    {
      _ = Dialogs.ShowError(MapText.ExternalClassBoxReason);
      return;
    }

    CodeScopeRef scope = CodeScopeRef.ForBox(type);
    MapPlace place = MapPlace.ForCode(scope);
    OpenAt(place, way, () => openCode(scope));
  }

  /// <inheritdoc />
  protected override bool CanOpenBox(MapBoxViewModel? box)
  {
    MapBoxViewModel? opened = box ?? Selection.SingleBox;
    return opened?.Shape == BoxShape.ClassBox;
  }

  // The flow's boxes and lines. Their number grows with the flow, so this runs in the background.
  private static DrawnFlow Draw(MethodFlowDto flow)
  {
    // Class boxes come first, so they're drawn behind the nodes they frame.
    List<MapBoxViewModel> boxes = flow.ClassBoxes.Select(MapBoxViewModel.ForClassBox).ToList();
    List<MapLineViewModel> lines = new List<MapLineViewModel>();
    Dictionary<string, FlowSpot> spots = new Dictionary<string, FlowSpot>(StringComparer.Ordinal);
    AddNode(flow.Root, new FlowSpot(flow.Root, null, 0), boxes, lines, spots);
    return new DrawnFlow(flow, boxes, lines, spots);
  }

  // The node's box, then each node under it, top down; a line to each node under it, labeled with
  // its branch, and an arrow back from it when it stands for a member already further up. Each
  // node's spot in the tree is kept, to place steps dropped on it.
  private static void AddNode(FlowNodeDto node, FlowSpot spot, List<MapBoxViewModel> boxes, List<MapLineViewModel> lines, Dictionary<string, FlowSpot> spots)
  {
    boxes.Add(MapBoxViewModel.ForFlowNode(node));
    spots[node.Path] = spot;
    if (node.LoopsBackTo is string earlierPath)
    {
      lines.Add(new MapLineViewModel(null, node.Path, earlierPath, string.Empty, isArrowBack: true));
    }

    for (int index = 0; index < node.Branches.Count; index++)
    {
      FlowBranchDto branch = node.Branches[index];
      foreach (FlowNodeDto child in branch.Nodes)
      {
        lines.Add(new MapLineViewModel(null, node.Path, child.Path, branch.Label ?? string.Empty));
        AddNode(child, new FlowSpot(child, node, index), boxes, lines, spots);
      }
    }
  }

  private static FlowNodeKind KindOf(PaletteItemKind kind)
  {
    return kind switch
    {
      PaletteItemKind.Decision => FlowNodeKind.Decision,
      PaletteItemKind.Loop => FlowNodeKind.Loop,
      PaletteItemKind.TryBlock => FlowNodeKind.TryBlock,
      PaletteItemKind.Exit => FlowNodeKind.Exit,
      _ => FlowNodeKind.MemberUse,
    };
  }

  // The text a step dropped from the palette starts with: a decision needs a condition.
  private static string? StartingTextOf(FlowNodeKind kind)
  {
    return kind switch
    {
      FlowNodeKind.Decision => MapText.NewDecisionCondition,
      FlowNodeKind.Exit => MapText.NewExitKeyword,
      _ => null,
    };
  }

  private PlanDraftPlace DropAt(PaletteItemViewModel item, CodeBoxRef member, FlowPlace place)
  {
    if (!CanEditFlow)
    {
      return PlanDraftPlace.NoDraft;
    }

    if (item.Kind == PaletteItemKind.MemberUse)
    {
      return PlanDraftPlace.InFlow(member, place);
    }

    FlowNodeKind kind = KindOf(item.Kind);
    FlowStepDraft draft = new FlowStepDraft(member, kind, null, StartingTextOf(kind), null, place);
    _ = Write(() => OpenSystem.AddFlowStep(draft));
    return PlanDraftPlace.NoDraft;
  }

  // Right after the node: in the same branch of its own member's flow. On the node a flow starts
  // at, first in that member's flow.
  private (CodeBoxRef Member, FlowPlace Place)? PlaceAfter(MapBoxViewModel box)
  {
    if (box.FlowPath is not string nodePath || !spots.TryGetValue(nodePath, out FlowSpot? spot))
    {
      return null;
    }

    if (spot.Node.Step is not FlowStepRef step)
    {
      return spot.Node.Box is CodeBoxRef member ? (member, new FlowPlace(null, 0, null)) : null;
    }

    (string? parent, int branch) = ParentInFlowOf(spot, step.Member);
    return (step.Member, new FlowPlace(parent, branch, step.Key));
  }

  // First in the branch the line runs down.
  private (CodeBoxRef Member, FlowPlace Place)? PlaceFirstIn(MapLineViewModel line)
  {
    if (!spots.TryGetValue(line.TargetKey, out FlowSpot? spot) || spot.Node.Step is not FlowStepRef step)
    {
      return null;
    }

    (string? parent, int branch) = ParentInFlowOf(spot, step.Member);
    return (step.Member, new FlowPlace(parent, branch, null));
  }

  // The step whose branch the node is in, in the node's own member's flow; none when the node is
  // one of the member's own steps, under the node that stands for the member.
  private static (string? Parent, int Branch) ParentInFlowOf(FlowSpot spot, CodeBoxRef member)
  {
    if (spot.Parent?.Step is FlowStepRef parent && parent.Member == member)
    {
      return (parent.Key, spot.Branch);
    }

    return (null, 0);
  }

  private FlowStepRef? StepOf(MapBoxViewModel box)
  {
    return box.FlowPath is string nodePath && spots.TryGetValue(nodePath, out FlowSpot? spot) ? spot.Node.Step : null;
  }

  private bool CanRemoveSelectedStep() => CanEditFlow && Selection.SingleBox is not null && StepOf(Selection.SingleBox) is not null;

  private async Task RemoveSelectedStep()
  {
    if (Selection.SingleBox is not null && StepOf(Selection.SingleBox) is FlowStepRef step)
    {
      await Write(() => OpenSystem.RemoveFlowStep(step));
    }
  }

  // The write runs in the background; Core refuses a step that doesn't fit, and the reason shows
  // in a message box.
  private async Task Write(Action write)
  {
    try
    {
      await Activity.WriteInBackground(write);
    }
    catch (DomainRuleException exception)
    {
      await Dialogs.ShowError(exception.Message);
    }
  }

  // Where a node sits in the flow drawn: the node holding it, and which of that node's branches.
  private sealed record FlowSpot(FlowNodeDto Node, FlowNodeDto? Parent, int Branch);

  // A flow worked out by Core, with the boxes and lines that draw it and each node's spot.
  private sealed record DrawnFlow(MethodFlowDto Flow, List<MapBoxViewModel> Boxes, List<MapLineViewModel> Lines, Dictionary<string, FlowSpot> Spots);
}
