using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class RegionColorTests
{
  [Fact]
  public void Parse_TakesSixHexDigitsAndRefusesAnythingElse()
  {
    // When
    RegionColor color = RegionColor.Parse("#A1b2C3");

    // Then
    Assert.Equal("#A1B2C3", color.Value);
    Assert.Equal(RegionColor.Parse("#a1b2c3"), color);
    Assert.All(
      new[] { "", "A1B2C3", "#FFF", "#A1B2C3D4", "#GGGGGG", "red", "#A1B2C3\n" },
      text => Assert.Throws<DomainRuleException>(() => RegionColor.Parse(text)));
  }
}
