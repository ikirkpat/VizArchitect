using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemCodeTests
{
  [Theory]
  [InlineData(CodeNodeKind.Namespace, ItemKind.Namespace)]
  [InlineData(CodeNodeKind.Folder, ItemKind.CodeFolder)]
  [InlineData(CodeNodeKind.File, ItemKind.CodeFile)]
  [InlineData(CodeNodeKind.Type, ItemKind.Type)]
  [InlineData(CodeNodeKind.Member, ItemKind.Member)]
  public void ItemKindOf_NamespaceFolderAndFile_AreTheirOwnKinds(CodeNodeKind nodeKind, ItemKind expected)
  {
    // Given
    CodeNodeKind kind = nodeKind;

    // When
    ItemKind itemKind = SoftwareSystem.ItemKindOf(kind);

    // Then
    Assert.Equal(expected, itemKind);
  }

  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

  [Fact]
  public void SetBuildUnitCode_KeepsNodesAndLinks()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode save = MemberNode("M:Orders.Service.Save", service);
    Integration call = Calls(ApiId, save, CoreId, "M:Core.Store.Write");
    BuildUnitCode code = new BuildUnitCode(GeneratedAt, null, new[] { service, save }, new[] { call });

    // When
    system.SetBuildUnitCode(OrdersId, ApiId, code);

    // Then
    BuildUnitCode kept = BuildUnitOf(system, ApiId).Code!;
    Assert.Equal(GeneratedAt, kept.LastGeneratedAt);
    Assert.Equal(2, kept.Nodes.Count);
    Assert.Equal(call, Assert.Single(kept.Links));
    Assert.Contains(call, system.AllLinks());
  }

  [Fact]
  public void SetBuildUnitCode_ReplacesEarlierContents()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode first = TypeNode("T:Orders.First");
    CodeNode second = TypeNode("T:Orders.Second");
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, new[] { first }, Array.Empty<Integration>()));

    // When
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt.AddHours(1), null, new[] { second }, Array.Empty<Integration>()));

    // Then
    CodeNode node = Assert.Single(BuildUnitOf(system, ApiId).Code!.Nodes);
    Assert.Equal(second.Key, node.Key);
  }

  [Fact]
  public void SetBuildUnitCode_LinkFromNodeNotInBuildUnit_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode elsewhere = MemberNode("M:Orders.Elsewhere.Run", service);
    Integration call = Calls(ApiId, elsewhere, CoreId, "M:Core.Store.Write");
    BuildUnitCode code = new BuildUnitCode(GeneratedAt, null, new[] { service }, new[] { call });

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.SetBuildUnitCode(OrdersId, ApiId, code));
    Assert.Null(BuildUnitOf(system, ApiId).Code);
  }

  [Fact]
  public void SetBuildUnitCode_PatternDoesNotPairPoints_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    LinkEnd source = CodeEnd(ApiId, service);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForBuildUnit(OrdersId, CoreId), CodeKey.Parse("T:Core.Base"));
    Integration wrong = new Integration(source, IntegrationCatalog.DerivedId, target, IntegrationCatalog.TargetId, IntegrationCatalog.InheritsId);
    BuildUnitCode code = new BuildUnitCode(GeneratedAt, null, new[] { service }, new[] { wrong });

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.SetBuildUnitCode(OrdersId, ApiId, code));
  }

  [Fact]
  public void SetBuildUnitCode_LinkWithRollUpOnlyPattern_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    LinkEnd source = CodeEnd(ApiId, service);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForBuildUnit(OrdersId, CoreId), CodeKey.Parse("T:Core.Store"));
    Integration references = new Integration(source, IntegrationCatalog.ReferrerId, target, IntegrationCatalog.ReferencedId, IntegrationCatalog.ReferencesId);
    BuildUnitCode code = new BuildUnitCode(GeneratedAt, null, new[] { service }, new[] { references });

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.SetBuildUnitCode(OrdersId, ApiId, code));

    // Then
    Assert.Equal(SoftwareSystem.RollUpOnlyReason, exception.Message);
  }

  [Fact]
  public void SetBuildUnitCode_PointNotAllowedOnMember_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode save = MemberNode("M:Orders.Service.Save", service);
    LinkEnd source = CodeEnd(ApiId, save);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, CodeOwner.ForBuildUnit(OrdersId, CoreId), CodeKey.Parse("T:Core.Base"));
    Integration inherits = new Integration(source, IntegrationCatalog.DerivedId, target, IntegrationCatalog.BaseId, IntegrationCatalog.InheritsId);
    BuildUnitCode code = new BuildUnitCode(GeneratedAt, null, new[] { service, save }, new[] { inherits });

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.SetBuildUnitCode(OrdersId, ApiId, code));
  }

  [Fact]
  public void SetBuildUnitCode_SelfCall_IsAllowed()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode countdown = MemberNode("M:Orders.Service.Countdown", service);
    LinkEnd end = CodeEnd(ApiId, countdown);
    Integration selfCall = new Integration(end, IntegrationCatalog.ReferenceId, end, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
    BuildUnitCode code = new BuildUnitCode(GeneratedAt, null, new[] { service, countdown }, new[] { selfCall });

    // When
    system.SetBuildUnitCode(OrdersId, ApiId, code);

    // Then
    Assert.Single(BuildUnitOf(system, ApiId).Code!.Links);
  }

  [Fact]
  public void SetBuildUnitCode_FarEndMissing_IsAllowed()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode save = MemberNode("M:Orders.Service.Save", service);
    Integration call = Calls(ApiId, save, CoreId, "M:Core.Gone.Never");
    BuildUnitCode code = new BuildUnitCode(GeneratedAt, null, new[] { service, save }, new[] { call });

    // When
    system.SetBuildUnitCode(OrdersId, ApiId, code);

    // Then
    Assert.Single(BuildUnitOf(system, ApiId).Code!.Links);
  }

  [Fact]
  public void SetBuildUnitCode_SamePairTwice_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode save = MemberNode("M:Orders.Service.Save", service);
    Integration call = Calls(ApiId, save, CoreId, "M:Core.Store.Write");
    BuildUnitCode code = new BuildUnitCode(GeneratedAt, null, new[] { service, save }, new[] { call, call });

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.SetBuildUnitCode(OrdersId, ApiId, code));

    // Then
    Assert.Equal(SoftwareSystem.AlreadyLinkedReason, exception.Message);
  }

  [Fact]
  public void SetBuildUnitCodeProblem_KeepsEarlierNodes()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, new[] { service }, Array.Empty<Integration>()));

    // When
    system.SetBuildUnitCodeProblem(OrdersId, ApiId, "There's no project file.");

    // Then
    BuildUnitCode code = BuildUnitOf(system, ApiId).Code!;
    Assert.Equal("There's no project file.", code.CodeProblem);
    Assert.Equal(GeneratedAt, code.LastGeneratedAt);
    Assert.Single(code.Nodes);
  }

  [Fact]
  public void SetBuildUnitCodeProblem_NeverGenerated_HasNoTime()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();

    // When
    system.SetBuildUnitCodeProblem(OrdersId, ApiId, "There's no project file.");

    // Then
    BuildUnitCode code = BuildUnitOf(system, ApiId).Code!;
    Assert.Null(code.LastGeneratedAt);
    Assert.Empty(code.Nodes);
  }

  internal static SoftwareSystem SystemWithApiAndCore()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null);
    system.AddBuildUnit(OrdersId, CoreId, "Orders Core", null, null);
    return system;
  }

  internal static BuildUnit BuildUnitOf(SoftwareSystem system, ItemId id)
  {
    return system.Components.SelectMany(component => component.BuildUnits).Single(buildUnit => buildUnit.Id == id);
  }

  internal static CodeNode TypeNode(string key)
  {
    return new CodeNode(CodeKey.Parse(key), CodeNodeKind.Type, "«class»", key, null, null);
  }

  internal static CodeNode MemberNode(string key, CodeNode type)
  {
    return new CodeNode(CodeKey.Parse(key), CodeNodeKind.Member, "«method»", key, type.Key, type.Key);
  }

  internal static LinkEnd CodeEnd(ItemId buildUnitId, CodeNode node)
  {
    ItemKind kind = node.Kind == CodeNodeKind.Type ? ItemKind.Type : ItemKind.Member;
    return LinkEnd.ForCode(kind, CodeOwner.ForBuildUnit(OrdersId, buildUnitId), node.Key);
  }

  internal static Integration Calls(ItemId sourceBuildUnitId, CodeNode source, ItemId targetBuildUnitId, string targetKey)
  {
    LinkEnd sourceEnd = CodeEnd(sourceBuildUnitId, source);
    LinkEnd targetEnd = LinkEnd.ForCode(ItemKind.Member, CodeOwner.ForBuildUnit(OrdersId, targetBuildUnitId), CodeKey.Parse(targetKey));
    return new Integration(sourceEnd, IntegrationCatalog.ReferenceId, targetEnd, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
  }

  [Fact]
  public void ReplaceCodeSourceReferences_ReplacesOnlyFromCodeLinks()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    system.AddBuildUnit(OrdersId, ItemId.Parse("data"), "Orders Data", null, null);
    LinkEnd api = LinkEnd.ForBuildUnit(OrdersId, ApiId);
    LinkEnd core = LinkEnd.ForBuildUnit(OrdersId, CoreId);
    LinkEnd data = LinkEnd.ForBuildUnit(OrdersId, ItemId.Parse("data"));
    Integration packageLink = new Integration(api, IntegrationCatalog.PackageManagerId, data, IntegrationCatalog.PackageId, IntegrationCatalog.PackageReferenceId);
    system.AddIntegration(packageLink);
    system.ReplaceCodeSourceReferences(api, new[] { core });

    // When
    system.ReplaceCodeSourceReferences(api, new[] { data });

    // Then
    Assert.Contains(packageLink, system.Integrations);
    Integration fromCode = Assert.Single(system.Integrations, integration => integration.IsFromCode);
    Assert.Equal(data, fromCode.Target);
    Assert.Equal(IntegrationCatalog.SourceReferenceId, fromCode.SourcePointId);
  }

  [Fact]
  public void ReplaceCodeSourceReferences_SkipsPairLinkedByHand()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    LinkEnd api = LinkEnd.ForBuildUnit(OrdersId, ApiId);
    LinkEnd core = LinkEnd.ForBuildUnit(OrdersId, CoreId);
    Integration handMade = new Integration(api, IntegrationCatalog.SourceReferenceId, core, IntegrationCatalog.SourceCodeId, IntegrationCatalog.PackageReferenceId);
    system.AddIntegration(handMade);

    // When
    system.ReplaceCodeSourceReferences(api, new[] { core });

    // Then
    Integration only = Assert.Single(system.Integrations);
    Assert.False(only.IsFromCode);
  }

  [Fact]
  public void ReplaceCodeSourceReferences_AllowsOtherComponent()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    system.AddComponent(BillingId, "Billing", null);
    system.AddBuildUnit(BillingId, ItemId.Parse("shared"), "Shared", null, null);
    LinkEnd api = LinkEnd.ForBuildUnit(OrdersId, ApiId);
    LinkEnd shared = LinkEnd.ForBuildUnit(BillingId, ItemId.Parse("shared"));

    // When
    system.ReplaceCodeSourceReferences(api, new[] { shared });

    // Then
    Integration fromCode = Assert.Single(system.Integrations);
    Assert.True(fromCode.IsFromCode);
    Assert.Equal(shared, fromCode.Target);
  }

  [Fact]
  public void BuildUnitWithCodePath_FindsItInAnyComponent()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodePath codePath = CodePath.Parse("src/Shared/Shared.csproj");
    system.AddComponent(BillingId, "Billing", null);
    system.AddBuildUnit(BillingId, ItemId.Parse("shared"), "Shared", null, codePath);

    // When
    BuildUnit? found = system.BuildUnitWithCodePath(CodePath.Parse("src/Shared/Shared.csproj"));
    BuildUnit? missing = system.BuildUnitWithCodePath(CodePath.Parse("src/Other/Other.csproj"));

    // Then
    Assert.Equal(ItemId.Parse("shared"), found?.Id);
    Assert.Null(missing);
  }

  [Fact]
  public void EditBuildUnit_NewId_RePointsCodeLinksIntoIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode save = MemberNode("M:Orders.Service.Save", service);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, new[] { service, save }, new[] { Calls(ApiId, save, CoreId, "M:Core.Store.Write") }));
    ItemId newId = ItemId.Parse("domain");

    // When
    system.EditBuildUnit(OrdersId, CoreId, newId, "Orders Domain", null, null);

    // Then
    Integration call = Assert.Single(BuildUnitOf(system, ApiId).Code!.Links);
    Assert.Equal(CodeOwner.ForBuildUnit(OrdersId, newId), call.Target.CodeOwner);
  }

  [Fact]
  public void EditBuildUnit_NewId_RePointsItsOwnCodeLinks()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode save = MemberNode("M:Orders.Service.Save", service);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, new[] { service, save }, new[] { Calls(ApiId, save, CoreId, "M:Core.Store.Write") }));
    ItemId newId = ItemId.Parse("web");

    // When
    system.EditBuildUnit(OrdersId, ApiId, newId, "Orders Web", null, null);

    // Then
    BuildUnit web = BuildUnitOf(system, newId);
    Integration call = Assert.Single(web.Code!.Links);
    Assert.Equal(CodeOwner.ForBuildUnit(OrdersId, newId), call.Source.CodeOwner);
    Assert.Equal(2, web.Code.Nodes.Count);
  }

  [Fact]
  public void EditComponent_NewId_RePointsCodeLinks()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode save = MemberNode("M:Orders.Service.Save", service);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, new[] { service, save }, new[] { Calls(ApiId, save, CoreId, "M:Core.Store.Write") }));
    ItemId newId = ItemId.Parse("sales");

    // When
    system.EditComponent(OrdersId, newId, "Sales", null);

    // Then
    Integration call = Assert.Single(BuildUnitOf(system, ApiId).Code!.Links);
    Assert.Equal(CodeOwner.ForBuildUnit(newId, ApiId), call.Source.CodeOwner);
    Assert.Equal(CodeOwner.ForBuildUnit(newId, CoreId), call.Target.CodeOwner);
  }

  [Fact]
  public void RemoveBuildUnit_KeepsOtherBuildUnitsCodeLinksIntoIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiAndCore();
    CodeNode service = TypeNode("T:Orders.Service");
    CodeNode save = MemberNode("M:Orders.Service.Save", service);
    Integration call = Calls(ApiId, save, CoreId, "M:Core.Store.Write");
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, new[] { service, save }, new[] { call }));

    // When
    system.RemoveBuildUnit(OrdersId, CoreId);

    // Then
    Assert.Equal(call, Assert.Single(BuildUnitOf(system, ApiId).Code!.Links));
  }
}
