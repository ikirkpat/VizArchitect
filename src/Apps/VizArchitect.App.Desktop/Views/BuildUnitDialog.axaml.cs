using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The dialog for a build unit's ID, name, description, code path and language adapter. Closes with true when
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

  /// <summary>The name of the language adapter picker.</summary>
  public const string LanguageAdapterBoxName = "LanguageAdapterBox";

  /// <summary>The name of the component picker, shown when editing in a plan.</summary>
  public const string ComponentBoxName = "ComponentBox";

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public BuildUnitDialog(BuildUnitDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
