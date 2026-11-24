using Avalonia.Controls;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The map of the open system at the System level, with its status bar.
/// </summary>
public partial class SystemMapView : UserControl
{
  /// <summary>The name of the status bar's text.</summary>
  public const string StatusTextName = "StatusText";

  /// <summary>The name of the Edit system button.</summary>
  public const string EditSystemDetailsButtonName = "EditSystemDetailsButton";

  /// <summary>The name of the status bar's code location text.</summary>
  public const string CodeLocationTextName = "CodeLocationText";

  /// <summary>The name of the Code location button.</summary>
  public const string SetCodeLocationButtonName = "SetCodeLocationButton";

  /// <summary>The name of the Add component button.</summary>
  public const string AddComponentButtonName = "AddComponentButton";

  /// <summary>The name of the Remove component button.</summary>
  public const string RemoveComponentButtonName = "RemoveComponentButton";

  /// <summary>The name of the canvas that draws the boxes.</summary>
  public const string CanvasName = "Canvas";

  /// <summary>
  /// Creates the view. Its data context is a <c>SystemMapViewModel</c>.
  /// </summary>
  public SystemMapView()
  {
    InitializeComponent();
  }
}
