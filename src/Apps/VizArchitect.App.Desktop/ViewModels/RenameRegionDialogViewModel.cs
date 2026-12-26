using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a region's new ID and name. Everything else about it stays as it is.
/// </summary>
public class RenameRegionDialogViewModel : RenameDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly RegionDto region;

  /// <summary>
  /// Creates the dialog for a region, filled in with its ID and name.
  /// </summary>
  public RenameRegionDialogViewModel(IOpenSystem openSystem, RegionDto region)
    : base(DialogText.RenameRegionTitle, region.Id.Value, region.Name)
  {
    this.openSystem = openSystem;
    this.region = region;
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    openSystem.EditRegion(region.Id, id, Name, region.Description, region.Shape, region.IsHollow, region.Color);
  }
}
