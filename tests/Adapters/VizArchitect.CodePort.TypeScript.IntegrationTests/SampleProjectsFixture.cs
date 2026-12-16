using System.Diagnostics;

namespace VizArchitect.CodePort.TypeScript.IntegrationTests;

/// <summary>
/// The sample TypeScript projects in <c>TestProjects/</c>, copied next to the tests, with each
/// sample's packages installed once per test run (<c>npm ci</c> wherever a sample has a
/// <c>package-lock.json</c>) so the adapter can read them like any user's project. A sample with no
/// lock file is never installed, on purpose.
/// </summary>
public sealed class SampleProjectsFixture : IAsyncLifetime
{
  private const string TestProjectsFolderName = "TestProjects";
  private const string LockFileName = "package-lock.json";
  private const string PackagesFolderName = "node_modules";

  /// <summary>The folder holding the sample projects.</summary>
  public string RootPath { get; } = Path.Combine(AppContext.BaseDirectory, TestProjectsFolderName);

  /// <summary>The full path of a sample's file or folder, given its path inside <c>TestProjects/</c>.</summary>
  public string PathOf(string relativePath)
  {
    string[] parts = relativePath.Split('/');
    return Path.Combine(RootPath, Path.Combine(parts));
  }

  /// <inheritdoc />
  public async ValueTask InitializeAsync()
  {
    foreach (string lockFile in LockFilesOfSamples())
    {
      await Install(Path.GetDirectoryName(lockFile)!);
    }
  }

  /// <inheritdoc />
  public ValueTask DisposeAsync() => ValueTask.CompletedTask;

  // Every sample's lock file, but none inside installed packages.
  private IEnumerable<string> LockFilesOfSamples()
  {
    return Directory
      .EnumerateFiles(RootPath, LockFileName, SearchOption.AllDirectories)
      .Where(path => !path.Split(Path.DirectorySeparatorChar).Contains(PackagesFolderName))
      .Order(StringComparer.Ordinal);
  }

  private static async Task Install(string sampleFolder)
  {
    ProcessStartInfo startInfo = new ProcessStartInfo("npm");
    startInfo.ArgumentList.Add("ci");
    startInfo.ArgumentList.Add("--ignore-scripts");
    startInfo.ArgumentList.Add("--no-audit");
    startInfo.ArgumentList.Add("--no-fund");
    startInfo.ArgumentList.Add("--prefer-offline");
    startInfo.WorkingDirectory = sampleFolder;
    startInfo.RedirectStandardOutput = true;
    startInfo.RedirectStandardError = true;

    using Process process = Process.Start(startInfo)!;
    Task<string> output = process.StandardOutput.ReadToEndAsync();
    string errors = await process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    if (process.ExitCode != 0)
    {
      throw new InvalidOperationException($"npm ci failed in {sampleFolder}:\n{await output}\n{errors}");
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
