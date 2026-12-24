using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemPackageGroupTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId LoggingId = ItemId.Parse("logging");
  private static readonly ItemId DataId = ItemId.Parse("data");

  [Fact]
  public void AddPackageGroup_WithIdNameAndPackages_HoldsTheGroup()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog", "NLog");
    MapLevelKey home = MapLevelKey.ForComponent(ItemId.Parse("orders"));

    // When
    system.AddPackageGroup(LoggingId, "Logging", "Writes logs", new[] { "Serilog", "NLog" }, home);

    // Then
    PackageGroup group = Assert.Single(system.PackageGroups);
    Assert.Equal(LoggingId, group.Id);
    Assert.Equal("Logging", group.Name);
    Assert.Equal("Writes logs", group.Description);
    Assert.Equal(new[] { "Serilog", "NLog" }, group.PackageNames);
    Assert.Equal(home, group.Home);
    Assert.Same(group, system.GroupOfPackage("serilog"));
  }

  [Fact]
  public void AddPackageGroup_WithATakenIdOrNameIgnoringCase_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog", "NLog");
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog" }, null);

    // When / Then
    Assert.Throws<DomainRuleException>(
      () => system.AddPackageGroup(LoggingId, "Other", null, new[] { "NLog" }, null));
    Assert.Throws<DomainRuleException>(
      () => system.AddPackageGroup(DataId, "LOGGING", null, new[] { "NLog" }, null));
  }

  [Fact]
  public void AddPackageGroup_WithABadIdOrBlankNameOrNoPackages_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog");

    // When / Then
    Assert.Throws<DomainRuleException>(() => ItemId.Parse("Bad ID"));
    Assert.Throws<DomainRuleException>(
      () => system.AddPackageGroup(LoggingId, " ", null, new[] { "Serilog" }, null));
    Assert.Throws<DomainRuleException>(
      () => system.AddPackageGroup(LoggingId, "Logging", null, Array.Empty<string>(), null));
    Assert.Throws<DomainRuleException>(
      () => system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Missing" }, null));
  }

  [Fact]
  public void AddPackageGroup_WithANameAlreadyInAnotherGroup_MovesItAndKeepsTheOldGroupEvenIfEmpty()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog");
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog" }, null);

    // When
    system.AddPackageGroup(DataId, "Data", null, new[] { "Serilog" }, null);

    // Then
    Assert.Equal(new[] { LoggingId, DataId }, system.PackageGroups.Select(group => group.Id));
    Assert.Empty(system.PackageGroups[0].PackageNames);
    Assert.Equal(DataId, system.GroupOfPackage("Serilog")!.Id);
  }

  [Fact]
  public void MovePackagesToGroup_IntoAGroup_TakesThemOutOfTheirOldGroup()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog", "NLog", "Dapper");
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog" }, null);
    system.AddPackageGroup(DataId, "Data", null, new[] { "Dapper", "NLog" }, null);

    // When
    system.MovePackagesToGroup(new[] { "nlog" }, LoggingId, null);

    // Then
    Assert.Equal(new[] { "Serilog", "NLog" }, system.PackageGroups[0].PackageNames);
    Assert.Equal(new[] { "Dapper" }, system.PackageGroups[1].PackageNames);
  }

  [Fact]
  public void MovePackagesToGroup_ToNoGroup_LeavesAnEmptyGroupInPlaceAndSetsItsHome()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog");
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog" }, null);
    MapLevelKey home = MapLevelKey.ForComponent(ItemId.Parse("orders"));

    // When
    system.MovePackagesToGroup(new[] { "Serilog" }, null, home);

    // Then
    PackageGroup group = Assert.Single(system.PackageGroups);
    Assert.Empty(group.PackageNames);
    Assert.Equal(home, group.Home);
    Assert.Null(system.GroupOfPackage("Serilog"));
  }

  [Fact]
  public void EditPackageGroup_ChangesIdNameAndDescriptionWithTheSameRules()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog", "NLog");
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog" }, null);
    system.AddPackageGroup(DataId, "Data", null, new[] { "NLog" }, null);
    ItemId writersId = ItemId.Parse("log-writers");

    // When
    system.EditPackageGroup(LoggingId, writersId, "Log writers", "Where logs go");

    // Then
    PackageGroup edited = system.PackageGroups[0];
    Assert.Equal(writersId, edited.Id);
    Assert.Equal("Log writers", edited.Name);
    Assert.Equal("Where logs go", edited.Description);
    Assert.Equal(new[] { "Serilog" }, edited.PackageNames);
    Assert.Throws<DomainRuleException>(() => system.EditPackageGroup(writersId, DataId, "Log writers", null));
    Assert.Throws<DomainRuleException>(() => system.EditPackageGroup(writersId, writersId, "DATA", null));
    Assert.Throws<DomainRuleException>(() => system.EditPackageGroup(writersId, writersId, " ", null));
    Assert.Throws<DomainRuleException>(() => system.EditPackageGroup(LoggingId, LoggingId, "Logging", null));
  }

  [Fact]
  public void RemovePackageGroup_KeepsItsPackages()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog", "NLog");
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog", "NLog" }, null);

    // When
    system.RemovePackageGroup(LoggingId);

    // Then
    Assert.Empty(system.PackageGroups);
    Assert.Equal(new[] { "Serilog", "NLog" }, system.ExternalPackages.Select(package => package.Name));
    Assert.Null(system.GroupOfPackage("Serilog"));
    Assert.Throws<DomainRuleException>(() => system.RemovePackageGroup(LoggingId));
  }

  [Fact]
  public void PrunePackageGroups_RemovesOnlyGroupsItEmpties()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog", "NLog", "Dapper");
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog", "NLog" }, null);
    system.AddPackageGroup(DataId, "Data", null, new[] { "Dapper" }, null);
    ItemId emptyId = ItemId.Parse("empty");
    system.AddPackageGroup(emptyId, "Empty", null, new[] { "Dapper" }, null);
    system.MovePackagesToGroup(new[] { "Dapper" }, DataId, null);
    system.SetExternalPackages(new[] { new ExternalPackage("Serilog", "1.0.0", false, Array.Empty<CodeNode>()) });

    // When
    system.PrunePackageGroups();

    // Then
    Assert.Equal(new[] { LoggingId, emptyId }, system.PackageGroups.Select(group => group.Id));
    Assert.Equal(new[] { "Serilog" }, system.PackageGroups[0].PackageNames);
  }

  [Fact]
  public void EditComponentOrBuildUnitId_RePointsGroupHomes()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Serilog", "Dapper");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(ordersId, "Orders", null);
    system.AddBuildUnit(ordersId, apiId, "Orders API", null, null);
    system.AddPackageGroup(LoggingId, "Logging", null, new[] { "Serilog" }, MapLevelKey.ForComponent(ordersId));
    CodeOwner apiOwner = CodeOwner.ForBuildUnit(ordersId, apiId);
    system.AddPackageGroup(DataId, "Data", null, new[] { "Dapper" }, MapLevelKey.ForBox(apiOwner, null));
    ItemId salesId = ItemId.Parse("sales");
    ItemId webId = ItemId.Parse("web");

    // When
    system.EditBuildUnit(ordersId, apiId, webId, "Orders API", null, null);
    system.EditComponent(ordersId, salesId, "Sales", null);

    // Then
    Assert.Equal(MapLevelKey.ForComponent(salesId), system.PackageGroups[0].Home);
    Assert.Equal(MapLevelKey.ForBox(CodeOwner.ForBuildUnit(salesId, webId), null), system.PackageGroups[1].Home);
  }

  [Fact]
  public void MoveBuildUnit_TakesItsGroupsHomeLevelsWithIt()
  {
    // Given
    SoftwareSystem system = SystemWithPackages("Dapper");
    ItemId ordersId = ItemId.Parse("orders");
    ItemId billingId = ItemId.Parse("billing");
    ItemId apiId = ItemId.Parse("api");
    system.AddComponent(ordersId, "Orders", null);
    system.AddComponent(billingId, "Billing", null);
    system.AddBuildUnit(ordersId, apiId, "Orders API", null, null);
    CodeOwner apiOwner = CodeOwner.ForBuildUnit(ordersId, apiId);
    system.AddPackageGroup(DataId, "Data", null, new[] { "Dapper" }, MapLevelKey.ForBox(apiOwner, null));

    // When
    system.MoveBuildUnit(ordersId, apiId, billingId);

    // Then
    MapLevelKey expected = MapLevelKey.ForBox(CodeOwner.ForBuildUnit(billingId, apiId), null);
    Assert.Equal(expected, system.PackageGroups[0].Home);
  }

  private static SoftwareSystem SystemWithPackages(params string[] names)
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    IEnumerable<ExternalPackage> packages = names.Select(
      name => new ExternalPackage(name, "1.0.0", false, Array.Empty<CodeNode>()));
    system.SetExternalPackages(packages);
    return system;
  }
}
