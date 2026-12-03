using VizArchitect.App.Cli.Running;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Running;

public class ScopeTextTests
{
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly ItemId ApiId = ItemId.Parse("api");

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
}
