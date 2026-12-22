using Avalonia.Controls;
using Avalonia.Input;
using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The map of the open system at the level shown, with its status bar.
/// </summary>
public partial class SystemMapView : UserControl
{
  /// <summary>The name of the status bar's text.</summary>
  public const string StatusTextName = "StatusText";

  /// <summary>The name of the status bar's code location text.</summary>
  public const string CodeLocationTextName = "CodeLocationText";

  /// <summary>The name of the layer over the map holding the open comment threads.</summary>
  public const string CommentLayerName = "CommentLayer";

  /// <summary>The name of the menu a right-click on empty map space opens.</summary>
  public const string MapMenuName = "MapMenu";

  /// <summary>The name of the menu a right-click on a box opens.</summary>
  public const string BoxMenuName = "BoxMenu";

  /// <summary>The name of the menu a right-click on a link's line opens.</summary>
  public const string LineMenuName = "LineMenu";

  /// <summary>The name of the Back split button: its main part goes back, its arrow lists past places.</summary>
  public const string BackButtonName = "BackButton";

  /// <summary>The name of the Forward button beside Back.</summary>
  public const string ForwardButtonName = "ForwardButton";

  /// <summary>The name of the breadcrumbs above the map.</summary>
  public const string BreadcrumbsName = "Breadcrumbs";

  /// <summary>The name of the hint shown over an empty map level.</summary>
  public const string EmptyHintName = "EmptyHint";

  /// <summary>The name of the canvas that draws the boxes.</summary>
  public const string CanvasName = "Canvas";

  /// <summary>The name of the palette, shown while a plan is open.</summary>
  public const string PaletteName = "Palette";

  /// <summary>The name of the details panel, for a palette draft or the item selected in a plan.</summary>
  public const string DetailsName = "Details";

  /// <summary>The name of the plan's change list.</summary>
  public const string PlanChangesName = "PlanChanges";

  /// <summary>The name of the bar shown while this machine has no code artifacts for the system.</summary>
  public const string NoCodeArtifactsBarName = "NoCodeArtifactsBar";

  /// <summary>The name of the no code artifacts bar's text.</summary>
  public const string NoCodeArtifactsTextName = "NoCodeArtifactsText";

  /// <summary>The name of the no code artifacts bar's Refresh All Code button.</summary>
  public const string NoCodeArtifactsRefreshButtonName = "NoCodeArtifactsRefreshButton";

  /// <summary>The name of the warning bar shown while a mismatched line is selected.</summary>
  public const string MismatchBarName = "MismatchBar";

  /// <summary>The name of the mismatch warning's text.</summary>
  public const string MismatchTextName = "MismatchText";

  /// <summary>The name of the mismatch warning's Refresh button.</summary>
  public const string MismatchRefreshButtonName = "MismatchRefreshButton";

  /// <summary>The name of the thin bar across the top of the map while a map action runs.</summary>
  public const string LoadingBarName = "LoadingBar";

  /// <summary>The name of the overlay shown over the map while code is generating.</summary>
  public const string BusyOverlayName = "BusyOverlay";

  /// <summary>The name of the busy overlay's line saying how many of the run's build units are done.</summary>
  public const string ProgressOverallTextName = "ProgressOverallText";

  /// <summary>The name of the busy overlay's list of lines, one per build unit being read.</summary>
  public const string ProgressLinesName = "ProgressLines";

  /// <summary>
  /// Creates the view. Its data context is a <c>SystemMapViewModel</c>.
  /// </summary>
  public SystemMapView()
  {
    InitializeComponent();
    UseCommandKey(Key.E);
    UseCommandKey(Key.H);
    UseCommandKey(Key.G);
    UseCommandKey(Key.M);
    MapCanvas canvas = this.FindControl<MapCanvas>(CanvasName)!;
    UseCommandKey(canvas.KeyBindings, Key.X);
    UseCommandKey(canvas.KeyBindings, Key.V);
  }

  // Ctrl+E (Cmd+E on macOS) expands the selected box, or collapses it when it's expanded; Ctrl+H
  // (Cmd+H) hides it; Ctrl+G (Cmd+G) opens its code in the code editor; Ctrl+M (Cmd+M) moves the
  // selected build units to another component. The XAML binds each to its command; the platform
  // decides its modifier key.
  private void UseCommandKey(Key key) => UseCommandKey(KeyBindings, key);

  // Ctrl+X (Cmd+X) on the map cuts the selected code item for a move, and Ctrl+V (Cmd+V) pastes the
  // cut item into the selected box. They're bound on the map itself, not here, so a text box keeps
  // its own.
  private static void UseCommandKey(IList<KeyBinding> keyBindings, Key key)
  {
    KeyBinding binding = keyBindings.Single(candidate => candidate.Gesture?.Key == key);
    binding.Gesture = new KeyGesture(key, PlatformKeys.CommandModifiers());
  }
}
