using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class CodeTypesTests
{
  [Fact]
  public void ExternalPackage_Key_IsLowerCaseNameAtVersion()
  {
    // When
    ExternalPackage package = new ExternalPackage("Newtonsoft.Json", "13.0.3", false, Array.Empty<CodeNode>());

    // Then
    Assert.Equal("newtonsoft.json@13.0.3", package.Key);
    Assert.Equal("Newtonsoft.Json", package.Name);
    Assert.Equal("13.0.3", package.Version);
  }

  [Fact]
  public void CodeOwner_ForBuildUnit_EqualsSameBuildUnit()
  {
    // Given
    ItemId componentId = ItemId.Parse("shop");
    ItemId buildUnitId = ItemId.Parse("orders");

    // When
    CodeOwner first = CodeOwner.ForBuildUnit(componentId, buildUnitId);
    CodeOwner second = CodeOwner.ForBuildUnit(ItemId.Parse("shop"), ItemId.Parse("orders"));

    // Then
    Assert.Equal(first, second);
    Assert.NotEqual(first, CodeOwner.ForPackage("newtonsoft.json@13.0.3"));
  }

  [Fact]
  public void LinkEnd_ForCode_EqualByOwnerAndKey()
  {
    // Given
    CodeOwner owner = CodeOwner.ForBuildUnit(ItemId.Parse("shop"), ItemId.Parse("orders"));
    CodeKey key = CodeKey.Parse("M:Orders.OrderService.Save");

    // When
    LinkEnd first = LinkEnd.ForCode(ItemKind.Member, owner, key);
    LinkEnd second = LinkEnd.ForCode(ItemKind.Member, owner, CodeKey.Parse("M:Orders.OrderService.Save"));
    LinkEnd other = LinkEnd.ForCode(ItemKind.Member, owner, CodeKey.Parse("M:Orders.OrderService.Load"));

    // Then
    Assert.Equal(first, second);
    Assert.NotEqual(first, other);
    Assert.Equal(owner, first.CodeOwner);
    Assert.Equal(key, first.CodeKey);
  }

  [Theory]
  [InlineData(ItemKind.Type)]
  [InlineData(ItemKind.Member)]
  public void LinkEnd_ForCode_KindIsTypeOrMember(ItemKind kind)
  {
    // Given
    CodeOwner owner = CodeOwner.ForPackage("newtonsoft.json@13.0.3");
    CodeKey key = CodeKey.Parse("T:Newtonsoft.Json.JsonConvert");

    // When
    LinkEnd end = LinkEnd.ForCode(kind, owner, key);

    // Then
    Assert.Equal(kind, end.Kind);
  }

  [Fact]
  public void LinkEnd_ForCode_OtherKind_Throws()
  {
    // Given
    CodeOwner owner = CodeOwner.ForPackage("newtonsoft.json@13.0.3");
    CodeKey key = CodeKey.Parse("T:Newtonsoft.Json.JsonConvert");

    // When
    Assert.Throws<ArgumentException>(() => LinkEnd.ForCode(ItemKind.BuildUnit, owner, key));
  }
}
