using VizArchitect.CodePort;

namespace VizArchitect.CodePort.Net.IntegrationTests;

[Collection(ProcessEnvironmentCollection.Name)]
public class NoDotnetTests
{
  private const string PathVariable = "PATH";
  private const string SampleProject = "Calls.csproj";
  private const string FormatFileName = "{0}";
  private const string FormatReason = "{1}";

  [Fact]
  public async Task Read_NoDotnetOnPath_ReturnsCannotLoadProblem()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    string project = Path.Combine(AppContext.BaseDirectory, "TestProjects", "Calls", SampleProject);
    string? savedPath = Environment.GetEnvironmentVariable(PathVariable);
    DirectoryInfo emptyFolder = Directory.CreateTempSubdirectory();
    CodeReadResult result;

    // When
    try
    {
      Environment.SetEnvironmentVariable(PathVariable, emptyFolder.FullName);
      result = await adapter.Read(project, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);
    }
    finally
    {
      Environment.SetEnvironmentVariable(PathVariable, savedPath);
      emptyFolder.Delete(true);
    }

    // Then
    string format = CSharpCodeAdapter.CannotLoadFormat;
    int reasonAt = format.IndexOf(FormatReason, StringComparison.Ordinal);
    string start = format.Substring(0, reasonAt).Replace(FormatFileName, SampleProject);
    string end = format.Substring(reasonAt + FormatReason.Length);
    Assert.StartsWith(start, result.Problem);
    Assert.EndsWith(end, result.Problem);
    Assert.Empty(result.Nodes);
  }
}
