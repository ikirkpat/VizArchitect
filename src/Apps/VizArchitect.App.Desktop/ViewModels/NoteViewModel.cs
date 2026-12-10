using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One note of an open thread: who wrote it and when, whether it was edited, and its Markdown text.
/// This app's own notes can be edited in place and deleted.
/// </summary>
public sealed partial class NoteViewModel : ObservableObject
{
  private readonly string threadId;
  private readonly bool isComment;
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;

  /// <summary>Whether the note shows a box with its raw Markdown to edit.</summary>
  [ObservableProperty]
  private bool isEditing;

  /// <summary>The text being edited, in Markdown.</summary>
  [ObservableProperty]
  [NotifyCanExecuteChangedFor(nameof(SaveEditCommand))]
  private string editText = string.Empty;

  /// <summary>
  /// Shows a note.
  /// </summary>
  /// <param name="note">The note.</param>
  /// <param name="threadId">Its thread's ID.</param>
  /// <param name="openSystem">Writes edits.</param>
  /// <param name="dialogs">Asks before deleting a thread, and shows a refused or failed write.</param>
  /// <param name="isComment">Whether it's the thread's comment, whose deletion deletes the thread.</param>
  public NoteViewModel(NoteDto note, string threadId, IOpenSystem openSystem, IDialogService dialogs, bool isComment)
  {
    Note = note;
    this.threadId = threadId;
    this.isComment = isComment;
    this.openSystem = openSystem;
    this.dialogs = dialogs;
  }

  /// <summary>The note shown.</summary>
  public NoteDto Note { get; }

  /// <summary>The note's ID.</summary>
  public string Id => Note.Id;

  /// <summary>Who wrote it: the email, with "agent" in front for an agent's note.</summary>
  public string AuthorText => Note.Author.IsAgent ? string.Format(CultureInfo.CurrentCulture, MapText.AgentAuthorFormat, Note.Author.Name) : Note.Author.Name;

  /// <summary>When it was written, in this machine's time.</summary>
  public string WrittenText => TimeText(Note.WrittenAt);

  /// <summary>"edited" and when, or empty when it was never edited.</summary>
  public string EditedText => Note.EditedAt is DateTimeOffset editedAt ? string.Format(CultureInfo.CurrentCulture, MapText.EditedFormat, TimeText(editedAt)) : string.Empty;

  /// <summary>The note's Markdown text.</summary>
  public string Text => Note.Text;

  /// <summary>Whether this app wrote it, so it can be edited or deleted here.</summary>
  public bool IsMine => Note.IsMine;

  /// <summary>
  /// Starts editing the note, with its raw Markdown in the box. Only for this app's own notes.
  /// </summary>
  [RelayCommand(CanExecute = nameof(IsMine))]
  private void Edit()
  {
    EditText = Note.Text;
    IsEditing = true;
  }

  /// <summary>
  /// Saves the edited text. A refused or failed write is shown, and editing goes on.
  /// </summary>
  [RelayCommand(CanExecute = nameof(HasEditText))]
  private async Task SaveEdit()
  {
    try
    {
      await openSystem.EditNote(threadId, Id, EditText);
      IsEditing = false;
    }
    catch (Exception exception) when (exception is DomainRuleException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
    }
  }

  /// <summary>
  /// Stops editing without saving.
  /// </summary>
  [RelayCommand]
  private void CancelEdit() => IsEditing = false;

  /// <summary>
  /// Deletes the note. A reply goes without asking; the comment deletes the whole thread, so that
  /// is asked first. A refused or failed write is shown.
  /// </summary>
  [RelayCommand(CanExecute = nameof(IsMine))]
  private async Task Delete()
  {
    if (isComment)
    {
      bool isConfirmed = await dialogs.Confirm(DialogText.DeleteThreadTitle, DialogText.DeleteThreadQuestion, DialogText.DeleteThreadConfirm);
      if (!isConfirmed)
      {
        return;
      }
    }

    try
    {
      await openSystem.RemoveNote(threadId, Id);
    }
    catch (Exception exception) when (exception is DomainRuleException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
    }
  }

  private bool HasEditText() => !string.IsNullOrWhiteSpace(EditText);

  private static string TimeText(DateTimeOffset time) => time.ToLocalTime().ToString(MapText.NoteTimeFormat, CultureInfo.CurrentCulture);
}
