using System.Diagnostics;

namespace VizArchitect.CodePort.Net.IntegrationTests;

/// <summary>
/// The sample C# projects in <c>TestProjects/</c>, copied next to the tests and restored once per
/// test run so the adapter can load them like any user's project.
/// </summary>
public sealed class SampleProjectsFixture : IAsyncLifetime
{
  private const string TestProjectsFolderName = "TestProjects";

  private static readonly string[] ProjectsToRestore =
  {
    "TypesAndMembers/TypesAndMembers.csproj",
    "Groupings/Groupings.csproj",
    "PartialTypes/PartialTypes.csproj",
    "Calls/Calls.csproj",
    "CallsThroughPrivate/CallsThroughPrivate.csproj",
    "Inheritance/Inheritance.csproj",
    "ProjectReferences/App/App.csproj",
    "PackageReferences/PackageReferences.csproj",
    "WarningsAsErrors/WarningsAsErrors.csproj",
    "ErrorWhileLoading/ErrorWhileLoading.csproj",
    "PlannedOverloads/PlannedOverloads.csproj",
    "Flows/Flows.csproj",
  };

  /// <summary>The folder holding the sample projects.</summary>
  public string RootPath { get; } = Path.Combine(AppContext.BaseDirectory, TestProjectsFolderName);

  /// <summary>The full path of a sample project file, given its path inside <c>TestProjects/</c>.</summary>
  public string PathOf(string relativePath)
  {
    string[] parts = relativePath.Split('/');
    return Path.Combine(RootPath, Path.Combine(parts));
  }

  /// <inheritdoc />
  public async ValueTask InitializeAsync()
  {
    foreach (string project in ProjectsToRestore)
    {
      await Restore(PathOf(project));
    }
  }

  /// <inheritdoc />
  public ValueTask DisposeAsync() => ValueTask.CompletedTask;

  private static async Task Restore(string projectPath)
  {
    ProcessStartInfo startInfo = new ProcessStartInfo("dotnet");
    startInfo.ArgumentList.Add("restore");
    startInfo.ArgumentList.Add(projectPath);
    startInfo.RedirectStandardOutput = true;
    startInfo.RedirectStandardError = true;

    using Process process = Process.Start(startInfo)!;
    string output = await process.StandardOutput.ReadToEndAsync();
    await process.WaitForExitAsync();
    if (process.ExitCode != 0)
    {
      throw new InvalidOperationException($"dotnet restore failed for {projectPath}:\n{output}");
    }
  }
}

/// <summary>
/// Shares one <see cref="SampleProjectsFixture"/> between every adapter test class.
/// </summary>
[CollectionDefinition(Name)]
public sealed class SampleProjectsCollection : ICollectionFixture<SampleProjectsFixture>
{
  /// <summary>The collection's name.</summary>
  public const string Name = "Sample projects";
}
