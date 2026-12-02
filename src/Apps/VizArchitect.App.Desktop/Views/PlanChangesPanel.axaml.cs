using Avalonia.Controls;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The change list, docked left of the map while a plan is open: the plan's title and its change
/// tree. Clicking an entry goes to its item on the map.
/// </summary>
public partial class PlanChangesPanel : UserControl
{
  /// <summary>The name of the plan's title.</summary>
  public const string PlanTitleName = "PlanTitle";

  /// <summary>The name of the change tree.</summary>
  public const string ChangeTreeName = "ChangeTree";

  /// <summary>The name of the toggle that collapses the tree.</summary>
  public const string CollapseButtonName = "CollapseButton";

  /// <summary>The name of each entry's button, which goes to its item.</summary>
  public const string JumpButtonName = "JumpButton";

  /// <summary>
  /// Creates the panel.
  /// </summary>
  public PlanChangesPanel()
  {
    InitializeComponent();
  }
}
