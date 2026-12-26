using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a region's new color. Everything else about it stays as it is.
/// </summary>
public class RegionColorDialogViewModel : RuleCheckedDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly ItemId id;

  /// <summary>
  /// Creates the dialog for a region, with its color picked.
  /// </summary>
  public RegionColorDialogViewModel(IOpenSystem openSystem, RegionDto region)
  {
    this.openSystem = openSystem;
    id = region.Id;
    Color = new RegionColorFieldViewModel(openSystem.RegionPastels, region.Color);
  }

  /// <summary>
  /// The region's color.
  /// </summary>
  public RegionColorFieldViewModel Color { get; }

  /// <inheritdoc />
  protected override void Accept() => openSystem.SetRegionColor(id, Color.Color);
}
