using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapBoxViewModelTests
{
  private const string Reason = "There's no component with the ID orders.";

  [Fact]
  public void Problem_UnderAPlan_ShowsAWarningBadgeWithTheReason()
  {
    // Given
    PlanStatusDto flagged = new PlanStatusDto(new[] { PlanStatus.Renamed }, Reason);

    // When
    MapBoxViewModel box = new MapBoxViewModel(ItemId.Parse("orders"), "Orders", null, planStatus: flagged);

    // Then
    Assert.True(box.HasPlanProblem);
    Assert.Equal(Reason, box.PlanProblem);
  }

  [Fact]
  public void Problem_OnALine_DrawsItsWarning()
  {
    // Given
    PlanStatusDto flagged = new PlanStatusDto(new[] { PlanStatus.New }, Reason);

    // When
    MapLineViewModel line = new MapLineViewModel(null, "orders", "billing", "calls", planStatus: flagged);

    // Then
    Assert.True(line.HasWarning);
    Assert.Equal(Reason, line.PlanProblem);
  }

  [Fact]
  public void NoProblem_ShowsNoWarning()
  {
    // Given
    PlanStatusDto renamed = new PlanStatusDto(new[] { PlanStatus.Renamed }, null);

    // When
    MapBoxViewModel box = new MapBoxViewModel(ItemId.Parse("orders"), "Orders", null, planStatus: renamed);

    // Then
    Assert.False(box.HasPlanProblem);
  }
}
