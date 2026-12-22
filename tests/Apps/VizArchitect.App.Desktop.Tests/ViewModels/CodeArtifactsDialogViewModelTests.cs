using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CodeArtifactsDialogViewModelTests
{
  private static readonly string ShopFolder = Path.GetFullPath("/systems/shop");
  private static readonly string ShopFile = Path.Combine(ShopFolder, "shop.vas");
  private static readonly string BankFile = Path.GetFullPath("/systems/bank/bank.vas");
  private static readonly string ShopArtifacts = Path.GetFullPath("/artifacts/shop");
  private static readonly string BankArtifacts = Path.GetFullPath("/artifacts/bank");

  [Fact]
  public async Task Load_ListsEveryFolderWithItsSizeAndWhetherItsSystemIsMissing()
  {
    // Given
    FakeMachineSettings settings = SettingsWithShopAndBank();
    CodeArtifactsDialogViewModel dialog = new CodeArtifactsDialogViewModel(settings, SavedShop(), new ScriptedDialogService());

    // When
    await dialog.Load();

    // Then
    Assert.Equal(2, dialog.Entries.Count);
    CodeArtifactsEntryViewModel shop = dialog.Entries[0];
    CodeArtifactsEntryViewModel bank = dialog.Entries[1];
    Assert.Equal(ShopFile, shop.SystemFile);
    Assert.Equal(ShopArtifacts, shop.Folder);
    Assert.Equal(string.Format(DialogText.MegabytesFormat, 1.5), shop.Size);
    Assert.False(shop.IsMissing);
    Assert.True(shop.IsOpenSystem);
    Assert.Equal(string.Format(DialogText.BytesFormat, 512), bank.Size);
    Assert.True(bank.IsMissing);
    Assert.False(bank.IsOpenSystem);
    Assert.False(dialog.IsEmpty);
  }

  [Fact]
  public async Task Delete_Confirmed_DeletesAndDropsTheEntry()
  {
    // Given
    FakeMachineSettings settings = SettingsWithShopAndBank();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    CodeArtifactsDialogViewModel dialog = new CodeArtifactsDialogViewModel(settings, null, dialogs);
    await dialog.Load();

    // When
    await dialog.DeleteCommand.ExecuteAsync(dialog.Entries[1]);

    // Then
    Assert.Contains(BankArtifacts, Assert.Single(dialogs.ConfirmQuestionsAsked));
    Assert.Equal(ShopFile, Assert.Single(dialog.Entries).SystemFile);
    Assert.Equal(ShopFile, Assert.Single(settings.CodeArtifactsFolderEntries).SystemFile);
  }

  [Fact]
  public async Task Delete_BackingOut_DeletesNothing()
  {
    // Given
    FakeMachineSettings settings = SettingsWithShopAndBank();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    CodeArtifactsDialogViewModel dialog = new CodeArtifactsDialogViewModel(settings, null, dialogs);
    await dialog.Load();

    // When
    await dialog.DeleteCommand.ExecuteAsync(dialog.Entries[1]);

    // Then
    Assert.Equal(2, dialog.Entries.Count);
    Assert.Equal(2, settings.CodeArtifactsFolderEntries.Count);
  }

  [Fact]
  public async Task Delete_OpenSystem_DeletesThroughTheOpenSystem()
  {
    // Given
    FakeMachineSettings settings = SettingsWithShopAndBank();
    FakeOpenSystem openSystem = SavedShop();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    CodeArtifactsDialogViewModel dialog = new CodeArtifactsDialogViewModel(settings, openSystem, dialogs);
    await dialog.Load();

    // When
    await dialog.DeleteCommand.ExecuteAsync(dialog.Entries[0]);

    // Then
    Assert.Contains(nameof(IOpenSystem.DeleteMachineCodeArtifacts), openSystem.Calls);
    Assert.Empty(settings.DeletedCodeArtifacts);
  }

  [Fact]
  public async Task Delete_OpenSystemWithUnsavedWork_SaysToSaveFirst()
  {
    // Given
    FakeOpenSystem openSystem = SavedShop();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CodeArtifactsDialogViewModel dialog = new CodeArtifactsDialogViewModel(SettingsWithShopAndBank(), openSystem, dialogs);
    await dialog.Load();

    // When
    await dialog.DeleteCommand.ExecuteAsync(dialog.Entries[0]);

    // Then
    Assert.Equal(new[] { DialogText.SaveBeforeDeletingCodeArtifacts }, dialogs.ErrorsShown);
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.DoesNotContain(nameof(IOpenSystem.DeleteMachineCodeArtifacts), openSystem.Calls);
  }

  [Fact]
  public async Task Delete_OpenSystemNowInItsFiles_DeletesTheLeftoverFolder()
  {
    // Given
    FakeMachineSettings settings = SettingsWithShopAndBank();
    FakeOpenSystem openSystem = SavedShop(CodeArtifactsStorage.SystemFiles);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    CodeArtifactsDialogViewModel dialog = new CodeArtifactsDialogViewModel(settings, openSystem, dialogs);
    await dialog.Load();

    // When
    await dialog.DeleteCommand.ExecuteAsync(dialog.Entries[0]);

    // Then
    Assert.Equal(new[] { ShopFile }, settings.DeletedCodeArtifacts);
    Assert.DoesNotContain(nameof(IOpenSystem.DeleteMachineCodeArtifacts), openSystem.Calls);
  }

  [Fact]
  public async Task Delete_LockedByAnotherApp_ShowsWhyAndKeepsTheEntry()
  {
    // Given
    string reason = "An agent is editing this system.";
    FakeMachineSettings settings = SettingsWithShopAndBank();
    settings.FailNextWriteWith(new DomainRuleException(reason));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    CodeArtifactsDialogViewModel dialog = new CodeArtifactsDialogViewModel(settings, null, dialogs);
    await dialog.Load();

    // When
    await dialog.DeleteCommand.ExecuteAsync(dialog.Entries[1]);

    // Then
    Assert.Equal(new[] { reason }, dialogs.ErrorsShown);
    Assert.Equal(2, dialog.Entries.Count);
  }

  private static FakeMachineSettings SettingsWithShopAndBank()
  {
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.CodeArtifactsFolderEntries.Add(new CodeArtifactsFolderDto(ShopFile, ShopArtifacts, 1536 * 1024, true));
    settings.CodeArtifactsFolderEntries.Add(new CodeArtifactsFolderDto(BankFile, BankArtifacts, 512, false));
    return settings;
  }

  private static FakeOpenSystem SavedShop(CodeArtifactsStorage storage = CodeArtifactsStorage.Machine)
  {
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { CodeArtifacts = storage };
    return new FakeOpenSystem(shop, ShopFolder, false);
  }
}
