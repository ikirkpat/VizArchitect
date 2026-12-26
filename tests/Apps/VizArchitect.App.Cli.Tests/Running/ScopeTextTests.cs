using VizArchitect.App.Cli.Running;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Running;

public class ScopeTextTests
{
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId ShopId = ItemId.Parse("shop");

  [Fact]
  public void Parse_ReadsEveryScopeForm_AndRefusesOthers()
  {
    // Given
    CodeOwnerRef buildUnit = CodeOwnerRef.ForBuildUnit(CoreId, ApiId);
    CodeOwnerRef package = CodeOwnerRef.ForPackage("serilog@4.0.0");

    // When
    CodeScopeRef system = ScopeText.ParseScope("system");
    CodeScopeRef component = ScopeText.ParseScope("component:core");
    CodeScopeRef buildUnitScope = ScopeText.ParseScope("build-unit:core/api");
    CodeScopeRef packageScope = ScopeText.ParseScope("package:serilog@4.0.0");
    CodeScopeRef nodeScope = ScopeText.ParseScope("node:build-unit:core/api#N:Shop.Orders");
    CodeBoxRef packageNode = ScopeText.ParseBox("node:package:serilog@4.0.0#T:Serilog.Log");

    // Then
    Assert.Equal(CodeScopeRef.ForSystem(), system);
    Assert.Equal(CodeScopeRef.ForComponent(CoreId), component);
    Assert.Equal(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(buildUnit)), buildUnitScope);
    Assert.Equal(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(package)), packageScope);
    Assert.Equal(CodeScopeRef.ForBox(CodeBoxRef.ForNode(buildUnit, CodeKey.Parse("N:Shop.Orders"))), nodeScope);
    Assert.Equal(CodeBoxRef.ForNode(package, CodeKey.Parse("T:Serilog.Log")), packageNode);
    Assert.Equal("node:build-unit:core/api#N:Shop.Orders", ScopeText.Format(nodeScope));
    Assert.Equal("component:core", ScopeText.Format(component));
    Assert.Throws<FormatException>(() => ScopeText.ParseScope("everything"));
    Assert.Throws<FormatException>(() => ScopeText.ParseScope("build-unit:core"));
    Assert.Throws<FormatException>(() => ScopeText.ParseScope("node:system#N:Shop"));
    Assert.Throws<FormatException>(() => ScopeText.ParseBox("system"));
  }

  [Fact]
  public void Parse_ReadsTheWorldAndARegion_AndWritesThemBack()
  {
    // Given
    CodeBoxRef region = CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(ItemId.Parse("back-end")));

    // When
    CodeScopeRef world = ScopeText.ParseScope("world");
    CodeScopeRef regionScope = ScopeText.ParseScope("region:back-end");

    // Then
    Assert.Equal(CodeScopeRef.ForWorld(), world);
    Assert.Equal(CodeScopeRef.ForBox(region), regionScope);
    Assert.Equal("world", ScopeText.Format(world));
    Assert.Equal("region:back-end", ScopeText.Format(regionScope));
  }

  [Fact]
  public void ParseLinkEnd_ANodeForm_GivesACodeEnd()
  {
    // Given
    ItemId systemId = ItemId.Parse("shop");
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(CoreId, ApiId);
    CodeKey cart = CodeKey.Parse("T:Shop.Cart");
    List<CodeBoxRef> asked = new List<CodeBoxRef>();

    // When
    LinkEndRef end = ScopeText.ParseLinkEnd("node:build-unit:core/api#T:Shop.Cart", systemId, node =>
    {
      asked.Add(node);
      return ItemKind.Type;
    });

    // Then
    Assert.Equal(LinkEndRef.ForCode(ItemKind.Type, api, cart), end);
    Assert.Equal(new[] { CodeBoxRef.ForNode(api, cart) }, asked);
    Assert.Equal("node:build-unit:core/api#T:Shop.Cart", ScopeText.Format(end));
  }

  [Fact]
  public void Format_PackageGroupAndMembershipItems()
  {
    // Given
    PlanItemRef group = PlanItemRef.ForPackageGroup(ItemId.Parse("logging"));
    PlanItemRef membership = PlanItemRef.ForPackageMembership("NLog");

    // When
    string groupText = ScopeText.Format(group);
    string membershipText = ScopeText.Format(membership);

    // Then
    Assert.Equal("package-group:logging", groupText);
    Assert.Equal("package-in-group:NLog", membershipText);
  }

  [Fact]
  public void NoteTarget_LineText_ReadsPatternAndEnds()
  {
    // Given
    string text = "line:rest-api:component:orders->component:billing";

    // When
    NoteTargetRef target = ScopeText.NoteTargetOf(text, ShopId, box => ItemKind.Type);

    // Then
    PlanItemRef orders = PlanItemRef.ForComponent(ItemId.Parse("orders"));
    PlanItemRef billing = PlanItemRef.ForComponent(ItemId.Parse("billing"));
    Assert.Equal(NoteTargetRef.ForLine(new NoteLineRef(orders, billing, ItemId.Parse("rest-api"))), target);
    Assert.Equal(text, ScopeText.Format(target));
  }

  [Fact]
  public void NoteTarget_BoxText_ReadsAPlanItemRef()
  {
    // Given
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(CoreId, ApiId);

    // When
    NoteTargetRef buildUnit = ScopeText.NoteTargetOf("build-unit:core/api", ShopId, box => ItemKind.Type);
    NoteTargetRef node = ScopeText.NoteTargetOf("node:build-unit:core/api#T:Shop.Cart", ShopId, box => ItemKind.Type);
    NoteTargetRef system = ScopeText.NoteTargetOf("system", ShopId, box => ItemKind.Type);
    NoteTargetRef external = ScopeText.NoteTargetOf("external-system:stripe", ShopId, box => ItemKind.Type);
    NoteTargetRef group = ScopeText.NoteTargetOf("package-group:logging", ShopId, box => ItemKind.Type);
    NoteTargetRef step = ScopeText.NoteTargetOf("node:build-unit:core/api#M:Shop.Run step s1", ShopId, box => ItemKind.Member);

    // Then
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForBuildUnit(CoreId, ApiId)), buildUnit);
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForBox(ItemKind.Type, CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Cart")))), node);
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForSystem(ShopId)), system);
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForExternalSystem(ItemId.Parse("stripe"))), external);
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForPackageGroup(ItemId.Parse("logging"))), group);
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForFlowStep(CodeBoxRef.ForNode(api, CodeKey.Parse("M:Shop.Run")), "s1")), step);
  }

  [Theory]
  [InlineData("line:rest-api:component:orders")]
  [InlineData("line:component:orders->component:billing")]
  [InlineData("everything")]
  public void NoteTarget_BadLine_IsAUsageError(string text)
  {
    // When
    void Read() => ScopeText.NoteTargetOf(text, ShopId, box => ItemKind.Type);

    // Then
    Assert.Throws<FormatException>(Read);
  }

  [Fact]
  public void AnExternalSystem_IsABoxButNotAScope()
  {
    // Given
    string text = "external-system:stripe";

    // When
    CodeBoxRef box = ScopeText.ParseBox(text);
    void ReadScope() => ScopeText.ParseScope(text);

    // Then
    Assert.Equal(CodeBoxRef.ForOwner(CodeOwnerRef.ForExternalSystem(ItemId.Parse("stripe"))), box);
    Assert.Equal(text, ScopeText.Format(box));
    Assert.Throws<FormatException>(ReadScope);
  }

  [Fact]
  public void RegionLinkEnd_ReadsAndWritesTheSameText()
  {
    // When
    LinkEndRef end = ScopeText.ParseLinkEnd("region:domain", ShopId, node => ItemKind.Type);

    // Then
    Assert.Equal(LinkEndRef.ForRegion(ItemId.Parse("domain")), end);
    Assert.Equal("region:domain", ScopeText.Format(end));
  }
}
