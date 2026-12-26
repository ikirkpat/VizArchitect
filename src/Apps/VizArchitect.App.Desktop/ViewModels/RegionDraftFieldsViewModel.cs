using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The fields only a region's palette draft has: its shape, whether it's hollow, and its color.
/// </summary>
public partial class RegionDraftFieldsViewModel : ObservableObject
{
  /// <summary>
  /// The shape picked.
  /// </summary>
  [ObservableProperty]
  private RegionShapeChoice selectedShape = RegionShapeChoice.All[0];

  /// <summary>
  /// Whether the region has an empty middle.
  /// </summary>
  [ObservableProperty]
  private bool isHollow;

  /// <summary>
  /// Creates the fields, with the color suggested for a new region.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="level">The map level the region is made on.</param>
  public RegionDraftFieldsViewModel(IOpenSystem openSystem, CodeScopeRef level)
  {
    Color = new RegionColorFieldViewModel(openSystem.RegionPastels, openSystem.RegionColorFor(level));
  }

  /// <summary>
  /// The shapes offered.
  /// </summary>
  public IReadOnlyList<RegionShapeChoice> Shapes => RegionShapeChoice.All;

  /// <summary>
  /// The region's color.
  /// </summary>
  public RegionColorFieldViewModel Color { get; }
}
