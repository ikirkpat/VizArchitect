using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The Edit System dialog: the open system's ID, name and description, and where its code
/// artifacts are saved. Closes with true when confirmed.
/// </summary>
public partial class SystemDetailsDialog : RuleCheckedDialog
{
  /// <summary>The name of the This machine only choice.</summary>
  public const string MachineOnlyChoiceName = "MachineOnlyChoice";

  /// <summary>The name of the This system's files choice.</summary>
  public const string SystemFilesChoiceName = "SystemFilesChoice";

  /// <summary>The name of the box for the folder on this machine.</summary>
  public const string ArtifactsFolderBoxName = "ArtifactsFolderBox";

  /// <summary>
  /// Creates the dialog for its view model.
  /// </summary>
  public SystemDetailsDialog(SystemDetailsDialogViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }
}
