using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A region's color field: pastels to pick from, and any other color. Used by the dialogs that set
/// a region's color.
/// </summary>
public partial class RegionColorFieldViewModel : ObservableObject
{
  /// <summary>
  /// The color picked.
  /// </summary>
  [ObservableProperty]
  private RegionColor color;

  /// <summary>
  /// Creates the field.
  /// </summary>
  /// <param name="pastels">The pastels to offer.</param>
  /// <param name="color">The color picked at first.</param>
  public RegionColorFieldViewModel(IReadOnlyList<RegionColor> pastels, RegionColor color)
  {
    Pastels = pastels;
    this.color = color;
  }

  /// <summary>
  /// The pastels offered, in order.
  /// </summary>
  public IReadOnlyList<RegionColor> Pastels { get; }

  [RelayCommand]
  private void Pick(RegionColor pastel)
  {
    Color = pastel;
  }
}
