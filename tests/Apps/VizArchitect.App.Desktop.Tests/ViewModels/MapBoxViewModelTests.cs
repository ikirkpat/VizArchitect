using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapBoxViewModelTests
{
  private static readonly CodeOwnerRef SystemCodeOwner = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));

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

  [Fact]
  public void IsSystemCode_ForABuildUnitBox_IsTrue()
  {
    // Given
    BoxStatus status = BoxStatus.Of(null, null, false);

    // When
    MapBoxViewModel box = new MapBoxViewModel(ItemId.Parse("api"), "Orders API", status: status);

    // Then
    Assert.True(box.IsSystemCode);
  }

  [Fact]
  public void IsSystemCode_ForANodeInABuildUnit_IsTrue()
  {
    // Given
    CodeBoxRef order = CodeBoxRef.ForNode(SystemCodeOwner, CodeKey.Parse("T:Shop.Order"));

    // When
    MapBoxViewModel box = MapBoxViewModel.ForCode(CodeBoxOf(order));

    // Then
    Assert.True(box.IsSystemCode);
  }

  [Fact]
  public void IsSystemCode_ForAPackage_IsFalse()
  {
    // Given
    CodeBoxRef json = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("json@1.0.0"));

    // When
    MapBoxViewModel box = MapBoxViewModel.ForCode(CodeBoxOf(json));

    // Then
    Assert.False(box.IsSystemCode);
  }

  [Fact]
  public void IsSystemCode_ForANodeInAPackage_IsFalse()
  {
    // Given
    CodeBoxRef convert = CodeBoxRef.ForNode(CodeOwnerRef.ForPackage("json@1.0.0"), CodeKey.Parse("T:Json.Convert"));

    // When
    MapBoxViewModel box = MapBoxViewModel.ForCode(CodeBoxOf(convert));

    // Then
    Assert.False(box.IsSystemCode);
  }

  [Fact]
  public void IsSystemCode_ForAPackageGroup_IsFalse()
  {
    // Given
    CodeBoxRef logging = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(ItemId.Parse("logging")));

    // When
    MapBoxViewModel box = MapBoxViewModel.ForCode(CodeBoxOf(logging));

    // Then
    Assert.False(box.IsSystemCode);
  }

  [Fact]
  public void IsSystemCode_ForAComponentContextBox_IsFalse()
  {
    // Given
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("orders")));

    // When
    MapBoxViewModel box = MapBoxViewModel.ForCode(CodeBoxOf(orders));

    // Then
    Assert.False(box.IsSystemCode);
  }

  [Fact]
  public void IsSystemCode_ForAFlowNode_IsFalse()
  {
    // Given
    CodeBoxRef save = CodeBoxRef.ForNode(SystemCodeOwner, CodeKey.Parse("M:Shop.Order.Save"));
    FlowNodeDto node = new FlowNodeDto("0.0.0", "member:save", FlowNodeKind.MemberUse, "Save()", null, save, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, null);

    // When
    MapBoxViewModel box = MapBoxViewModel.ForFlowNode(node);

    // Then
    Assert.False(box.IsSystemCode);
  }

  private static CodeBoxDto CodeBoxOf(CodeBoxRef box)
  {
    return new CodeBoxDto(box, "box", "«box»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  [Fact]
  public void ARegionBox_CarriesItsLookAndIsARegion()
  {
    // Given
    CodeOwnerRef orders = CodeOwnerRef.ForComponent(ItemId.Parse("orders"));
    CodeBoxDto domain = RegionBoxes.Circle("domain", RegionBoxes.Box(orders, "Orders"));

    // When
    MapBoxViewModel box = MapBoxViewModel.ForCode(domain);

    // Then
    Assert.True(box.IsRegion);
    Assert.Equal(ItemId.Parse("domain"), box.RegionId);
    Assert.Equal(domain.Region, box.RegionLook);
    Assert.False(Assert.Single(box.Children).IsRegion);
  }

  [Fact]
  public void Without_ABoxInsideARegion_KeepsTheRegionsLook()
  {
    // Given
    CodeOwnerRef orders = CodeOwnerRef.ForComponent(ItemId.Parse("orders"));
    CodeBoxDto domain = RegionBoxes.Circle("domain", RegionBoxes.Box(orders, "Orders"));
    MapBoxViewModel box = MapBoxViewModel.ForCode(domain);

    // When
    MapBoxViewModel emptied = box.Without(new HashSet<string> { box.Children[0].Key });

    // Then
    Assert.Empty(emptied.Children);
    Assert.Equal(domain.Region, emptied.RegionLook);
  }
}
