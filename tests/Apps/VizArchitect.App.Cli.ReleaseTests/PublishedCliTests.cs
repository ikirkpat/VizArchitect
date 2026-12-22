using System.Text.Json;

namespace VizArchitect.App.Cli.ReleaseTests;

/// <summary>
/// The command-line app as it ships: built by
/// <c>builders/assets/build-binaries.sh</c> for <c>linux-x64</c>, then run from its publish folder.
/// Running from source can't catch a publish that leaves out files the app needs, so this test
/// publishes first. A publish takes about a minute, and the test runs the Linux build, so run it
/// on Linux with <c>-- xUnit.Explicit=only</c>.
/// </summary>
[Trait("Category", "Release")]
public class PublishedCliTests
{
  private const string SolutionFileName = "VizArchitect.sln";
  private const string BuildScript = "builders/assets/build-binaries.sh";
  private const string LinuxRuntime = "linux-x64";
  private const string LinuxOnlyReason = "The test publishes and runs the linux-x64 build.";
  private const string CliBuildTarget = "cli";
  private const string PublishedCliPath = "bld/linux-x64/cli/vizarchitect";
  private const string SystemFolderName = "system";
  private const string MachineFolderName = "machine";
  private const string SampleFolderName = "TestProjects";
  private const string SampleProjectPath = "Hello/Hello.csproj";
  private const string ComponentId = "app";
  private const string BuildUnitId = "hello";
  private const string TypeScriptSamplePath = "TypeScriptSample";
  private const string TypeScriptBuildUnitId = "greeting";
  private const string TypeScriptFunctionName = "greet";

  [Fact(Explicit = true)]
  public async Task PublishedCli_ReadsASampleProject()
  {
    // Given
    Assert.SkipUnless(OperatingSystem.IsLinux(), LinuxOnlyReason);
    string repoRoot = RepoRoot();
    string cli = Path.Combine(repoRoot, PublishedCliPath);
    string sampleFolder = Path.Combine(AppContext.BaseDirectory, SampleFolderName);
    await RunOrFail("bash", repoRoot, BuildScript, LinuxRuntime, CliBuildTarget);
    await RunOrFail("dotnet", sampleFolder, "restore", SampleProjectPath);
    DirectoryInfo testFolder = Directory.CreateTempSubdirectory();
    DirectoryInfo systemFolder = testFolder.CreateSubdirectory(SystemFolderName);

    try
    {
      await RunCliOrFail(cli, systemFolder, "system", "create", systemFolder.FullName, "--id", "demo", "--name", "Demo");
      await RunCliOrFail(cli, systemFolder, "code-location", "set", sampleFolder, "--shared");
      await RunCliOrFail(cli, systemFolder, "component", "add", ComponentId, "--name", "App");
      await RunCliOrFail(cli, systemFolder, "build-unit", "add", ComponentId, BuildUnitId, "--name", "Hello", "--code-path", SampleProjectPath, "--adapter", "csharp");

      // When
      string buildUnitRef = $"build-unit:{ComponentId}/{BuildUnitId}";
      ProcessResult generate = await RunCli(cli, systemFolder, "code", "generate", buildUnitRef);

      // Then
      Assert.True(generate.ExitCode == 0, generate.Output);
      JsonElement buildUnit = FirstBuildUnit(generate.StandardOutput);
      Assert.False(buildUnit.TryGetProperty("codeProblem", out JsonElement problem), problem.ToString());
      Assert.True(buildUnit.TryGetProperty("lastGeneratedAt", out _), generate.Output);
      Assert.Contains("[0/1] Hello · Loading project…", generate.StandardError);
    }
    finally
    {
      testFolder.Delete(true);
    }
  }

  [Fact(Explicit = true)]
  public async Task PublishedCli_ReadsATypeScriptProject()
  {
    // Given
    Assert.SkipUnless(OperatingSystem.IsLinux(), LinuxOnlyReason);
    string repoRoot = RepoRoot();
    string cli = Path.Combine(repoRoot, PublishedCliPath);
    string sampleFolder = Path.Combine(AppContext.BaseDirectory, SampleFolderName);
    string typeScriptSample = Path.Combine(sampleFolder, TypeScriptSamplePath);
    await RunOrFail("bash", repoRoot, BuildScript, LinuxRuntime, CliBuildTarget);
    await RunOrFail("npm", typeScriptSample, "ci", "--ignore-scripts", "--no-audit", "--no-fund");
    DirectoryInfo testFolder = Directory.CreateTempSubdirectory();
    DirectoryInfo systemFolder = testFolder.CreateSubdirectory(SystemFolderName);

    try
    {
      await RunCliOrFail(cli, systemFolder, "system", "create", systemFolder.FullName, "--id", "demo", "--name", "Demo");
      await RunCliOrFail(cli, systemFolder, "code-location", "set", sampleFolder, "--shared");
      await RunCliOrFail(cli, systemFolder, "component", "add", ComponentId, "--name", "App");
      await RunCliOrFail(cli, systemFolder, "build-unit", "add", ComponentId, TypeScriptBuildUnitId, "--name", "Greeting", "--code-path", TypeScriptSamplePath, "--adapter", "typescript");
      string buildUnitRef = $"build-unit:{ComponentId}/{TypeScriptBuildUnitId}";

      // When
      ProcessResult generate = await RunCli(cli, systemFolder, "code", "generate", buildUnitRef);
      ProcessResult find = await RunCli(cli, systemFolder, "find", TypeScriptFunctionName, "--everywhere");

      // Then
      Assert.True(generate.ExitCode == 0, generate.Output);
      JsonElement buildUnit = FirstBuildUnit(generate.StandardOutput);
      Assert.False(buildUnit.TryGetProperty("codeProblem", out JsonElement problem), problem.ToString());
      Assert.Contains(FoundNames(find.StandardOutput), name => name.StartsWith(TypeScriptFunctionName, StringComparison.Ordinal));
    }
    finally
    {
      testFolder.Delete(true);
    }
  }

  // The repo root is the nearest folder above the test's output that holds the solution file.
  private static string RepoRoot()
  {
    DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
    while (folder is not null && !File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
    {
      folder = folder.Parent;
    }

    Assert.NotNull(folder);
    return folder.FullName;
  }

  // Runs the published app in the system folder, with the user's own data and settings folders
  // beside it, so the test leaves nothing on the machine.
  private static Task<ProcessResult> RunCli(string cli, DirectoryInfo systemFolder, params string[] arguments)
  {
    string machineFolder = Path.Combine(systemFolder.Parent!.FullName, MachineFolderName);
    Dictionary<string, string> environment = new Dictionary<string, string>
    {
      ["XDG_DATA_HOME"] = machineFolder,
      ["XDG_CONFIG_HOME"] = machineFolder,
    };
    return ProcessRunner.Run(cli, systemFolder.FullName, environment, arguments);
  }

  private static async Task RunCliOrFail(string cli, DirectoryInfo systemFolder, params string[] arguments)
  {
    ProcessResult result = await RunCli(cli, systemFolder, arguments);
    RequireSuccess(result, cli, arguments);
  }

  private static async Task RunOrFail(string fileName, string workingDirectory, params string[] arguments)
  {
    ProcessResult result = await ProcessRunner.Run(fileName, workingDirectory, arguments);
    RequireSuccess(result, fileName, arguments);
  }

  private static void RequireSuccess(ProcessResult result, string fileName, string[] arguments)
  {
    string command = $"{fileName} {string.Join(' ', arguments)}";
    Assert.True(result.ExitCode == 0, $"{command} exited with {result.ExitCode}:\n{result.Output}");
  }

  private static IReadOnlyList<string> FoundNames(string answer)
  {
    using JsonDocument document = JsonDocument.Parse(answer);
    JsonElement items = document.RootElement.GetProperty("result").GetProperty("items");
    return items.EnumerateArray().Select(item => item.GetProperty("name").GetString()!).ToList();
  }

  private static JsonElement FirstBuildUnit(string answer)
  {
    using JsonDocument document = JsonDocument.Parse(answer);
    JsonElement buildUnits = document.RootElement.GetProperty("result").GetProperty("buildUnits");
    return buildUnits[0].Clone();
  }
}
