using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class NoteViewModelTests
{
  private static readonly DateTimeOffset Noon = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

  [Fact]
  public void AuthorText_Agent_ShowsAgentAndEmail()
  {
    // Given
    NoteDto note = NoteBy(new NoteAuthorDto("ian@example.com", true));

    // When
    NoteViewModel viewModel = NoteViewModelOf(note);

    // Then
    Assert.Equal("agent (ian@example.com)", viewModel.AuthorText);
  }

  [Fact]
  public void AuthorText_Person_ShowsEmail()
  {
    // Given
    NoteDto note = NoteBy(new NoteAuthorDto("ian@example.com", false));

    // When
    NoteViewModel viewModel = NoteViewModelOf(note);

    // Then
    Assert.Equal("ian@example.com", viewModel.AuthorText);
  }

  [Fact]
  public void WrittenText_ShowsDateAndTime()
  {
    // Given
    NoteDto note = NoteBy(new NoteAuthorDto("ian@example.com", false));

    // When
    NoteViewModel viewModel = NoteViewModelOf(note);

    // Then
    Assert.Equal(Noon.ToLocalTime().ToString(MapText.NoteTimeFormat), viewModel.WrittenText);
  }

  [Fact]
  public void EditedText_ShowsEditedAndWhen()
  {
    // Given
    NoteDto note = NoteBy(new NoteAuthorDto("ian@example.com", false)) with { EditedAt = Noon.AddHours(1) };

    // When
    NoteViewModel viewModel = NoteViewModelOf(note);

    // Then
    string when = Noon.AddHours(1).ToLocalTime().ToString(MapText.NoteTimeFormat);
    Assert.Equal("edited " + when, viewModel.EditedText);
  }

  [Fact]
  public void EditedText_EmptyWhenNeverEdited()
  {
    // Given
    NoteDto note = NoteBy(new NoteAuthorDto("ian@example.com", false));

    // When
    NoteViewModel viewModel = NoteViewModelOf(note);

    // Then
    Assert.Equal(string.Empty, viewModel.EditedText);
  }

  [Fact]
  public void Edit_OnlyWhenMine()
  {
    // Given
    NoteViewModel mine = NoteViewModelOf(MyNote());
    NoteViewModel theirs = NoteViewModelOf(NoteBy(new NoteAuthorDto("kim@example.com", false)));

    // When
    bool canEditMine = mine.EditCommand.CanExecute(null);
    bool canEditTheirs = theirs.EditCommand.CanExecute(null);

    // Then
    Assert.True(canEditMine);
    Assert.False(canEditTheirs);
  }

  [Fact]
  public void Edit_StartsWithTheRawMarkdown()
  {
    // Given
    NoteViewModel viewModel = NoteViewModelOf(MyNote());

    // When
    viewModel.EditCommand.Execute(null);

    // Then
    Assert.True(viewModel.IsEditing);
    Assert.Equal("Why **this**?", viewModel.EditText);
  }

  [Fact]
  public async Task SaveEdit_CallsEditNote()
  {
    // Given
    FakeOpenSystem openSystem = PlannedSystemWith(MyNote());
    NoteViewModel viewModel = new NoteViewModel(MyNote(), "t-1", openSystem, new ScriptedDialogService(), isComment: true);
    viewModel.EditCommand.Execute(null);
    viewModel.EditText = "Why that?";

    // When
    await viewModel.SaveEditCommand.ExecuteAsync(null);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(new object?[] { "t-1", "n-1", "Why that?" }, write.Arguments);
    Assert.False(viewModel.IsEditing);
  }

  [Fact]
  public async Task SaveEdit_Fails_ShowsErrorAndStaysInEditMode()
  {
    // Given
    FakeOpenSystem openSystem = PlannedSystemWith(MyNote());
    ScriptedDialogService dialogs = new ScriptedDialogService();
    NoteViewModel viewModel = new NoteViewModel(MyNote(), "t-1", openSystem, dialogs, isComment: true);
    viewModel.EditCommand.Execute(null);
    viewModel.EditText = "Why that?";
    openSystem.FailNextWith("The plan file is locked.");

    // When
    await viewModel.SaveEditCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { "The plan file is locked." }, dialogs.ErrorsShown);
    Assert.True(viewModel.IsEditing);
    Assert.Equal("Why that?", viewModel.EditText);
  }

  [Fact]
  public void CancelEdit_LeavesEditModeWithoutSaving()
  {
    // Given
    FakeOpenSystem openSystem = PlannedSystemWith(MyNote());
    NoteViewModel viewModel = new NoteViewModel(MyNote(), "t-1", openSystem, new ScriptedDialogService(), isComment: true);
    viewModel.EditCommand.Execute(null);
    viewModel.EditText = "Why that?";

    // When
    viewModel.CancelEditCommand.Execute(null);

    // Then
    Assert.False(viewModel.IsEditing);
    Assert.Empty(openSystem.NoteWrites);
  }

  [Fact]
  public async Task Delete_Reply_RemovesWithoutAsking()
  {
    // Given
    NoteDto reply = MyNote() with { Id = "n-2" };
    FakeOpenSystem openSystem = PlannedSystemWith(MyNote(), reply);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    NoteViewModel viewModel = new NoteViewModel(reply, "t-1", openSystem, dialogs, isComment: false);

    // When
    await viewModel.DeleteCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(new object?[] { "t-1", "n-2" }, write.Arguments);
  }

  [Fact]
  public async Task Delete_Comment_AsksFirst_NoKeepsIt()
  {
    // Given
    FakeOpenSystem openSystem = PlannedSystemWith(MyNote());
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    NoteViewModel viewModel = new NoteViewModel(MyNote(), "t-1", openSystem, dialogs, isComment: true);

    // When
    await viewModel.DeleteCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { DialogText.DeleteThreadQuestion }, dialogs.ConfirmQuestionsAsked);
    Assert.Empty(openSystem.NoteWrites);
  }

  [Fact]
  public async Task Delete_Comment_AsksFirst_YesRemoves()
  {
    // Given
    FakeOpenSystem openSystem = PlannedSystemWith(MyNote());
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    NoteViewModel viewModel = new NoteViewModel(MyNote(), "t-1", openSystem, dialogs, isComment: true);

    // When
    await viewModel.DeleteCommand.ExecuteAsync(null);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(nameof(IOpenSystem.RemoveNote), write.Method);
  }

  [Fact]
  public async Task Delete_Fails_ShowsTheError()
  {
    // Given
    NoteDto reply = MyNote() with { Id = "n-2" };
    FakeOpenSystem openSystem = PlannedSystemWith(MyNote(), reply);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    NoteViewModel viewModel = new NoteViewModel(reply, "t-1", openSystem, dialogs, isComment: false);
    openSystem.FailNextWith("The plan file is locked.");

    // When
    await viewModel.DeleteCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { "The plan file is locked." }, dialogs.ErrorsShown);
  }

  internal static FakeOpenSystem PlannedSystemWith(NoteDto comment, params NoteDto[] replies)
  {
    ItemId planId = ItemId.Parse("add-payments");
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    NoteTargetRef orders = NoteTargetRef.ForItem(PlanItemRef.ForComponent(ItemId.Parse("orders")));
    openSystem.RaiseNotesChanged(new ThreadDto("t-1", ThreadPlaceDto.OnItems(new[] { orders }), comment, replies));
    return openSystem;
  }

  internal static NoteDto MyNote() => NoteBy(FakeOpenSystem.NoteAuthor) with { IsMine = true };

  private static NoteViewModel NoteViewModelOf(NoteDto note) => new NoteViewModel(note, "t-1", FakeOpenSystem.NewSystem(), new ScriptedDialogService(), isComment: true);

  private static NoteDto NoteBy(NoteAuthorDto author) => new NoteDto("n-1", "Why **this**?", author, Noon, null, false);
}
