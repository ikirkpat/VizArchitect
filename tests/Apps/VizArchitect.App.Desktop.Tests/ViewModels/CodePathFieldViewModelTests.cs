using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CodePathFieldViewModelTests
{
  private static readonly string CodeLocation = Path.GetFullPath("/code/shop");

  [Fact]
  public async Task BrowseFile_PutsThePickedPathInTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    string picked = Path.Combine(CodeLocation, "src", "Api", "Api.csproj");
    dialogs.AnswerBuildUnitFile(picked);
    CodePathFieldViewModel field = new CodePathFieldViewModel(NewOpenSystem(CodeLocation), dialogs, null);

    // When
    await field.BrowseFileCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(picked, field.Text);
  }

  [Fact]
  public async Task BrowseFolder_PutsThePickedPathInTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    string picked = Path.Combine(CodeLocation, "web");
    dialogs.AnswerBuildUnitFolder(picked);
    CodePathFieldViewModel field = new CodePathFieldViewModel(NewOpenSystem(CodeLocation), dialogs, null);

    // When
    await field.BrowseFolderCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(picked, field.Text);
  }

  [Fact]
  public async Task Browse_StartsInTheCodeLocation()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerBuildUnitFile(null);
    dialogs.AnswerBuildUnitFolder(null);
    CodePathFieldViewModel field = new CodePathFieldViewModel(NewOpenSystem(CodeLocation), dialogs, null);

    // When
    await field.BrowseFileCommand.ExecuteAsync(null);
    await field.BrowseFolderCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new string?[] { CodeLocation, CodeLocation }, dialogs.BuildUnitPickerStartFolders);
  }

  [Fact]
  public async Task Browse_WhenBackedOut_KeepsTheText()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerBuildUnitFile(null);
    CodePathFieldViewModel field = new CodePathFieldViewModel(NewOpenSystem(CodeLocation), dialogs, "src/Api");

    // When
    await field.BrowseFileCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("src/Api", field.Text);
  }

  [Fact]
  public void CanBrowse_IsFalseWithNoCodeLocation()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem(null);

    // When
    CodePathFieldViewModel field = new CodePathFieldViewModel(openSystem, new ScriptedDialogService(), null);

    // Then
    Assert.False(field.CanBrowse);
    Assert.False(field.BrowseFileCommand.CanExecute(null));
    Assert.False(field.BrowseFolderCommand.CanExecute(null));
  }

  private static OpenSystem NewOpenSystem(string? codeLocation)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    MachineCodeLocation machine = new MachineCodeLocation(codeLocation, null);
    return new OpenSystem(system, null, new FakeSystemFolderStore(), new FakeCodeLocationSettings(), machine);
  }
}
