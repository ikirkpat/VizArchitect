using VizArchitect.App.Cli.Output;
using VizArchitect.App.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Output;

public class OutputMapperSystemTests
{
  private static readonly string ArtifactsFolder = Path.GetFullPath("/artifacts/shop");

  [Fact]
  public void SystemOf_MachineOnly_PrintsTheChoiceAndThisMachinesFolder()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, ArtifactsFolder);
    StringWriter text = new StringWriter();

    // When
    SystemOutput output = OutputMapper.SystemOf(openSystem);
    new AnswerWriter(text).Ok(output, false);

    // Then
    Assert.Equal("machine", output.CodeArtifacts);
    Assert.Equal(ArtifactsFolder, output.CodeArtifactsFolder);
    Assert.Contains("\"codeArtifacts\":\"machine\"", text.ToString().Replace(" ", string.Empty));
  }

  [Fact]
  public void SystemOf_ThisSystemsFiles_LeavesTheFolderOut()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.SystemFiles, null);
    StringWriter text = new StringWriter();

    // When
    SystemOutput output = OutputMapper.SystemOf(openSystem);
    new AnswerWriter(text).Ok(output, false);

    // Then
    Assert.Equal("systemFiles", output.CodeArtifacts);
    Assert.Null(output.CodeArtifactsFolder);
    Assert.DoesNotContain("codeArtifactsFolder", text.ToString());
  }
}
