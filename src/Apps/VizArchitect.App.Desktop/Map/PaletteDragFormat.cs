using Avalonia.Input;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// How a palette entry travels from the palette to the map while it's dragged. It never leaves the
/// app.
/// </summary>
public static class PaletteDragFormat
{
  /// <summary>The drag data's format: the palette entry itself.</summary>
  public static readonly DataFormat<PaletteItemViewModel> Item = DataFormat.CreateInProcessFormat<PaletteItemViewModel>("vizarchitect-palette-item");
}
