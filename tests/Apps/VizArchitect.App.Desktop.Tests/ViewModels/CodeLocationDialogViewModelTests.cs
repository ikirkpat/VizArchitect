using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CodeLocationDialogViewModelTests
{
  [Fact]
  public async Task ForANeverSavedSystem_OffersOnlyKeepOnThisMachine()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    CodeLocationDialogViewModel dialog = new CodeLocationDialogViewModel(openSystem, new ScriptedDialogService());
    dialog.CodePath = "/code/shop";
    dialog.IsShared = true;

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.False(dialog.CanShare);
    Assert.False(isClosing);
    Assert.False(string.IsNullOrWhiteSpace(dialog.ErrorMessage));
  }
}
