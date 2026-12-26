using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// An opened region: everything placed in it, whichever level it's usually on, and the regions nested in
/// it. It reads and opens boxes as a code level does, and gives each kind of node the menu its own level
/// gives it.
/// </summary>
public sealed class RegionLevelViewModel : CodeLevelViewModel
{
  private NodeMenus? nodeMenus;

  /// <summary>
  /// Creates the level of the region with the given ID.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="regionId">The region shown.</param>
  /// <param name="dialogs">Asks the user things.</param>
  /// <param name="openCode">Shows the inside of a box: a code level, or a component's.</param>
  /// <param name="generateCode">Generates build units' code, showing the map as busy.</param>
  /// <param name="showOptions">What the View menu says to show: platform libraries, external packages.</param>
  /// <param name="openInEditor">Opens a box's code in the code editor, or shows why it can't be opened.</param>
  /// <param name="activity">Runs the level's slow work, with the map busy meanwhile.</param>
  /// <param name="openFlow">Shows a member's method flow.</param>
  /// <param name="moveMenu">Cuts and pastes code items for a move, shared with the map.</param>
  public RegionLevelViewModel(
    IOpenSystem openSystem,
    ItemId regionId,
    IDialogService dialogs,
    Action<CodeScopeRef> openCode,
    Func<IReadOnlyList<BuildUnitRef>, Task> generateCode,
    Func<CodeShowOptions> showOptions,
    Func<CodeSpotDto, Task> openInEditor,
    MapActivity activity,
    Action<CodeBoxRef> openFlow,
    CodeMoveMenu moveMenu)
    : base(openSystem, ScopeOf(regionId), dialogs, openCode, generateCode, showOptions, openInEditor, activity, openFlow, moveMenu)
  {
  }

  /// <summary>
  /// The ID of the region shown.
  /// </summary>
  public ItemId RegionId => Scope.Box!.Value.Owner.RegionId!;

  /// <inheritdoc />
  public override string EmptyHint => MapText.EmptyRegionHint;

  /// <inheritdoc />
  /// <remarks>Right below the system, or below the regions around it.</remarks>
  public override int Depth => base.Depth - 1;

  // Made on first use, since the level reads its boxes while it's being made.
  private NodeMenus Menus => nodeMenus ??= new NodeMenus(OpenSystem, Dialogs, Activity, SelectedNode, SelectedNode, CanEdit, CanRemoveNow, GenerateAll);

  /// <summary>
  /// Keeps showing the region after its ID changed to <paramref name="newId"/>.
  /// </summary>
  public void FollowIdChange(ItemId newId)
  {
    Scope = ScopeOf(newId);
    ReloadWhenShown();
  }

  /// <inheritdoc />
  protected override IReadOnlyList<MapMenuItemViewModel> LevelBoxMenuItems
  {
    get
    {
      if (SelectedNode() is not CodeOwnerRef node)
      {
        return base.LevelBoxMenuItems;
      }

      if (node.ComponentId is not null)
      {
        return OpenMenuItems()
          .Concat(Menus.ComponentEditItems())
          .Append(HideMenuItem())
          .Concat(ConnectionMenuItems())
          .Append(Menus.ComponentRemoveItem())
          .ToList();
      }

      if (node.ExternalSystemId is not null)
      {
        return Menus.ExternalSystemEditItems()
          .Append(HideMenuItem())
          .Concat(ConnectionMenuItems())
          .Append(Menus.ExternalSystemRemoveItem())
          .ToList();
      }

      return node.BuildUnit is null ? base.LevelBoxMenuItems : BuildUnitMenuItems();
    }
  }

  /// <inheritdoc />
  /// <remarks>Remove, for a link made by hand between two nodes here.</remarks>
  protected override IReadOnlyList<MapMenuItemViewModel> LevelLineMenuItems
  {
    get
    {
      if (Selection.SingleLine?.Link is null)
      {
        return base.LevelLineMenuItems;
      }

      return base.LevelLineMenuItems.Prepend(new MapMenuItemViewModel(MapText.RemoveIntegration, RemoveIntegrationCommand)).ToList();
    }
  }

  /// <inheritdoc />
  protected override IAsyncRelayCommand RemoveOneCommand
  {
    get
    {
      if (Selection.SingleLine?.Link is not null)
      {
        return RemoveIntegrationCommand;
      }

      return SelectedNode() switch
      {
        { ComponentId: not null } => Menus.RemoveComponentCommand,
        { BuildUnit: not null } => Menus.RemoveBuildUnitCommand,
        { ExternalSystemId: not null } => Menus.RemoveExternalSystemCommand,
        _ => base.RemoveOneCommand,
      };
    }
  }

  /// <inheritdoc />
  /// <remarks>Components, build units and external systems too.</remarks>
  protected override PlanItemRef? RemoveRefOf(MapBoxViewModel box)
  {
    bool isItem = box.Node is { Key: null } node && (node.Owner.ComponentId ?? node.Owner.BuildUnit?.Id ?? node.Owner.ExternalSystemId) is not null;
    return isItem ? PlanItemRefs.OfCodeBox(box.Node!.Value, null) : base.RemoveRefOf(box);
  }

  /// <inheritdoc />
  /// <remarks>A component opens as its own level, though it doesn't expand here.</remarks>
  protected override bool HasLevel(MapBoxViewModel box) => box.Node?.Owner.ComponentId is not null || base.HasLevel(box);

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    Menus.NotifyCanExecuteChanged();
    base.OnSelectionChanged();
  }

  private static CodeScopeRef ScopeOf(ItemId regionId) => MapPlace.ForRegion(regionId).Scope!.Value;

  // The one selected box's item when it isn't a code item.
  private CodeOwnerRef? SelectedNode() => Selection.SingleBox?.Node is { Key: null } node ? node.Owner : null;

  private bool CanRemoveNow() => CanEdit() && Linking is null;

  private async Task GenerateAll(IReadOnlyList<BuildUnitRef> buildUnits)
  {
    foreach (BuildUnitRef buildUnit in buildUnits)
    {
      await GenerateBuildUnit(buildUnit);
    }
  }

  private IReadOnlyList<MapMenuItemViewModel> BuildUnitMenuItems()
  {
    List<MapMenuItemViewModel> items = OpenMenuItems().Concat(Menus.BuildUnitEditItems()).ToList();
    items.Add(ExpandOrCollapseMenuItem());
    items.AddRange(DiffMenuItems());
    items.AddRange(OpenInEditorMenuItems());
    items.Add(HideMenuItem());
    items.AddRange(HideEverythingElseMenuItems());
    items.AddRange(ConnectionMenuItems());
    items.AddRange(MoveToComponentMenuItems());
    items.Add(Menus.BuildUnitRemoveItem());
    return items;
  }

  private IEnumerable<MapMenuItemViewModel> OpenMenuItems()
  {
    return new[] { OpenMenuItem(), OpenInNewTabMenuItem(), SplitToNewWindowMenuItem() };
  }

  private IEnumerable<MapMenuItemViewModel> ConnectionMenuItems()
  {
    return new[] { ShowConnectionsToMenuItem(), ShowConnectionsFromMenuItem() };
  }
}
