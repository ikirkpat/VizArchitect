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
/// line per step down a branch, and a frame per run of a type's members.
/// </summary>
public sealed class MethodFlowLevelViewModel : MapLevelViewModel
{
  private const int DepthOfComponentLevel = 2;

  // Commands for what a method flow's boxes can't do, which never run.
  private static readonly IRelayCommand<MapBoxViewModel?> NoOpen = new RelayCommand<MapBoxViewModel?>(box => { }, box => false);
  private static readonly IAsyncRelayCommand NoRemove = new AsyncRelayCommand(() => Task.CompletedTask, () => false);

  private readonly Func<CodeShowOptions> showOptions;
  private readonly HashSet<string> collapsed = new HashSet<string>(StringComparer.Ordinal);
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
  public MethodFlowLevelViewModel(
    IOpenSystem openSystem,
    CodeBoxRef member,
    IDialogService dialogs,
    Func<CodeShowOptions> showOptions,
    Func<CodeSpotDto, Task> openInEditor,
    MapActivity activity)
    : base(openSystem, dialogs, activity, openInEditor)
  {
    Member = member;
    this.showOptions = showOptions;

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

  /// <inheritdoc />
  public override IReadOnlyList<MapMenuItemViewModel> MapMenuItems { get; } = Array.Empty<MapMenuItemViewModel>();

  /// <inheritdoc />
  /// <remarks>Expand or Collapse on a node with steps under it, then Open in Editor.</remarks>
  protected override IReadOnlyList<MapMenuItemViewModel> LevelBoxMenuItems
  {
    get
    {
      List<MapMenuItemViewModel> items = new List<MapMenuItemViewModel>();
      if (SelectedBox?.HasToggle == true)
      {
        items.Add(ExpandOrCollapseMenuItem());
      }

      items.AddRange(OpenInEditorMenuItems());
      return items;
    }
  }

  /// <inheritdoc />
  public override string EmptyHint => MapText.NoMethodFlowHint;

  /// <inheritdoc />
  public override int Depth => DepthOfComponentLevel + Math.Max(Path.Count, 1);

  /// <inheritdoc />
  /// <remarks>A node has nothing below it to open: its steps are already shown under it.</remarks>
  public override IRelayCommand<MapBoxViewModel?> OpenBoxCommand => NoOpen;

  /// <inheritdoc />
  /// <remarks>Nothing on a method flow is removed from the map itself.</remarks>
  public override IAsyncRelayCommand RemoveSelectedCommand => NoRemove;

  /// <summary>
  /// What the selected box's copies share, or null with nothing selected: every box with this copy
  /// key is highlighted.
  /// </summary>
  public string? HighlightedCopyKey => SelectedBox?.CopyKey;

  /// <inheritdoc />
  /// <remarks>Every copy of the selected node or class box is, the selected one among them.</remarks>
  public override bool IsHighlighted(MapBoxViewModel box)
  {
    return HighlightedCopyKey is not null && box.CopyKey == HighlightedCopyKey;
  }

  /// <summary>
  /// Hides the steps under the node at this path, or shows them again when they're hidden. The
  /// collapsed nodes are kept while the system is open.
  /// </summary>
  public void Toggle(string path)
  {
    if (!collapsed.Remove(path))
    {
      collapsed.Add(path);
    }

    RequestReload();
  }

  /// <inheritdoc />
  protected override void ShowContentsOf(MapBoxViewModel box) => Toggle(box.FlowPath!);

  /// <inheritdoc />
  protected override void HideContentsOf(MapBoxViewModel box) => Toggle(box.FlowPath!);

  /// <inheritdoc />
  protected override async Task ReloadAsync(IReadOnlyList<ItemIdChange> idChanges)
  {
    int number = NextReloadNumber();
    MethodFlowRequest request = new MethodFlowRequest(Member, collapsed.ToList(), showOptions().ShowsPlatformLibraries);
    MethodFlowDto flow;
    try
    {
      flow = await Activity.RunInBackground(() => OpenSystem.MethodFlowFor(request));
    }
    catch (DomainRuleException exception)
    {
      if (!IsLatestReload(number))
      {
        return;
      }

      ReplaceBoxes(Array.Empty<MapBoxViewModel>());
      ReplaceLines(Array.Empty<MapLineViewModel>());
      await Dialogs.ShowError(exception.Message);
      return;
    }

    if (!IsLatestReload(number))
    {
      return;
    }

    // Class boxes come first, so they're drawn behind the nodes they frame.
    List<MapBoxViewModel> boxes = flow.ClassBoxes.Select(MapBoxViewModel.ForClassBox).ToList();
    List<MapLineViewModel> lines = new List<MapLineViewModel>();
    AddNode(flow.Root, boxes, lines);
    ReplaceBoxes(boxes);
    ReplaceLines(lines);
    Path = flow.Path;
    OnPropertyChanged(nameof(EmptyHint));
  }

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    OnPropertyChanged(nameof(BoxMenuItems));
  }

  // The node's box, then each node under it, top down; a line to each node under it, labeled with
  // its branch, and an arrow back from it when it stands for a member already further up.
  private static void AddNode(FlowNodeDto node, List<MapBoxViewModel> boxes, List<MapLineViewModel> lines)
  {
    boxes.Add(MapBoxViewModel.ForFlowNode(node));
    if (node.LoopsBackTo is string earlierPath)
    {
      lines.Add(new MapLineViewModel(null, node.Path, earlierPath, string.Empty, isArrowBack: true));
    }

    foreach (FlowBranchDto branch in node.Branches)
    {
      foreach (FlowNodeDto child in branch.Nodes)
      {
        lines.Add(new MapLineViewModel(null, node.Path, child.Path, branch.Label ?? string.Empty));
        AddNode(child, boxes, lines);
      }
    }
  }
}
