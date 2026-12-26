using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The region items of a level's menus: Add Region on the map's empty space, or in a region; the items
/// that divide, edit and remove a region; and Move to Region… and Remove from Region for what's selected.
/// </summary>
public sealed class RegionMenu
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;
  private readonly MapActivity activity;
  private readonly Func<CodeScopeRef?> level;
  private readonly Func<MapDropSpot?> spot;
  private readonly Func<IReadOnlyList<CodeBoxRef>?> selected;
  private readonly Func<int> subRegionsShown;
  private readonly RegionMoves moves;
  private readonly IReadOnlyList<MapMenuItemViewModel> freeItems;
  private readonly IReadOnlyList<MapMenuItemViewModel> placedItems;
  private readonly MapMenuItemViewModel addItem;
  private readonly MapMenuItemViewModel addSubRegionItem;
  private readonly MapMenuItemViewModel makeSubRegionItem;
  private readonly MapMenuItemViewModel shareEquallyItem;
  private readonly IReadOnlyList<MapMenuItemViewModel> detailItems;

  /// <summary>
  /// Creates the menu part.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="dialogs">Shows the region dialogs.</param>
  /// <param name="activity">The map's activity: the dialogs write in the background through it.</param>
  /// <param name="level">The map level shown, or null when it can't hold regions.</param>
  /// <param name="spot">Where the menu was opened, or null when that isn't known.</param>
  /// <param name="selected">The boxes of the selected items, or null when one can't be in a region.</param>
  /// <param name="subRegionsShown">How many sub-regions the level shows in the selected region.</param>
  /// <param name="canEdit">Whether the level can make changes now.</param>
  public RegionMenu(
    IOpenSystem openSystem,
    IDialogService dialogs,
    MapActivity activity,
    Func<CodeScopeRef?> level,
    Func<MapDropSpot?> spot,
    Func<IReadOnlyList<CodeBoxRef>?> selected,
    Func<int> subRegionsShown,
    Func<bool> canEdit)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    this.activity = activity;
    this.level = level;
    this.spot = spot;
    this.selected = selected;
    this.subRegionsShown = subRegionsShown;
    moves = new RegionMoves(openSystem, dialogs, activity);
    AddRegionCommand = new AsyncRelayCommand(AddRegion, canEdit);
    AddSubRegionCommand = new AsyncRelayCommand(AddSubRegion, canEdit);
    MakeSubRegionCommand = new AsyncRelayCommand(MakeSubRegion, canEdit);
    ShareEquallyCommand = new AsyncRelayCommand(ShareEqually, canEdit);
    EditCommand = new AsyncRelayCommand(Edit, canEdit);
    RenameCommand = new AsyncRelayCommand(Rename, canEdit);
    ColorCommand = new AsyncRelayCommand(ChangeColor, canEdit);
    RemoveCommand = new AsyncRelayCommand(Remove, canEdit);
    MoveToRegionCommand = new AsyncRelayCommand(MoveToRegion, canEdit);
    RemoveFromRegionCommand = new AsyncRelayCommand(RemoveFromRegion, canEdit);

    // Made once and kept, so a menu isn't rebuilt after every change.
    addItem = new MapMenuItemViewModel(MapText.AddRegion, AddRegionCommand);
    addSubRegionItem = new MapMenuItemViewModel(MapText.AddSubRegion, AddSubRegionCommand);
    makeSubRegionItem = new MapMenuItemViewModel(MapText.MakeSubRegion, MakeSubRegionCommand);
    shareEquallyItem = new MapMenuItemViewModel(MapText.ShareEqually, ShareEquallyCommand);
    MapMenuItemViewModel move = new MapMenuItemViewModel(MapText.MoveToRegion, MoveToRegionCommand);
    MapMenuItemViewModel remove = new MapMenuItemViewModel(MapText.RemoveFromRegion, RemoveFromRegionCommand);
    freeItems = new[] { move };
    placedItems = new[] { move, remove };
    detailItems = new[]
    {
      new MapMenuItemViewModel(MapText.EditRegion, EditCommand),
      new MapMenuItemViewModel(MapText.RenameRegion, RenameCommand),
      new MapMenuItemViewModel(MapText.RegionColor, ColorCommand),
      new MapMenuItemViewModel(MapText.RemoveRegion, RemoveCommand),
    };
  }

  /// <summary>
  /// Asks for a region's details, and adds it where the menu was opened: on the map, or nested in
  /// the region there.
  /// </summary>
  public IAsyncRelayCommand AddRegionCommand { get; }

  /// <summary>
  /// Asks for a sub-region's details, and adds it to the selected region.
  /// </summary>
  public IAsyncRelayCommand AddSubRegionCommand { get; }

  /// <summary>
  /// Fits the selected region to the one it's in.
  /// </summary>
  public IAsyncRelayCommand MakeSubRegionCommand { get; }

  /// <summary>
  /// Divides the selected region equally between the sub-regions the level shows.
  /// </summary>
  public IAsyncRelayCommand ShareEquallyCommand { get; }

  /// <summary>
  /// Asks for the selected region's details, and changes them.
  /// </summary>
  public IAsyncRelayCommand EditCommand { get; }

  /// <summary>
  /// Asks for the selected region's new ID and name.
  /// </summary>
  public IAsyncRelayCommand RenameCommand { get; }

  /// <summary>
  /// Asks for the selected region's new color.
  /// </summary>
  public IAsyncRelayCommand ColorCommand { get; }

  /// <summary>
  /// Removes the selected region. The nodes in it stay in the system. It asks first when regions are nested in it.
  /// </summary>
  public IAsyncRelayCommand RemoveCommand { get; }

  /// <summary>
  /// Asks for a region, and moves what's selected into it.
  /// </summary>
  public IAsyncRelayCommand MoveToRegionCommand { get; }

  /// <summary>
  /// Takes what's selected out of its regions.
  /// </summary>
  public IAsyncRelayCommand RemoveFromRegionCommand { get; }

  /// <summary>
  /// Add Region, for the menu of empty space, or nothing on a level that can't hold regions. Off
  /// while the level can't make changes.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> MapItems()
  {
    if (level() is null)
    {
      return Array.Empty<MapMenuItemViewModel>();
    }

    return new[] { new MapMenuItemViewModel(MapText.AddRegion, AddRegionCommand) };
  }

  /// <summary>
  /// The menu of a region: Add Region, which nests the new one in it, Add Sub-region…, Make Sub-region
  /// when it's nested freely, Share Equally when the level shows at least two of its sub-regions, Move to
  /// Region…, Remove from Region when it's in one, and Edit…, Rename…, Color… and Remove. Nothing on a level
  /// that can't hold regions.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> RegionItems()
  {
    if (level() is null)
    {
      return Array.Empty<MapMenuItemViewModel>();
    }

    List<MapMenuItemViewModel> items = new List<MapMenuItemViewModel> { addItem, addSubRegionItem };
    if (SelectedRegion() is { ParentId: not null, IsSubRegion: false })
    {
      items.Add(makeSubRegionItem);
    }

    if (subRegionsShown() > 1)
    {
      items.Add(shareEquallyItem);
    }

    items.AddRange(IsAnyPlaced(selected()) ? placedItems : freeItems);
    items.AddRange(detailItems);
    return items;
  }

  /// <summary>
  /// Move to Region… for what's selected, and Remove from Region when any of it is in one. Nothing for
  /// the open system or anything else that can't be in a region, or on a level that can't hold regions.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> NodeItems()
  {
    IReadOnlyList<CodeBoxRef>? items = selected();
    if (level() is null || items is null || items.Count == 0 || items.Any(item => item.Owner.SystemId is not null))
    {
      return Array.Empty<MapMenuItemViewModel>();
    }

    return IsAnyPlaced(items) ? placedItems : freeItems;
  }

  /// <summary>
  /// Tells the menus to ask again whether their items are on.
  /// </summary>
  public void NotifyCanExecuteChanged()
  {
    AddRegionCommand.NotifyCanExecuteChanged();
    AddSubRegionCommand.NotifyCanExecuteChanged();
    MakeSubRegionCommand.NotifyCanExecuteChanged();
    ShareEquallyCommand.NotifyCanExecuteChanged();
    EditCommand.NotifyCanExecuteChanged();
    RenameCommand.NotifyCanExecuteChanged();
    ColorCommand.NotifyCanExecuteChanged();
    RemoveCommand.NotifyCanExecuteChanged();
    MoveToRegionCommand.NotifyCanExecuteChanged();
    RemoveFromRegionCommand.NotifyCanExecuteChanged();
  }

  // Placed itself: something shown inside a placed node isn't.
  private bool IsAnyPlaced(IReadOnlyList<CodeBoxRef>? items)
  {
    if (items is null)
    {
      return false;
    }

    IReadOnlyList<RegionDto> regions = openSystem.Current.Regions;
    return regions.Any(region => region.Placements.Any(placement => items.Contains(placement.Node)))
      || regions.Any(region => IsNested(region) && items.Any(item => item.Owner.RegionId == region.Id));
  }

  // The one region selected, or null when something else, or more, is.
  private RegionDto? SelectedRegion()
  {
    ItemId? id = selected() is { Count: 1 } items ? items[0].Owner.RegionId : null;
    return openSystem.Current.Regions.FirstOrDefault(region => region.Id == id);
  }

  private static bool IsNested(RegionDto region) => region.ParentId is not null || region.SurroundedById is not null;

  private async Task MoveToRegion()
  {
    if (level() is not CodeScopeRef shownLevel || selected() is not IReadOnlyList<CodeBoxRef> items)
    {
      return;
    }

    MoveToRegionDialogViewModel dialog = new MoveToRegionDialogViewModel(openSystem, items);
    bool isPicked = await dialogs.ShowDialog(dialog);
    if (isPicked && dialog.SelectedChoice is RegionChoice picked)
    {
      await moves.Move(items, picked.Id, shownLevel, Array.Empty<RegionPlaceDto>());
    }
  }

  private async Task RemoveFromRegion()
  {
    if (level() is CodeScopeRef shownLevel && selected() is IReadOnlyList<CodeBoxRef> items)
    {
      await moves.Move(items, null, shownLevel, Array.Empty<RegionPlaceDto>());
    }
  }

  private async Task AddRegion()
  {
    if (level() is not CodeScopeRef shownLevel)
    {
      return;
    }

    RegionDialogViewModel dialog = RegionDialogViewModel.ForAdd(openSystem, shownLevel, spot());
    await Show(dialog);
  }

  private async Task AddSubRegion()
  {
    if (level() is not CodeScopeRef shownLevel || SelectedRegion() is not RegionDto region)
    {
      return;
    }

    RegionDialogViewModel dialog = RegionDialogViewModel.ForAddSubRegion(openSystem, shownLevel, region.Id);
    await Show(dialog);
  }

  private async Task MakeSubRegion()
  {
    if (SelectedRegion() is RegionDto region)
    {
      await moves.Write(() => openSystem.MakeSubRegion(region.Id));
    }
  }

  private async Task ShareEqually()
  {
    if (level() is CodeScopeRef shownLevel && SelectedRegion() is RegionDto region)
    {
      await moves.Write(() => openSystem.ShareRegionEqually(region.Id, shownLevel, null));
    }
  }

  private async Task Edit()
  {
    if (SelectedRegion() is RegionDto region)
    {
      await Show(RegionDialogViewModel.ForEdit(openSystem, region));
    }
  }

  private async Task Rename()
  {
    if (SelectedRegion() is RegionDto region)
    {
      await Show(new RenameRegionDialogViewModel(openSystem, region));
    }
  }

  private async Task ChangeColor()
  {
    if (SelectedRegion() is RegionDto region)
    {
      await Show(new RegionColorDialogViewModel(openSystem, region));
    }
  }

  private async Task Show(RuleCheckedDialogViewModel dialog)
  {
    dialog.Activity = activity;
    await dialogs.ShowDialog(dialog);
  }

  private async Task Remove()
  {
    if (SelectedRegion() is RegionDto region)
    {
      await moves.Remove(new[] { region.Id }, () => openSystem.RemoveRegion(region.Id));
    }
  }
}
