using Avalonia.Controls;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// A build unit's code path: a text box, and buttons to browse for a file or a folder. Its data
/// context is a <c>CodePathFieldViewModel</c>.
/// </summary>
public partial class CodePathField : UserControl
{
  /// <summary>The name of the code path's text box.</summary>
  public const string CodePathBoxName = "CodePathBox";

  /// <summary>The name of the Browse file button.</summary>
  public const string BrowseFileButtonName = "BrowseFileButton";

  /// <summary>The name of the Browse folder button.</summary>
  public const string BrowseFolderButtonName = "BrowseFolderButton";

  /// <summary>
  /// Creates the field.
  /// </summary>
  public CodePathField()
  {
    InitializeComponent();
  }
}
