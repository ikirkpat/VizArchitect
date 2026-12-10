using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CommentThreadViewModelTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly ThreadDto Thread = CommentThreadsViewModelTests.ThreadOn("t-1", NoteTargetRef.ForItem(PlanItemRef.ForComponent(ItemId.Parse("orders"))));

  [Fact]
  public void Reply_BlankText_IsDisabled()
  {
    // Given
    CommentThreadViewModel viewModel = new CommentThreadViewModel(Thread, PlannedSystem(), new ScriptedDialogService());

    // When
    viewModel.ReplyText = "  ";

    // Then
    Assert.False(viewModel.ReplyCommand.CanExecute(null));
  }

  [Fact]
  public async Task Reply_CallsReplyAndClearsTheBox()
  {
    // Given
    FakeOpenSystem openSystem = PlannedSystem();
    CommentThreadViewModel viewModel = new CommentThreadViewModel(Thread, openSystem, new ScriptedDialogService());
    viewModel.ReplyText = "Agreed";

    // When
    await viewModel.ReplyCommand.ExecuteAsync(null);

    // Then
    NoteWrite write = Assert.Single(openSystem.NoteWrites);
    Assert.Equal(new object?[] { "t-1", "Agreed" }, write.Arguments);
    Assert.Equal(string.Empty, viewModel.ReplyText);
  }

  [Fact]
  public async Task Reply_Fails_ShowsTheErrorAndKeepsTheText()
  {
    // Given
    FakeOpenSystem openSystem = PlannedSystem();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CommentThreadViewModel viewModel = new CommentThreadViewModel(Thread, openSystem, dialogs);
    viewModel.ReplyText = "Agreed";
    openSystem.FailNextWith("The plan file is locked.");

    // When
    await viewModel.ReplyCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { "The plan file is locked." }, dialogs.ErrorsShown);
    Assert.Equal("Agreed", viewModel.ReplyText);
  }

  private static FakeOpenSystem PlannedSystem()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    openSystem.RaiseNotesChanged(Thread);
    return openSystem;
  }
}
