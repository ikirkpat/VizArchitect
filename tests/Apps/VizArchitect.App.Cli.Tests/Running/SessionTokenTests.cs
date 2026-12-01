using VizArchitect.App.Cli.Running;

namespace VizArchitect.App.Cli.Tests.Running;

public class SessionTokenTests
{
  [Fact]
  public void From_PrefersTheOptionThenTheEnvironmentVariable()
  {
    // Given
    Dictionary<string, string> environment = new Dictionary<string, string>
    {
      [SessionToken.EnvironmentVariable] = "from-environment",
    };

    string? Lookup(string name) => environment.GetValueOrDefault(name);
    string? Nothing(string name) => null;

    // When
    string? fromOption = SessionToken.From("from-option", Lookup);
    string? fromEnvironment = SessionToken.From(null, Lookup);
    string? none = SessionToken.From(null, Nothing);

    // Then
    Assert.Equal("from-option", fromOption);
    Assert.Equal("from-environment", fromEnvironment);
    Assert.Null(none);
  }
}
