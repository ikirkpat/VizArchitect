using Avalonia.Controls;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The details panel, docked right of the map: a palette draft's fields, or those of the code
/// item or package selected under a plan.
/// </summary>
public partial class PlanItemDetailsPanel : UserControl
{
  /// <summary>The name of the name box.</summary>
  public const string NameBoxName = "NameBox";

  /// <summary>The name of the Apply button.</summary>
  public const string ApplyButtonName = "ApplyButton";

  /// <summary>The name of the error text.</summary>
  public const string ErrorTextName = "DetailsError";

  /// <summary>
  /// Creates the panel.
  /// </summary>
  public PlanItemDetailsPanel()
  {
    InitializeComponent();
  }
}
