namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A palette entry dropped on the map.
/// </summary>
/// <param name="Item">The entry dropped.</param>
/// <param name="Spot">Where it was dropped, in map coordinates.</param>
/// <param name="Into">The box it was dropped on, or null for empty space.</param>
public sealed record PaletteDrop(PaletteItemViewModel Item, MapDropSpot Spot, MapBoxViewModel? Into);
