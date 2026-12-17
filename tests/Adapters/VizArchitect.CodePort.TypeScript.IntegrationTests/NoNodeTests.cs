using VizArchitect.CodePort;

namespace VizArchitect.CodePort.TypeScript.IntegrationTests;

[Collection(ProcessEnvironmentCollection.Name)]
public class NoNodeTests
{
  private const string PathVariable = "PATH";

  [Fact]
  public async Task Read_WithNoNodeOnPath_ReturnsNoNodeProblem()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string project = Path.Combine(AppContext.BaseDirectory, "TestProjects", "Basic");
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
    Assert.Equal(TypeScriptCodeAdapter.NoNodeProblem, result.Problem);
  }
}
