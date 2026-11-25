using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class CodePathTests
{
  [Theory]
  [InlineData("src/Api/Api.csproj", "src/Api/Api.csproj")]
  [InlineData("src\\Api\\Api.csproj", "src/Api/Api.csproj")]
  [InlineData("./src/Api/", "src/Api")]
  [InlineData("src/Old/../Api", "src/Api")]
  public void Parse_KeepsARelativePathWithForwardSlashes(string text, string expected)
  {
    // When
    CodePath codePath = CodePath.Parse(text);

    // Then
    Assert.Equal(expected, codePath.Value);
  }

  [Theory]
  [InlineData("/home/me/code/src")]
  [InlineData("C:\\code\\src")]
  [InlineData("\\\\server\\share\\src")]
  public void Parse_RefusesARootedPath(string text)
  {
    // When / Then
    Assert.Throws<DomainRuleException>(() => CodePath.Parse(text));
  }

  [Theory]
  [InlineData("../other")]
  [InlineData("a/../../other")]
  [InlineData("..")]
  public void Parse_RefusesAPathThatLeavesTheCodeLocation(string text)
  {
    // When / Then
    Assert.Throws<DomainRuleException>(() => CodePath.Parse(text));
  }

  [Theory]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData(".")]
  public void Parse_RefusesABlankPath(string text)
  {
    // When / Then
    Assert.Throws<DomainRuleException>(() => CodePath.Parse(text));
  }
}
