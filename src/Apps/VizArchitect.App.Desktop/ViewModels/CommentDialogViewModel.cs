using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The Comment dialog: collects a comment's Markdown text, which the caller then writes. OK is off
/// while the text is blank.
/// </summary>
public sealed partial class CommentDialogViewModel : ObservableObject
{
  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(IsOkEnabled))]
  private string text = string.Empty;

  /// <summary>The dialog's title.</summary>
  public string Title => DialogText.CommentTitle;

  /// <summary>Whether OK can be clicked: the text isn't blank.</summary>
  public bool IsOkEnabled => !string.IsNullOrWhiteSpace(Text);
}
