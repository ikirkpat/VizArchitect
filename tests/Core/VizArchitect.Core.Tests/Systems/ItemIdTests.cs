using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class ItemIdTests
{
  [Theory]
  [InlineData("orders-api")]
  [InlineData("a1")]
  [InlineData("shop")]
  public void Parse_AcceptsLowercaseLettersDigitsAndHyphensStartingWithALetter(string text)
  {
    // When
    ItemId id = ItemId.Parse(text);

    // Then
    Assert.Equal(text, id.Value);
  }

  [Theory]
  [InlineData("Orders")]
  [InlineData("orders api")]
  [InlineData("1orders")]
  [InlineData("-orders")]
  [InlineData("")]
  public void Parse_RejectsAnythingElse(string text)
  {
    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => ItemId.Parse(text));

    // Then
    Assert.False(string.IsNullOrWhiteSpace(exception.Message));
  }
}
