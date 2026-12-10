using Avalonia.Controls;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The plan's comments list, under the change tree: a heading with the count and its own
/// collapse toggle, a message when there are none, and a row per thread. Clicking a row goes to the comment on the map and opens it.
/// </summary>
public partial class PlanCommentsList : UserControl
{
  /// <summary>The name of the heading, with the count.</summary>
  public const string HeadingName = "Heading";

  /// <summary>The name of the toggle that collapses the list, apart from the change list.</summary>
  public const string CollapseButtonName = "CollapseButton";

  /// <summary>The name of the list of rows.</summary>
  public const string RowsName = "Rows";

  /// <summary>The name of each row's button, which goes to its comment.</summary>
  public const string RowButtonName = "RowButton";

  /// <summary>
  /// Creates the list.
  /// </summary>
  public PlanCommentsList()
  {
    InitializeComponent();
  }
}
