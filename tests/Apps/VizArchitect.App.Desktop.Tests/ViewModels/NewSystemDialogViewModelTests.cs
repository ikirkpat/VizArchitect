using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class NewSystemDialogViewModelTests
{
  [Theory]
  [InlineData("Online Shop", "Shop")]
  [InlineData("shop", " ")]
  public void Confirm_WithAnInvalidIdOrBlankName_ShowsTheReasonAndStaysOpen(string idText, string name)
  {
    // Given
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    NewSystemDialogViewModel dialog = new NewSystemDialogViewModel(sessions);
    dialog.IdText = idText;
    dialog.Name = name;

    // When
    bool isClosing = dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.False(string.IsNullOrWhiteSpace(dialog.ErrorMessage));
    Assert.Null(dialog.CreatedSystem);
  }
}
