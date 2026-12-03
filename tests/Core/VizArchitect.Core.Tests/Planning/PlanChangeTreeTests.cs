using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.Planning.OverlayMergeTests;

namespace VizArchitect.Core.Tests.Planning;

public class PlanChangeTreeTests
{
  private static readonly ItemId LoggingId = ItemId.Parse("logging");
  private static readonly ItemId DataId = ItemId.Parse("data");

  [Fact]
  public void Tree_ListsMembershipChangesUnderTheirGroup()
  {
    // Given
    SoftwareSystem actual = ShopWithPackages("Serilog", "NLog");
    actual.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog" }, null);
    actual.AddPackageGroup(DataId, "Data", null, new[] { "NLog" }, null);
    PlanEntry joins = PlanEntry.For(PlanItemRef.ForPackageMembership("NLog"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, "logging")));
    PlanEntry leaves = PlanEntry.For(PlanItemRef.ForPackageMembership("Serilog"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, null)));
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(joins));
    PlannedSystem plannedLeave = OverlayMerge.Build(actual, PlanWith(leaves));

    // When
    PlanChangeNode root = Assert.Single(planned.ChangeTree());
    PlanChangeNode leaveRoot = Assert.Single(plannedLeave.ChangeTree());

    // Then
    PlanChangeNode logging = Assert.Single(root.Children, node => node.Item == PlanItemRef.ForPackageGroup(LoggingId));
    PlanChangeNode nlog = Assert.Single(logging.Children);
    Assert.Equal("NLog", nlog.Name);
    Assert.Equal(PlanItemRef.ForPackageMembership("NLog"), nlog.Item);
    PlanChangeNode serilog = Assert.Single(leaveRoot.Children);
    Assert.Equal(PlanItemRef.ForPackageMembership("Serilog"), serilog.Item);
  }

  [Fact]
  public void Build_APackageTakenOutOfAGroup_IsListedUnderTheSystem()
  {
    // Given
    SoftwareSystem actual = ShopWithPackages("Serilog", "Dapper");
    actual.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog", "Dapper" }, null);
    PlanEntry dapperLeaves = PlanEntry.For(PlanItemRef.ForPackageMembership("Dapper"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, null)));
    PlanEntry renamed = PlanEntry.For(PlanItemRef.ForPackageGroup(LoggingId), PlanEntryChange.Changed, Fields((PlanFields.Name, "Log writers")));
    PlannedSystem planned = OverlayMerge.Build(actual, PlanWith(dapperLeaves, renamed));

    // When
    PlanChangeNode root = Assert.Single(planned.ChangeTree());

    // Then
    PlanChangeNode group = Assert.Single(root.Children, node => node.Item == PlanItemRef.ForPackageGroup(LoggingId));
    Assert.Empty(group.Children);
    Assert.Contains(root.Children, node => node.Item == PlanItemRef.ForPackageMembership("Dapper"));
  }
}
