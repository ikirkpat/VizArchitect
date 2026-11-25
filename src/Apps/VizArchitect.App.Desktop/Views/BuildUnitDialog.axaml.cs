using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog for a build unit's ID, name, description and code path. Closes with true when
/// confirmed.
/// </summary>
public partial class BuildUnitDialog : RuleCheckedDialog
{
  /// <summary>The name of the ID text box.</summary>
  public const string IdBoxName = "IdBox";

  /// <summary>The name of the name text box.</summary>
  public const string NameBoxName = "NameBox";

  /// <summary>The name of the description text box.</summary>
  public const string DescriptionBoxName = "DescriptionBox";

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public BuildUnitDialog(BuildUnitDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
