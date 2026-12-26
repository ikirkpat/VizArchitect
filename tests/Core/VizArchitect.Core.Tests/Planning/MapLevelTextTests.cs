using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning;

public class MapLevelTextTests
{
  [Theory]
  [InlineData("world")]
  [InlineData("system")]
  [InlineData("component:orders")]
  [InlineData("build-unit:orders/api")]
  [InlineData("build-unit:orders/api#T:Shop.Order.Item")]
  [InlineData("package:serilog@3.1.1#N:Serilog")]
  [InlineData("package-group:logging")]
  [InlineData("region:domain")]
  public void Parse_ThenOf_GivesTheSameText(string text)
  {
    // When
    MapLevelKey level = MapLevelText.Parse(text);

    // Then
    Assert.Equal(text, MapLevelText.Of(level));
  }

  [Theory]
  [InlineData("somewhere")]
  [InlineData("build-unit:orders")]
  public void Parse_TextThatNamesNoLevel_IsRefused(string text)
  {
    // When / Then
    DomainRuleException refusal = Assert.Throws<DomainRuleException>(() => MapLevelText.Parse(text));
    Assert.Contains(text, refusal.Message);
  }
}
