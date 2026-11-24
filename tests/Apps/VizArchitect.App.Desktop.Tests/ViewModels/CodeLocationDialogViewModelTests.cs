using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CodeLocationDialogViewModelTests
{
  [Fact]
  public void ForANeverSavedSystem_OffersOnlyKeepOnThisMachine()
  {
    // Given
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);
    CodeLocationDialogViewModel dialog = new CodeLocationDialogViewModel(openSystem, new ScriptedDialogService());
    dialog.CodePath = "/code/shop";
    dialog.IsShared = true;

    // When
    bool isClosing = dialog.Confirm();

    // Then
    Assert.False(dialog.CanShare);
    Assert.False(isClosing);
    Assert.False(string.IsNullOrWhiteSpace(dialog.ErrorMessage));
  }
}
