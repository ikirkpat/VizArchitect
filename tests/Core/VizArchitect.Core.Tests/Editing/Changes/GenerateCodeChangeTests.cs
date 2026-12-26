using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class GenerateCodeChangeTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly ItemId CSharpId = ItemId.Parse("csharp");
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);
  private static readonly ItemId JsonGroupId = ItemId.Parse("json");
  private static readonly ItemId EmptyGroupId = ItemId.Parse("empty");
  private static readonly ItemId MixedGroupId = ItemId.Parse("mixed");
  private static readonly ItemId SerilogGroupId = ItemId.Parse("serilog-only");
  private static readonly ItemId DomainRegionId = ItemId.Parse("domain");
  private static readonly CodeOwner ApiOwner = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly string JsonKey = ExternalPackage.KeyOf("Newtonsoft.Json", "13.0.3");

  [Fact]
  public void ApplyTo_AddsPlannedBuildUnits()
  {
    // Given
    SoftwareSystem system = SystemWithApi();
    PlannedBuildUnit core = new PlannedBuildUnit(OrdersId, CoreId, "Orders.Core", CodePath.Parse("src/Orders.Core/Orders.Core.csproj"), CSharpId);
    GenerateCodeChange change = new GenerateCodeChange(new[] { core }, Array.Empty<ReadOutcome>(), Array.Empty<ExternalPackage>(), GeneratedAt);

    // When
    change.ApplyTo(system);

    // Then
    BuildUnit added = system.Components[0].BuildUnits.Single(buildUnit => buildUnit.Id == CoreId);
    Assert.Equal("Orders.Core", added.Name);
    Assert.Equal(CSharpId, added.LanguageAdapterId);
    Assert.Equal(core.CodePath, added.CodePath);
    Assert.Contains(ItemRef.ForBuildUnit(OrdersId, CoreId), change.FilesToWrite);
  }

  [Fact]
  public void ApplyTo_SetsCodeForEachRead()
  {
    // Given
    SoftwareSystem system = SystemWithApi();
    CodeNode service = TypeNode("T:Orders.Service");
    ReadOutcome outcome = ReadOutcome.Read(OrdersId, ApiId, new[] { service }, Array.Empty<Integration>(), Array.Empty<LinkEnd>());
    GenerateCodeChange change = new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, Array.Empty<ExternalPackage>(), GeneratedAt);

    // When
    change.ApplyTo(system);

    // Then
    BuildUnitCode code = system.Components[0].BuildUnits[0].Code!;
    Assert.Equal(GeneratedAt, code.LastGeneratedAt);
    Assert.Null(code.CodeProblem);
    Assert.Equal(service.Key, Assert.Single(code.Nodes).Key);
  }

  [Fact]
  public void ApplyTo_Problem_KeepsOldCodeAndSetsProblem()
  {
    // Given
    SoftwareSystem system = SystemWithApi();
    CodeNode service = TypeNode("T:Orders.Service");
    DateTimeOffset earlier = GeneratedAt.AddDays(-1);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(earlier, null, new[] { service }, Array.Empty<Integration>()));
    ReadOutcome outcome = ReadOutcome.Failed(OrdersId, ApiId, "There's no project file.");
    GenerateCodeChange change = new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, Array.Empty<ExternalPackage>(), GeneratedAt);

    // When
    change.ApplyTo(system);

    // Then
    BuildUnitCode code = system.Components[0].BuildUnits[0].Code!;
    Assert.Equal("There's no project file.", code.CodeProblem);
    Assert.Equal(earlier, code.LastGeneratedAt);
    Assert.Single(code.Nodes);
    Assert.Contains(ItemRef.ForBuildUnitCode(OrdersId, ApiId), change.FilesToWrite);
  }

  [Fact]
  public void ApplyTo_MergesPackagesByKey()
  {
    // Given
    SoftwareSystem system = SystemWithApi();
    system.AddBuildUnit(OrdersId, CoreId, "Orders Core", null, null);
    CodeNode convert = PackageType("T:Newtonsoft.Json.JsonConvert");
    CodeNode token = PackageType("T:Newtonsoft.Json.Linq.JToken");
    system.SetExternalPackages(new[] { new ExternalPackage("Newtonsoft.Json", "13.0.3", false, new[] { convert }) });
    system.SetBuildUnitCode(OrdersId, CoreId, CodeCalling("T:Core.Store", "M:Core.Store.Write", convert.Key));
    ReadOutcome outcome = OutcomeCalling(ApiId, "T:Orders.Service", "M:Orders.Service.Save", token.Key);
    ExternalPackage readPackage = new ExternalPackage("Newtonsoft.Json", "13.0.3", false, new[] { token });
    GenerateCodeChange change = new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, new[] { readPackage }, GeneratedAt);

    // When
    change.ApplyTo(system);

    // Then
    ExternalPackage package = Assert.Single(system.ExternalPackages);
    Assert.Equal(
      new[] { convert.Key, token.Key },
      package.Nodes.Select(node => node.Key).OrderBy(key => key.Value, StringComparer.Ordinal));
  }

  [Fact]
  public void ApplyTo_DropsPackagesNothingUses()
  {
    // Given
    SoftwareSystem system = SystemWithApi();
    CodeNode convert = PackageType("T:Newtonsoft.Json.JsonConvert");
    system.SetExternalPackages(new[] { new ExternalPackage("Newtonsoft.Json", "13.0.3", false, new[] { convert }) });
    system.SetBuildUnitCode(OrdersId, ApiId, CodeCalling("T:Orders.Service", "M:Orders.Service.Save", convert.Key));
    CodeNode service = TypeNode("T:Orders.Service");
    ReadOutcome outcome = ReadOutcome.Read(OrdersId, ApiId, new[] { service }, Array.Empty<Integration>(), Array.Empty<LinkEnd>());
    GenerateCodeChange change = new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, Array.Empty<ExternalPackage>(), GeneratedAt);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Empty(system.ExternalPackages);
    Assert.Contains(ItemRef.ForExternalPackage(JsonKey), change.FilesToDelete);
  }

  [Fact]
  public void ApplyTo_WhenAGroupedPackageIsGone_PrunesWritesAndDeletesGroupFiles()
  {
    // Given
    SoftwareSystem system = SystemWithApi();
    CodeNode convert = PackageType("T:Newtonsoft.Json.JsonConvert");
    ExternalPackage json = new ExternalPackage("Newtonsoft.Json", "13.0.3", false, new[] { convert });
    ExternalPackage serilog = new ExternalPackage("Serilog", "3.1.0", false, new[] { PackageType("T:Serilog.Log") });
    ExternalPackage nLog = new ExternalPackage("NLog", "5.2.0", false, new[] { PackageType("T:NLog.Logger") });
    system.SetExternalPackages(new[] { json, serilog, nLog });
    system.AddPackageGroup(EmptyGroupId, "Empty", null, new[] { "Serilog" }, null);
    system.AddPackageGroup(SerilogGroupId, "Serilog Only", null, new[] { "Serilog" }, null);
    system.AddPackageGroup(MixedGroupId, "Mixed", null, new[] { "Newtonsoft.Json", "NLog" }, null);
    ReadOutcome outcome = OutcomeCalling(ApiId, "T:Orders.Service", "M:Orders.Service.Save", convert.Key);
    GenerateCodeChange change = new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, new[] { json }, GeneratedAt);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { EmptyGroupId, MixedGroupId }, system.PackageGroups.Select(group => group.Id));
    Assert.Equal(new[] { "Newtonsoft.Json" }, system.PackageGroups[1].PackageNames);
    Assert.Contains(ItemRef.ForPackageGroup(MixedGroupId), change.FilesToWrite);
    Assert.DoesNotContain(ItemRef.ForPackageGroup(EmptyGroupId), change.FilesToWrite);
    Assert.Contains(ItemRef.ForPackageGroup(SerilogGroupId), change.FilesToDelete);
  }

  [Fact]
  public void ApplyTo_ANewVersionOfAGroupedPackage_StaysInItsGroup()
  {
    // Given
    SoftwareSystem system = SystemWithApi();
    CodeNode convert = PackageType("T:Newtonsoft.Json.JsonConvert");
    system.SetExternalPackages(new[] { new ExternalPackage("Newtonsoft.Json", "13.0.3", false, new[] { convert }) });
    system.AddPackageGroup(JsonGroupId, "Json", null, new[] { "Newtonsoft.Json" }, null);
    ReadOutcome outcome = OutcomeCalling(ApiId, "T:Orders.Service", "M:Orders.Service.Save", convert.Key);
    ExternalPackage newVersion = new ExternalPackage("Newtonsoft.Json", "13.0.4", false, new[] { convert });
    GenerateCodeChange change = new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, new[] { newVersion }, GeneratedAt);

    // When
    change.ApplyTo(system);

    // Then
    PackageGroup group = Assert.Single(system.PackageGroups);
    Assert.Equal(new[] { "Newtonsoft.Json" }, group.PackageNames);
    Assert.DoesNotContain(ItemRef.ForPackageGroup(JsonGroupId), change.FilesToDelete);
  }

  [Fact]
  public void ApplyTo_SkipsBuildUnitRemovedMeanwhile()
  {
    // Given
    SoftwareSystem system = SystemWithApi();
    CodeNode service = TypeNode("T:Gone.Service");
    ReadOutcome outcome = ReadOutcome.Read(OrdersId, ItemId.Parse("gone"), new[] { service }, Array.Empty<Integration>(), Array.Empty<LinkEnd>());
    GenerateCodeChange change = new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, Array.Empty<ExternalPackage>(), GeneratedAt);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Null(system.Components[0].BuildUnits[0].Code);
    Assert.DoesNotContain(ItemRef.ForBuildUnitCode(OrdersId, ItemId.Parse("gone")), change.FilesToWrite);
  }

  [Fact]
  public void ApplyTo_SourceReferences_ReplaceFoundLinks()
  {
    // Given
    SoftwareSystem system = SystemWithApi();
    system.AddBuildUnit(OrdersId, CoreId, "Orders Core", null, null);
    LinkEnd core = LinkEnd.ForBuildUnit(OrdersId, CoreId);
    ReadOutcome outcome = ReadOutcome.Read(OrdersId, ApiId, Array.Empty<CodeNode>(), Array.Empty<Integration>(), new[] { core });
    GenerateCodeChange change = new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, Array.Empty<ExternalPackage>(), GeneratedAt);

    // When
    change.ApplyTo(system);

    // Then
    Integration found = Assert.Single(system.Integrations);
    Assert.True(found.IsFromCode);
    Assert.Equal(core, found.Target);
  }

  [Fact]
  public void FilesToWrite_CodeFilesAddedBuildUnitsAndPackages()
  {
    // Given
    SoftwareSystem system = SystemWithApi();
    CodeNode convert = PackageType("T:Newtonsoft.Json.JsonConvert");
    PlannedBuildUnit core = new PlannedBuildUnit(OrdersId, CoreId, "Orders.Core", CodePath.Parse("src/Core/Core.csproj"), CSharpId);
    ReadOutcome apiRead = OutcomeCalling(ApiId, "T:Orders.Service", "M:Orders.Service.Save", convert.Key);
    ReadOutcome coreRead = ReadOutcome.Read(OrdersId, CoreId, Array.Empty<CodeNode>(), Array.Empty<Integration>(), Array.Empty<LinkEnd>());
    ExternalPackage package = new ExternalPackage("Newtonsoft.Json", "13.0.3", false, new[] { convert });
    GenerateCodeChange change = new GenerateCodeChange(new[] { core }, new[] { apiRead, coreRead }, new[] { package }, GeneratedAt);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Contains(ItemRef.ForBuildUnitCode(OrdersId, ApiId), change.FilesToWrite);
    Assert.Contains(ItemRef.ForBuildUnitCode(OrdersId, CoreId), change.FilesToWrite);
    Assert.Contains(ItemRef.ForBuildUnit(OrdersId, ApiId), change.FilesToWrite);
    Assert.Contains(ItemRef.ForBuildUnit(OrdersId, CoreId), change.FilesToWrite);
    Assert.Contains(ItemRef.ForExternalPackage(JsonKey), change.FilesToWrite);
  }

  [Fact]
  public void FilesToDelete_UnusedPackages()
  {
    // Given
    SoftwareSystem system = SystemWithApi();
    CodeNode convert = PackageType("T:Newtonsoft.Json.JsonConvert");
    system.SetExternalPackages(new[] { new ExternalPackage("Newtonsoft.Json", "13.0.3", false, new[] { convert }) });
    ReadOutcome outcome = ReadOutcome.Read(OrdersId, ApiId, Array.Empty<CodeNode>(), Array.Empty<Integration>(), Array.Empty<LinkEnd>());
    GenerateCodeChange change = new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, Array.Empty<ExternalPackage>(), GeneratedAt);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { ItemRef.ForExternalPackage(JsonKey) }, change.FilesToDelete);
  }

  [Fact]
  public void ApplyTo_WhenAPlacedNodeIsGoneFromTheCode_DropsItsPlacementAndKeepsTheRegion()
  {
    // Given
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode store = TypeNode("T:Orders.Store");
    SoftwareSystem system = SystemWithPlaced(new[] { service, store }, service, store);
    GenerateCodeChange change = ChangeReading(store);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { PlacedNode.ForCode(ApiOwner, store.Key) }, Assert.Single(system.Regions).Nodes);
    Assert.Contains(ItemRef.ForRegion(DomainRegionId), change.FilesToWrite);
  }

  [Fact]
  public void ApplyTo_WhenAPlacedNodeWasNeverHere_KeepsItsPlacement()
  {
    // Given
    CodeNode elsewhere = TypeNode("T:Orders.Elsewhere");
    SoftwareSystem system = SystemWithPlaced(Array.Empty<CodeNode>(), elsewhere);
    GenerateCodeChange change = ChangeReading(TypeNode("T:Orders.Service"));

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { PlacedNode.ForCode(ApiOwner, elsewhere.Key) }, Assert.Single(system.Regions).Nodes);
    Assert.DoesNotContain(ItemRef.ForRegion(DomainRegionId), change.FilesToWrite);
  }

  [Fact]
  public void ApplyTo_WhenAPlacedNodeNowSitsInsideAnother_KeepsTheOuterPlacement()
  {
    // Given
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode options = TypeNode("T:Orders.Options");
    SoftwareSystem system = SystemWithPlaced(new[] { service, options }, options, service);
    CodeNode nested = new CodeNode(options.Key, CodeNodeKind.Type, "«class»", "Options", service.Key, service.Key);
    GenerateCodeChange change = ChangeReading(service, nested);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(new[] { PlacedNode.ForCode(ApiOwner, service.Key) }, Assert.Single(system.Regions).Nodes);
  }

  // The orders API with this code, and a region with these nodes in it, as a saved file holds them.
  private static SoftwareSystem SystemWithPlaced(IReadOnlyList<CodeNode> code, params CodeNode[] placed)
  {
    SoftwareSystem system = SystemWithApi();
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, code, Array.Empty<Integration>()));
    system.AddRegion(new Region(DomainRegionId, "Domain", RegionColor.Parse("#F8BBD0"), MapLevelKey.ForSystem())
    {
      Shape = RegionShape.Circle,
      Nodes = placed.Select(node => PlacedNode.ForCode(ApiOwner, node.Key)).ToList(),
    });
    return system;
  }

  private static GenerateCodeChange ChangeReading(params CodeNode[] nodes)
  {
    ReadOutcome outcome = ReadOutcome.Read(OrdersId, ApiId, nodes, Array.Empty<Integration>(), Array.Empty<LinkEnd>());
    return new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), new[] { outcome }, Array.Empty<ExternalPackage>(), GeneratedAt);
  }

  private static SoftwareSystem SystemWithApi()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null, CSharpId);
    return system;
  }

  private static CodeNode TypeNode(string key)
  {
    return new CodeNode(CodeKey.Parse(key), CodeNodeKind.Type, "«class»", key, null, null);
  }

  private static CodeNode PackageType(string key)
  {
    return new CodeNode(CodeKey.Parse(key), CodeNodeKind.Type, "«class»", key, null, null);
  }

  private static (CodeNode Type, CodeNode Member, Integration Call) Calling(ItemId buildUnitId, string typeKey, string memberKey, CodeKey packageNode)
  {
    CodeNode type = TypeNode(typeKey);
    CodeNode member = new CodeNode(CodeKey.Parse(memberKey), CodeNodeKind.Member, "«method»", memberKey, type.Key, type.Key);
    LinkEnd source = LinkEnd.ForCode(ItemKind.Member, CodeOwner.ForBuildUnit(OrdersId, buildUnitId), member.Key);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForPackage(JsonKey), packageNode);
    Integration call = new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
    return (type, member, call);
  }

  private static BuildUnitCode CodeCalling(string typeKey, string memberKey, CodeKey packageNode)
  {
    (CodeNode type, CodeNode member, Integration call) = Calling(CoreOrApi(typeKey), typeKey, memberKey, packageNode);
    return new BuildUnitCode(GeneratedAt, null, new[] { type, member }, new[] { call });
  }

  private static ReadOutcome OutcomeCalling(ItemId buildUnitId, string typeKey, string memberKey, CodeKey packageNode)
  {
    (CodeNode type, CodeNode member, Integration call) = Calling(buildUnitId, typeKey, memberKey, packageNode);
    return ReadOutcome.Read(OrdersId, buildUnitId, new[] { type, member }, new[] { call }, Array.Empty<LinkEnd>());
  }

  private static ItemId CoreOrApi(string typeKey)
  {
    return typeKey.StartsWith("T:Core.", StringComparison.Ordinal) ? CoreId : ApiId;
  }
}
