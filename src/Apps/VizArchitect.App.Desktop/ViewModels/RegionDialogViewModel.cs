using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a region's ID, name, description, shape and color, and adds or edits it. It doesn't ask for a
/// sub-region's shape, since that comes from the region it divides.
/// </summary>
public partial class RegionDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly CodeScopeRef? level;
  private readonly MapDropSpot? spot;
  private readonly ItemId? dividedId;
  private readonly RegionDto? edited;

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

  private RegionDialogViewModel(IOpenSystem openSystem, CodeScopeRef level, MapDropSpot? spot, ItemId? dividedId)
    : base(dividedId is null ? DialogText.AddRegionTitle : DialogText.AddSubRegionTitle, string.Empty, string.Empty, null)
  {
    this.openSystem = openSystem;
    this.level = level;
    this.spot = spot;
    this.dividedId = dividedId;
    selectedShape = Shapes[0];
    Color = new RegionColorFieldViewModel(openSystem.RegionPastels, openSystem.RegionColorFor(level));
  }

  private RegionDialogViewModel(IOpenSystem openSystem, RegionDto edited)
    : base(DialogText.EditRegionTitle, edited.Id.Value, edited.Name, edited.Description)
  {
    this.openSystem = openSystem;
    this.edited = edited;
    selectedShape = Shapes.FirstOrDefault(choice => choice.Shape == edited.Shape) ?? Shapes[0];
    isHollow = edited.IsHollow;
    Color = new RegionColorFieldViewModel(openSystem.RegionPastels, edited.Color);
  }

  /// <summary>
  /// Whether it asks for a shape, and whether the region is hollow.
  /// </summary>
  public bool AsksForShape => dividedId is null && edited?.IsSubRegion != true;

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
  /// <param name="spot">Where its center goes, and the region it's nested in or in the middle of, if any; null leaves it to the map's layout.</param>
  public static RegionDialogViewModel ForAdd(IOpenSystem openSystem, CodeScopeRef level, MapDropSpot? spot)
  {
    return new RegionDialogViewModel(openSystem, level, spot, null);
  }

  /// <summary>
  /// A dialog that adds a sub-region.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="level">The map level it's made on.</param>
  /// <param name="dividedId">The ID of the region it divides.</param>
  public static RegionDialogViewModel ForAddSubRegion(IOpenSystem openSystem, CodeScopeRef level, ItemId dividedId)
  {
    return new RegionDialogViewModel(openSystem, level, null, dividedId);
  }

  /// <summary>
  /// A dialog that edits a region, filled in with its details.
  /// </summary>
  public static RegionDialogViewModel ForEdit(IOpenSystem openSystem, RegionDto region) => new RegionDialogViewModel(openSystem, region);

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    if (edited is not null)
    {
      RegionShape? shape = AsksForShape ? SelectedShape.Shape : null;
      openSystem.EditRegion(edited.Id, id, Name, OptionalText(Description), shape, IsHollow, Color.Color);
      return;
    }

    CodeScopeRef addLevel = level!.Value;
    if (dividedId is not null)
    {
      openSystem.AddSubRegion(id, Name, OptionalText(Description), Color.Color, dividedId, addLevel);
      return;
    }

    NewRegion region = new NewRegion(id, Name, OptionalText(Description), SelectedShape.Shape, IsHollow, Color.Color);
    region.AddTo(openSystem, addLevel, spot);
  }
}
