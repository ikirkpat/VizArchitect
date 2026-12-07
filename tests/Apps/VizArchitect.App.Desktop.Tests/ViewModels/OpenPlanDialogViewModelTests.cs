using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class OpenPlanDialogViewModelTests
{
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

  [Fact]
  public void Lists_EveryPlanByTitle()
  {
    // Given
    PlanDto[] plans = { NewPlan("add-payments", "Add payments"), NewPlan("split-orders", "Split orders") };

    // When
    OpenPlanDialogViewModel dialog = new OpenPlanDialogViewModel(plans, new ScriptedDialogService(), null);

    // Then
    Assert.Equal(new[] { "Add payments", "Split orders" }, dialog.Plans.Select(plan => plan.Title));
    Assert.Null(dialog.Selected);
  }

  [Fact]
  public void Ok_ReturnsThePickedPlan()
  {
    // Given
    PlanDto[] plans = { NewPlan("add-payments", "Add payments"), NewPlan("split-orders", "Split orders") };
    OpenPlanDialogViewModel dialog = new OpenPlanDialogViewModel(plans, new ScriptedDialogService(), null);
    bool closesWithNothingPicked = dialog.Confirm();
    dialog.Selected = dialog.Plans[1];

    // When
    bool isClosing = dialog.Confirm();

    // Then
    Assert.False(closesWithNothingPicked);
    Assert.True(isClosing);
    Assert.Equal(ItemId.Parse("split-orders"), dialog.Picked?.Id);
  }

  [Fact]
  public void Plans_ShowRecentOnesWithTheirPath()
  {
    // Given
    PlanDto recent = NewPlan("refunds", "Refunds") with { Ref = PlanRef.ForFile("/archive/refunds.vap"), FilePath = "/archive/refunds.vap", IsRecent = true };
    PlanDto inPlansFolder = NewPlan("add-payments", "Add payments") with { FilePath = "/systems/shop/plans/add-payments.vap" };

    // When
    OpenPlanDialogViewModel dialog = new OpenPlanDialogViewModel(new[] { inPlansFolder, recent }, new ScriptedDialogService(), null);

    // Then
    Assert.Equal(
      new (string, string?)[] { ("Add payments", null), ("Refunds", "/archive/refunds.vap") },
      dialog.Plans.Select(choice => (choice.Title, choice.Path)));
  }

  [Fact]
  public async Task Browse_PicksAFile()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerPlanFileToOpen("/archive/refunds.vap");
    OpenPlanDialogViewModel dialog = new OpenPlanDialogViewModel(new[] { NewPlan("add-payments", "Add payments") }, dialogs, "/systems/shop");

    // When
    await dialog.BrowseCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(("/archive/refunds.vap", null), (dialog.PickedFile, dialog.Picked));
    Assert.Equal("/systems/shop", Assert.Single(dialogs.PlanFileOpenStartFolders));
  }

  private static PlanDto NewPlan(string id, string title)
  {
    return new PlanDto(ItemId.Parse(id), title, null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(ItemId.Parse(id)), null);
  }
}
