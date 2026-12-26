using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Where on the map something was dropped from the palette, or a menu was opened. In map
/// coordinates, or, inside a region, measured from its center along its own turned directions.
/// </summary>
/// <param name="X">How far right.</param>
/// <param name="Y">How far down.</param>
/// <param name="RegionId">The region it's in and measured from; null for none.</param>
/// <param name="SurroundedById">The hollow region whose empty middle it's in; null for none.</param>
public sealed record MapDropSpot(double X, double Y, ItemId? RegionId = null, ItemId? SurroundedById = null);
