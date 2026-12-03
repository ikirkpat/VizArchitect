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

  [Fact]
  public void ForCode_APackageGroupBox_HasAGroupKeyAndExternalOwnership()
  {
    // Given
    ItemId loggingId = ItemId.Parse("logging");
    CodeBoxRef groupRef = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(loggingId));
    CodeBoxDto dto = new CodeBoxDto(groupRef, "Logging", "«package group»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);

    // When
    MapBoxViewModel box = MapBoxViewModel.ForCode(dto);

    // Then
    Assert.Equal("package-group:logging", box.Key);
    Assert.True(box.IsPackageGroup);
    Assert.Equal(loggingId, box.PackageGroupId);
    Assert.Null(box.PackageName);
    Assert.Equal(BoxOwnership.External, box.Ownership);
  }
}
