using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A region to pick in Move to Region….
/// </summary>
/// <param name="Id">The region's ID.</param>
/// <param name="Name">The region's name.</param>
/// <param name="RefusedReason">Why the items can't go in it; null when they can.</param>
public sealed record RegionChoice(ItemId Id, string Name, string? RefusedReason);
