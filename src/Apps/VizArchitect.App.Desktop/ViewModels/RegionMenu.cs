using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The region items of a level's menus: Add Region on the map's empty space.
/// </summary>
public sealed class RegionMenu
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;
  private readonly MapActivity activity;
  private readonly Func<CodeScopeRef?> level;
  private readonly Func<MapDropSpot?> spot;

  /// <summary>
  /// Creates the menu part.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="dialogs">Shows the region dialogs.</param>
  /// <param name="activity">The map's activity: the dialogs write in the background through it.</param>
  /// <param name="level">The map level shown, or null when it can't hold regions.</param>
  /// <param name="spot">Where the menu was opened, or null when that isn't known.</param>
  /// <param name="canEdit">Whether the level can make changes now.</param>
  public RegionMenu(
    IOpenSystem openSystem,
    IDialogService dialogs,
    MapActivity activity,
    Func<CodeScopeRef?> level,
    Func<MapDropSpot?> spot,
    Func<bool> canEdit)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    this.activity = activity;
    this.level = level;
    this.spot = spot;
    AddRegionCommand = new AsyncRelayCommand(AddRegion, canEdit);
  }

  /// <summary>
  /// Asks for a region's details, and adds it where the menu was opened.
  /// </summary>
  public IAsyncRelayCommand AddRegionCommand { get; }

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

  private async Task AddRegion()
  {
    if (level() is not CodeScopeRef shownLevel)
    {
      return;
    }

    RegionDialogViewModel dialog = RegionDialogViewModel.ForAdd(openSystem, shownLevel, spot());
    dialog.Activity = activity;
    await dialogs.ShowDialog(dialog);
  }
}
