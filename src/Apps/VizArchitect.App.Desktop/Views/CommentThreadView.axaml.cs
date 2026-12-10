using Avalonia.Controls;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// One open comment thread beside its marker: each note's author, when it was written, whether it
/// was edited, and its text drawn as Markdown, then a box to reply in.
/// </summary>
public partial class CommentThreadView : UserControl
{
  /// <summary>The name of the list of the thread's notes.</summary>
  public const string NotesListName = "NotesList";

  /// <summary>The name of a note's Edit button, shown on this app's own notes.</summary>
  public const string EditButtonName = "EditButton";

  /// <summary>The name of a note's Delete button, shown on this app's own notes.</summary>
  public const string DeleteButtonName = "DeleteButton";

  /// <summary>The name of the box a note is edited in.</summary>
  public const string EditTextBoxName = "EditTextBox";

  /// <summary>The name of the button that saves an edited note.</summary>
  public const string SaveButtonName = "SaveButton";

  /// <summary>The name of the reply box at the bottom.</summary>
  public const string ReplyTextBoxName = "ReplyTextBox";

  /// <summary>The name of the Reply button.</summary>
  public const string ReplyButtonName = "ReplyButton";

  /// <summary>
  /// Creates the view for a thread.
  /// </summary>
  public CommentThreadView(CommentThreadViewModel viewModel)
  {
    InitializeComponent();

    DataContext = viewModel;
  }

  /// <summary>The thread shown.</summary>
  public CommentThreadViewModel ViewModel => (CommentThreadViewModel)DataContext!;
}
