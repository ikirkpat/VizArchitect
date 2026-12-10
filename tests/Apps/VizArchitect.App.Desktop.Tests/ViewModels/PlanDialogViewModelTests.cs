using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanDialogViewModelTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

  [Fact]
  public async Task Ok_WithIdTitleDescriptionAndLinks_StartsThePlan()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    PlanDialogViewModel dialog = PlanDialogViewModel.ForNew(openSystem, new ScriptedDialogService());
    dialog.IdText = "add-payments";
    dialog.PlanTitle = "Add payments";
    dialog.Description = "Take cards";
    dialog.LinksText = "https://tickets.example/PAY-1\n\n  https://docs.example/pay  \n";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal(DialogText.NewPlanTitle, dialog.Title);
    PlanDto plan = Assert.Single(openSystem.Plans);
    Assert.Equal(PlanId, plan.Id);
    Assert.Equal("Add payments", plan.Title);
    Assert.Equal("Take cards", plan.Description);
    Assert.Equal(new[] { "https://tickets.example/PAY-1", "https://docs.example/pay" }, plan.Links);
    Assert.Equal(PlanId, openSystem.OpenPlanId);
  }

  [Fact]
  public async Task Ok_WhenCoreRefuses_KeepsTheDialogOpenWithTheReason()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    string reason = "A plan needs a title.";
    openSystem.FailNextWith(reason);
    PlanDialogViewModel dialog = PlanDialogViewModel.ForNew(openSystem, new ScriptedDialogService());
    dialog.IdText = "add-payments";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.Equal(reason, dialog.ErrorMessage);
    Assert.Empty(openSystem.Plans);
  }

  [Fact]
  public async Task ForNew_SaveTo_PicksAFileAndStartsThePlanThere()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerPlanFileToSave("/archive/add-payments.vap");
    PlanDialogViewModel dialog = PlanDialogViewModel.ForNew(openSystem, dialogs);
    dialog.IdText = "add-payments";
    dialog.PlanTitle = "Add payments";

    // When
    await dialog.BrowseSaveToCommand.ExecuteAsync(null);
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal("add-payments.vap", Assert.Single(dialogs.PlanFilePicks).SuggestedName);
    Assert.Equal("/archive/add-payments.vap", dialog.SaveToPath);
    Assert.Equal(PlanRef.ForFile("/archive/add-payments.vap"), Assert.Single(openSystem.Plans).Ref);
  }

  [Fact]
  public async Task ForNew_SaveToBackedOut_KeepsThePlansFolder()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerPlanFileToSave(null);
    PlanDialogViewModel dialog = PlanDialogViewModel.ForNew(openSystem, dialogs);
    dialog.IdText = "add-payments";
    dialog.PlanTitle = "Add payments";

    // When
    await dialog.BrowseSaveToCommand.ExecuteAsync(null);
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal((null, DialogText.PlansFolderSaveTo), (dialog.SaveToPath, dialog.SaveToText));
    Assert.Equal(FakePlans.InPlansFolder(PlanId), Assert.Single(openSystem.Plans).Ref);
  }

  [Fact]
  public async Task Edit_FillsTheFieldsFromTheOpenPlan()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    PlanDto plan = new PlanDto(PlanId, "Add payments", "Take cards", new[] { "a", "b" }, StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null);
    openSystem.StartWithPlans(plan);

    // When
    PlanDialogViewModel dialog = PlanDialogViewModel.ForEdit(openSystem, plan);
    dialog.PlanTitle = "Card payments";
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal(DialogText.EditPlanTitle, dialog.Title);
    Assert.Equal("add-payments", dialog.IdText);
    Assert.Equal("Take cards", dialog.Description);
    Assert.Equal("a\nb", dialog.LinksText);
    Assert.Equal("Card payments", Assert.Single(openSystem.Plans).Title);
  }
}
