using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class SystemDetailsDialogViewModelTests
{
  private static readonly string DefaultFolder = Path.GetFullPath("/artifacts/shop");
  private static readonly string PickedFolder = Path.GetFullPath("/elsewhere/shop-code");

  [Fact]
  public void New_MachineOnly_StartsWithThisMachineOnlyAndItsFolder()
  {
    // Given
    FakeOpenSystem openSystem = MachineOnlyShop();

    // When
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(openSystem, new ScriptedDialogService());

    // Then
    Assert.True(dialog.IsMachineOnly);
    Assert.False(dialog.IsSystemFiles);
    Assert.True(dialog.ShowsFolder);
    Assert.Equal(DefaultFolder, dialog.ArtifactsFolder);
  }

  [Fact]
  public void New_ThisSystemsFiles_HidesTheFolderButFillsItIn()
  {
    // Given
    FakeOpenSystem openSystem = MachineOnlyShop();
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.SystemFiles, null);

    // When
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(openSystem, new ScriptedDialogService());

    // Then
    Assert.True(dialog.IsSystemFiles);
    Assert.False(dialog.ShowsFolder);
    Assert.Equal(DefaultFolder, dialog.ArtifactsFolder);
    dialog.IsMachineOnly = true;
    Assert.True(dialog.ShowsFolder);
    Assert.False(dialog.IsSystemFiles);
  }

  [Fact]
  public async Task BrowseFolder_PutsThePickedFolderIn()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerCodeArtifactsFolder(PickedFolder);
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(MachineOnlyShop(), dialogs);

    // When
    await dialog.BrowseFolderCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(PickedFolder, dialog.ArtifactsFolder);
    Assert.Equal(new string?[] { DefaultFolder }, dialogs.CodeArtifactsFolderPickerStartFolders);
  }

  [Fact]
  public async Task BrowseFolder_BackingOut_KeepsTheFolder()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerCodeArtifactsFolder(null);
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(MachineOnlyShop(), dialogs);

    // When
    await dialog.BrowseFolderCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(DefaultFolder, dialog.ArtifactsFolder);
  }

  [Fact]
  public async Task Confirm_ChoiceChanged_SetsThePlace()
  {
    // Given
    FakeOpenSystem openSystem = MachineOnlyShop();
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(openSystem, new ScriptedDialogService());
    dialog.IsSystemFiles = true;

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Equal(CodeArtifactsStorage.SystemFiles, openSystem.Current.CodeArtifacts);
    Assert.DoesNotContain(nameof(IOpenSystem.EditSystemDetails), openSystem.Calls);
  }

  [Fact]
  public async Task Confirm_OnlyDetailsChanged_LeavesThePlaceAlone()
  {
    // Given
    FakeOpenSystem openSystem = MachineOnlyShop();
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(openSystem, new ScriptedDialogService());
    dialog.Name = "Web shop";

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Equal("Web shop", openSystem.Current.Name);
    Assert.Single(openSystem.Calls, call => call == nameof(IOpenSystem.SetCodeArtifactsPlace));
  }

  [Fact]
  public async Task Confirm_OnlyThePlaceChanged_LeavesTheDetailsAlone()
  {
    // Given
    FakeOpenSystem openSystem = MachineOnlyShop();
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(openSystem, new ScriptedDialogService());
    dialog.ArtifactsFolder = PickedFolder;

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Equal(PickedFolder, openSystem.Current.CodeArtifactsFolder);
    Assert.DoesNotContain(nameof(IOpenSystem.EditSystemDetails), openSystem.Calls);
  }

  [Fact]
  public async Task Confirm_FolderHoldsCodeArtifacts_AsksAndStaysOpenWhenRefused()
  {
    // Given
    FakeOpenSystem openSystem = MachineOnlyShop();
    openSystem.CodeArtifactsFolderChecks[PickedFolder] = new CodeArtifactsFolderCheckDto(true, ItemId.Parse("bank"));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(openSystem, dialogs);
    dialog.ArtifactsFolder = PickedFolder;

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.Null(dialog.ErrorMessage);
    Assert.Contains("bank", Assert.Single(dialogs.ConfirmQuestionsAsked));
    Assert.Single(openSystem.Calls, call => call == nameof(IOpenSystem.SetCodeArtifactsPlace));
  }

  [Fact]
  public async Task Confirm_FolderHoldsCodeArtifacts_GoesAheadWhenConfirmed()
  {
    // Given
    FakeOpenSystem openSystem = MachineOnlyShop();
    openSystem.CodeArtifactsFolderChecks[PickedFolder] = new CodeArtifactsFolderCheckDto(true, null);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(openSystem, dialogs);
    dialog.ArtifactsFolder = PickedFolder;

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Equal(PickedFolder, openSystem.Current.CodeArtifactsFolder);
  }

  [Fact]
  public async Task Confirm_FolderHoldsThisSystemsOwnCodeArtifacts_StillAsks()
  {
    // Given
    FakeOpenSystem openSystem = MachineOnlyShop();
    openSystem.CodeArtifactsFolderChecks[PickedFolder] = new CodeArtifactsFolderCheckDto(true, openSystem.Current.Id);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(openSystem, dialogs);
    dialog.ArtifactsFolder = PickedFolder;

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.Single(dialogs.ConfirmQuestionsAsked);
  }

  [Fact]
  public async Task Confirm_DetailsRefused_LeavesThePlaceAlone()
  {
    // Given
    string reason = "That ID is taken.";
    FakeOpenSystem openSystem = MachineOnlyShop();
    openSystem.FailNextWith(reason);
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(openSystem, new ScriptedDialogService());
    dialog.IdText = "bank";
    dialog.IsSystemFiles = true;

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.Equal(reason, dialog.ErrorMessage);
    Assert.Single(openSystem.Calls, call => call == nameof(IOpenSystem.SetCodeArtifactsPlace));
    Assert.Equal(CodeArtifactsStorage.Machine, openSystem.Current.CodeArtifacts);
  }

  [Fact]
  public async Task Confirm_FolderIsNotAFullPath_ChangesNothing()
  {
    // Given
    FakeOpenSystem openSystem = MachineOnlyShop();
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(openSystem, new ScriptedDialogService());
    dialog.Name = "Web shop";
    dialog.ArtifactsFolder = "shop-code";

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.Equal(DialogText.CodeArtifactsFolderNeeded, dialog.ErrorMessage);
    Assert.Equal("Shop", openSystem.Current.Name);
    Assert.Equal(DefaultFolder, openSystem.Current.CodeArtifactsFolder);
  }

  // Setting it up calls SetCodeArtifactsPlace once.
  private static FakeOpenSystem MachineOnlyShop()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, DefaultFolder);
    return openSystem;
  }
}
