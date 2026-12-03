using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class PackageGroupChangeTests
{
  private static readonly ItemId LoggingId = ItemId.Parse("logging");
  private static readonly ItemId DataId = ItemId.Parse("data");

  [Fact]
  public void AddPackageGroupChange_AddsTheGroupAndWritesItsFileAndTheOldGroupsFiles()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog", "NLog");
    system.AddPackageGroup(DataId, "Data", null, new[] { "Serilog" }, null);
    AddPackageGroupChange change = new AddPackageGroupChange(LoggingId, "Logging", null, new[] { "Serilog", "NLog" }, null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(LoggingId, system.GroupOfPackage("Serilog")!.Id);
    Assert.Equal(new[] { ItemRef.ForPackageGroup(LoggingId), ItemRef.ForPackageGroup(DataId) }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
    ChangeSummary summary = change.Summary!;
    Assert.Equal(ChangeAction.Grouped, summary.Action);
    Assert.Equal(new[] { "Serilog", "NLog" }, summary.ItemNames);
    Assert.Equal("Logging", summary.TargetName);
  }

  [Fact]
  public void MovePackagesToGroupChange_WritesEveryTouchedGroupsFileAndSetsJoinedOrLeftSummary()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog", "NLog");
    system.AddPackageGroup(DataId, "Data", null, new[] { "Serilog" }, null);
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "NLog" }, null);
    MovePackagesToGroupChange join = new MovePackagesToGroupChange(new[] { "Serilog" }, LoggingId, null);
    MovePackagesToGroupChange leave = new MovePackagesToGroupChange(new[] { "NLog" }, null, null);

    // When
    join.ApplyTo(system);
    leave.ApplyTo(system);

    // Then
    Assert.Equal(new[] { ItemRef.ForPackageGroup(DataId), ItemRef.ForPackageGroup(LoggingId) }, join.FilesToWrite);
    Assert.Equal(ChangeAction.JoinedGroup, join.Summary!.Action);
    Assert.Equal(new[] { "Serilog" }, join.Summary.ItemNames);
    Assert.Equal("Logging", join.Summary.TargetName);
    Assert.Equal(new[] { ItemRef.ForPackageGroup(LoggingId) }, leave.FilesToWrite);
    Assert.Equal(ChangeAction.LeftGroup, leave.Summary!.Action);
    Assert.Equal(new[] { "NLog" }, leave.Summary.ItemNames);
    Assert.Equal("Logging", leave.Summary.TargetName);
  }

  [Fact]
  public void EditPackageGroupChange_WithANewId_WritesTheNewFileDeletesTheOldAndGivesAnIdChange()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog");
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog" }, null);
    ItemId writersId = ItemId.Parse("log-writers");
    EditPackageGroupChange rename = new EditPackageGroupChange(LoggingId, writersId, "Log writers", null);
    EditPackageGroupChange describe = new EditPackageGroupChange(writersId, writersId, "Log writers", "Where logs go");

    // When
    rename.ApplyTo(system);
    describe.ApplyTo(system);

    // Then
    Assert.Equal(new[] { ItemRef.ForPackageGroup(writersId) }, rename.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForPackageGroup(LoggingId) }, rename.FilesToDelete);
    Assert.Equal(LoggingId, rename.CurrentId);
    Assert.Equal(writersId, rename.Id);
    Assert.Equal(ChangeAction.Renamed, rename.Summary!.Action);
    Assert.Equal(new[] { "Logging" }, rename.Summary.ItemNames);
    Assert.Equal("Log writers", rename.Summary.TargetName);
    Assert.Empty(describe.FilesToDelete);
    Assert.Equal(ChangeAction.Edited, describe.Summary!.Action);
  }

  [Fact]
  public void RemovePackageGroupChange_DeletesTheGroupsFileWithAnUngroupedSummary()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog", "NLog");
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog", "NLog" }, null);
    RemovePackageGroupChange change = new RemovePackageGroupChange(LoggingId);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Empty(system.PackageGroups);
    Assert.Empty(change.FilesToWrite);
    Assert.Equal(new[] { ItemRef.ForPackageGroup(LoggingId) }, change.FilesToDelete);
    ChangeSummary summary = change.Summary!;
    Assert.Equal(ChangeAction.Ungrouped, summary.Action);
    Assert.Equal(new[] { "Logging" }, summary.ItemNames);
  }

  private static SoftwareSystem SystemWithPackages(params string[] names)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    IEnumerable<ExternalPackage> packages = names.Select(
      name => new ExternalPackage(name, "1.0.0", false, Array.Empty<CodeNode>()));
    system.SetExternalPackages(packages);
    return system;
  }
}
