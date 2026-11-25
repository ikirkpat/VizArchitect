using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class ItemNameTests
{
  [Fact]
  public void IsSame_IgnoresCapitalLetters()
  {
    // When
    bool isSame = ItemName.IsSame("Orders API", "orders api");

    // Then
    Assert.True(isSame);
  }

  [Theory]
  [InlineData("")]
  [InlineData("   ")]
  public void RequireValid_RejectsBlankName(string name)
  {
    // When / Then
    Assert.Throws<DomainRuleException>(() => ItemName.RequireValid(name));
  }
}
