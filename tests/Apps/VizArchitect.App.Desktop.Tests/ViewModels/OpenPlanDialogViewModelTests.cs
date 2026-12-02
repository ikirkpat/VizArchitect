using VizArchitect.App.Desktop.ViewModels;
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
    OpenPlanDialogViewModel dialog = new OpenPlanDialogViewModel(plans);

    // Then
    Assert.Equal(new[] { "Add payments", "Split orders" }, dialog.Plans.Select(plan => plan.Title));
    Assert.Null(dialog.Selected);
  }

  [Fact]
  public void Ok_ReturnsThePickedPlan()
  {
    // Given
    PlanDto[] plans = { NewPlan("add-payments", "Add payments"), NewPlan("split-orders", "Split orders") };
    OpenPlanDialogViewModel dialog = new OpenPlanDialogViewModel(plans);
    bool closesWithNothingPicked = dialog.Confirm();
    dialog.Selected = plans[1];

    // When
    bool isClosing = dialog.Confirm();

    // Then
    Assert.False(closesWithNothingPicked);
    Assert.True(isClosing);
    Assert.Equal(ItemId.Parse("split-orders"), dialog.Picked?.Id);
  }

  private static PlanDto NewPlan(string id, string title)
  {
    return new PlanDto(ItemId.Parse(id), title, null, Array.Empty<string>(), StartedAt, StartedAt);
  }
}
