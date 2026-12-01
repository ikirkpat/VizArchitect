using VizArchitect.App.Desktop.Text;

namespace VizArchitect.App.Desktop.Launching;

/// <summary>
/// The code editors the app knows how to start, and Other…, for an editor given by its command.
/// </summary>
public static class KnownCodeEditors
{
  /// <summary>Visual Studio Code's ID.</summary>
  public const string VsCodeId = "vscode";

  /// <summary>JetBrains Rider's ID.</summary>
  public const string RiderId = "rider";

  /// <summary>Visual Studio's ID.</summary>
  public const string VisualStudioId = "visualstudio";

  /// <summary>The ID of an editor given by the command the user typed.</summary>
  public const string OtherId = "other";

  /// <summary>
  /// Every editor the Code Editor dialog offers, Other… last.
  /// </summary>
  public static IReadOnlyList<KnownCodeEditor> All { get; } = new[]
  {
    new KnownCodeEditor(VsCodeId, DialogText.VsCodeEditorName),
    new KnownCodeEditor(RiderId, DialogText.RiderEditorName),
    new KnownCodeEditor(VisualStudioId, DialogText.VisualStudioEditorName),
    new KnownCodeEditor(OtherId, DialogText.OtherEditorName),
  };
}
