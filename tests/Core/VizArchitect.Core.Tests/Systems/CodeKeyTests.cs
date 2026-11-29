using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class CodeKeyTests
{
  [Theory]
  [InlineData("")]
  [InlineData("   ")]
  public void Parse_Blank_ThrowsDomainRuleException(string text)
  {
    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => CodeKey.Parse(text));

    // Then
    Assert.False(string.IsNullOrWhiteSpace(exception.Message));
  }

  [Fact]
  public void Parse_TrimsAndKeepsTheText()
  {
    // When
    CodeKey key = CodeKey.Parse(" M:Orders.A.B() ");

    // Then
    Assert.Equal("M:Orders.A.B()", key.Value);
    Assert.Equal("M:Orders.A.B()", key.ToString());
  }
}
