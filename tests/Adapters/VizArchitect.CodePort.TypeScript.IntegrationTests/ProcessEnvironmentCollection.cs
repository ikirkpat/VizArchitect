namespace VizArchitect.CodePort.TypeScript.IntegrationTests;

/// <summary>
/// Runs tests that change the test process's environment (such as <c>PATH</c>) on their own,
/// after the parallel tests: every test in the process shares the environment, so a change made
/// while others run would leak into them.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ProcessEnvironmentCollection
{
  /// <summary>The collection's name.</summary>
  public const string Name = "Process environment";
}
