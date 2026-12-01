using System.Diagnostics;
using VizArchitect.App.Desktop.Launching;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Launching;

public class ProcessCodeEditorLauncherTests
{
  private static readonly string OrderFile = Path.GetFullPath("/code/my shop/src/Order.cs");
  private static readonly CodeSpotDto OrderAtLine12 = new CodeSpotDto(OrderFile, CodePath.Parse("src/Order.cs"), 12, null);
  private static readonly CodeSpotDto OrderWithNoLine = new CodeSpotDto(OrderFile, CodePath.Parse("src/Order.cs"), null, null);

  [Fact]
  public void StartInfoFor_VsCode_GoesToTheFileAndLine()
  {
    // Given
    CodeEditorDto vsCode = new CodeEditorDto(KnownCodeEditors.VsCodeId, null);

    // When
    ProcessStartInfo startInfo = ProcessCodeEditorLauncher.StartInfoFor(OrderAtLine12, vsCode);

    // Then
    Assert.Equal("code", startInfo.FileName);
    Assert.Equal(new[] { "--goto", OrderFile + ":12" }, startInfo.ArgumentList);
    Assert.False(startInfo.UseShellExecute);
  }

  [Fact]
  public void StartInfoFor_Rider_GoesToTheFileAndLine()
  {
    // Given
    CodeEditorDto rider = new CodeEditorDto(KnownCodeEditors.RiderId, null);

    // When
    ProcessStartInfo startInfo = ProcessCodeEditorLauncher.StartInfoFor(OrderAtLine12, rider);

    // Then
    Assert.Equal("rider", startInfo.FileName);
    Assert.Equal(new[] { "--line", "12", OrderFile }, startInfo.ArgumentList);
  }

  [Fact]
  public void StartInfoFor_VisualStudio_OpensTheFile()
  {
    // Given
    CodeEditorDto visualStudio = new CodeEditorDto(KnownCodeEditors.VisualStudioId, null);

    // When
    ProcessStartInfo startInfo = ProcessCodeEditorLauncher.StartInfoFor(OrderAtLine12, visualStudio);

    // Then
    Assert.Equal("devenv", startInfo.FileName);
    Assert.Equal(new[] { "/Edit", OrderFile }, startInfo.ArgumentList);
  }

  [Fact]
  public void StartInfoFor_OtherCommand_ReplacesFileAndLine()
  {
    // Given
    CodeEditorDto other = new CodeEditorDto(KnownCodeEditors.OtherId, "\"/opt/my editor/edit\" --open {file}:{line}");

    // When
    ProcessStartInfo startInfo = ProcessCodeEditorLauncher.StartInfoFor(OrderAtLine12, other);

    // Then
    Assert.Equal("/opt/my editor/edit", startInfo.FileName);
    Assert.Equal(new[] { "--open", OrderFile + ":12" }, startInfo.ArgumentList);
  }

  [Fact]
  public void StartInfoFor_NoLine_LeavesTheLineOut()
  {
    // Given
    CodeEditorDto vsCode = new CodeEditorDto(KnownCodeEditors.VsCodeId, null);
    CodeEditorDto other = new CodeEditorDto(KnownCodeEditors.OtherId, "subl {file}:{line}");

    // When
    ProcessStartInfo vsCodeStart = ProcessCodeEditorLauncher.StartInfoFor(OrderWithNoLine, vsCode);
    ProcessStartInfo otherStart = ProcessCodeEditorLauncher.StartInfoFor(OrderWithNoLine, other);

    // Then
    Assert.Equal(new[] { OrderFile }, vsCodeStart.ArgumentList);
    Assert.Equal(new[] { OrderFile + ":1" }, otherStart.ArgumentList);
  }

  [Fact]
  public void StartInfoFor_NoEditorPicked_OpensTheFileThroughTheShell()
  {
    // When
    ProcessStartInfo startInfo = ProcessCodeEditorLauncher.StartInfoFor(OrderAtLine12, null);

    // Then
    Assert.Equal(OrderFile, startInfo.FileName);
    Assert.Empty(startInfo.ArgumentList);
    Assert.True(startInfo.UseShellExecute);
  }
}
