using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a region's ID, name, description, shape and color, and adds it.
/// </summary>
public partial class RegionDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly CodeScopeRef level;
  private readonly MapDropSpot? spot;

  /// <summary>
  /// The shape picked.
  /// </summary>
  [ObservableProperty]
  private RegionShapeChoice selectedShape;

  /// <summary>
  /// Whether the region has an empty middle.
  /// </summary>
  [ObservableProperty]
  private bool isHollow;

  private RegionDialogViewModel(IOpenSystem openSystem, CodeScopeRef level, MapDropSpot? spot)
    : base(DialogText.AddRegionTitle, string.Empty, string.Empty, null)
  {
    this.openSystem = openSystem;
    this.level = level;
    this.spot = spot;
    selectedShape = Shapes[0];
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

  /// <summary>
  /// A dialog that adds a region.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="level">The map level the region is made on.</param>
  /// <param name="spot">Where its center goes; null leaves it to the map's layout.</param>
  public static RegionDialogViewModel ForAdd(IOpenSystem openSystem, CodeScopeRef level, MapDropSpot? spot)
  {
    return new RegionDialogViewModel(openSystem, level, spot);
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    RegionArrangementDto? arrangement = spot is null ? null : new RegionArrangementDto(X: spot.X, Y: spot.Y);
    openSystem.AddRegion(id, Name, OptionalText(Description), SelectedShape.Shape, IsHollow, Color.Color, null, null, level, arrangement);
  }
}
