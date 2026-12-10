using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One open thread beside its marker: its notes, comment first, and the reply box at the bottom.
/// </summary>
public sealed partial class CommentThreadViewModel : ObservableObject
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;

  /// <summary>The reply being typed, in Markdown.</summary>
  [ObservableProperty]
  [NotifyCanExecuteChangedFor(nameof(ReplyCommand))]
  private string replyText = string.Empty;

  /// <summary>
  /// Shows a thread.
  /// </summary>
  /// <param name="thread">The thread.</param>
  /// <param name="openSystem">Writes replies.</param>
  /// <param name="dialogs">Shows a refused or failed write.</param>
  public CommentThreadViewModel(ThreadDto thread, IOpenSystem openSystem, IDialogService dialogs)
  {
    Thread = thread;
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    NoteViewModel comment = new NoteViewModel(thread.Comment, thread.Id, openSystem, dialogs, isComment: true);
    IEnumerable<NoteViewModel> replies = thread.Replies.Select(reply => new NoteViewModel(reply, thread.Id, openSystem, dialogs, isComment: false));
    Notes = replies.Prepend(comment).ToList();
  }

  /// <summary>The thread shown.</summary>
  public ThreadDto Thread { get; }

  /// <summary>The thread's ID.</summary>
  public string Id => Thread.Id;

  /// <summary>Its notes, comment first.</summary>
  public IReadOnlyList<NoteViewModel> Notes { get; }

  /// <summary>
  /// Adds the reply at the end of the thread and empties the box. A refused or failed write is
  /// shown, and the text stays to try again.
  /// </summary>
  [RelayCommand(CanExecute = nameof(HasReplyText))]
  private async Task Reply()
  {
    try
    {
      await openSystem.Reply(Id, ReplyText);
      ReplyText = string.Empty;
    }
    catch (Exception exception) when (exception is DomainRuleException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
    }
  }

  private bool HasReplyText() => !string.IsNullOrWhiteSpace(ReplyText);
}
