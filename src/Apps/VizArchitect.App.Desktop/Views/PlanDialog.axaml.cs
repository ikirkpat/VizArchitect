using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog for a plan's ID, title, description and links, and for a new plan where its file
/// goes. Closes with true when confirmed.
/// </summary>
public partial class PlanDialog : RuleCheckedDialog
{
  /// <summary>The ID box's name, for tests.</summary>
  public const string IdBoxName = "IdBox";

  /// <summary>The title box's name, for tests.</summary>
  public const string TitleBoxName = "TitleBox";

  /// <summary>The Save to… button's name, for tests.</summary>
  public const string SaveToButtonName = "SaveToButton";

  /// <summary>The name of the line that shows where a new plan's file goes, for tests.</summary>
  public const string SaveToTextName = "SaveToText";

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public PlanDialog(PlanDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
