using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapBoxViewModelTests
{
  private const string Reason = "There's no component with the ID orders.";

  [Fact]
  public void ForFlowNode_MemberOfAnOutsidePackage_IsExternal()
  {
    // Given
    CodeOwnerRef linq = CodeOwnerRef.ForPackage("netstandard2.0");
    CodeBoxRef any = CodeBoxRef.ForNode(linq, CodeKey.Parse("M:System.Linq.Enumerable.Any"));
    FlowNodeDto node = new FlowNodeDto("0.0.1", "member:any", FlowNodeKind.MemberUse, "Any()", null, any, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, null);

    // When
    MapBoxViewModel box = MapBoxViewModel.ForFlowNode(node);

    // Then
    Assert.Equal(BoxOwnership.External, box.Ownership);
  }

  [Fact]
  public void ForFlowNode_MemberOfTheSystemsOwnCode_IsOwned()
  {
    // Given
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
    CodeBoxRef save = CodeBoxRef.ForNode(api, CodeKey.Parse("M:Shop.Order.Save"));
    FlowNodeDto node = new FlowNodeDto("0.0.0", "member:save", FlowNodeKind.MemberUse, "Save()", null, save, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, null);

    // When
    MapBoxViewModel box = MapBoxViewModel.ForFlowNode(node);

    // Then
    Assert.Equal(BoxOwnership.Owned, box.Ownership);
  }

  [Fact]
  public void ForClassBox_TypeOfAnOutsidePackage_IsExternal()
  {
    // Given
    CodeOwnerRef linq = CodeOwnerRef.ForPackage("netstandard2.0");
    CodeBoxRef enumerable = CodeBoxRef.ForNode(linq, CodeKey.Parse("T:System.Linq.Enumerable"));
    FlowClassBoxDto frame = new FlowClassBoxDto("box-1", "netstandard2.0 › System.Linq.Enumerable", enumerable, "type:enumerable", null);

    // When
    MapBoxViewModel box = MapBoxViewModel.ForClassBox(frame);

    // Then
    Assert.Equal(BoxOwnership.External, box.Ownership);
  }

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
