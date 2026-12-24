using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Media;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// A region's color: pastels to pick from, a color ring, and a slider for how bright the color is.
/// Its data context is a <see cref="RegionColorFieldViewModel"/>.
/// </summary>
public partial class RegionColorField : UserControl
{
  private RegionColorFieldViewModel? field;

  /// <summary>
  /// Creates the field.
  /// </summary>
  public RegionColorField()
  {
    InitializeComponent();
  }

  /// <inheritdoc />
  protected override void OnDataContextChanged(EventArgs args)
  {
    base.OnDataContextChanged(args);

    if (field is not null)
    {
      field.PropertyChanged -= OnFieldChanged;
    }

    // Read before the ring has a color of its own to give back.
    field = DataContext as RegionColorFieldViewModel;
    if (field is not null)
    {
      field.PropertyChanged += OnFieldChanged;
      ShowInRing(field.Color);
    }
  }

  private void OnFieldChanged(object? sender, PropertyChangedEventArgs args)
  {
    if (field is not null)
    {
      ShowInRing(field.Color);
    }
  }

  private void OnColorChanged(object? sender, ColorChangedEventArgs args)
  {
    if (field is not null)
    {
      field.Color = ToRegionColor(args.NewColor);
    }
  }

  // The ring is left alone when it already shows this color. Setting it again would lose the hue
  // while the color is black or gray, since those have none.
  private void ShowInRing(RegionColor color)
  {
    if (ToRegionColor(Ring.Color) != color)
    {
      Ring.Color = Color.Parse(color.Value);
    }
  }

  private static RegionColor ToRegionColor(Color color) => RegionColor.Parse($"#{color.R:X2}{color.G:X2}{color.B:X2}");
}
