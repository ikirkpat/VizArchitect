using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class NewSystemDialogViewModelTests
{
  [Theory]
  [InlineData("Online Shop", "Shop")]
  [InlineData("shop", " ")]
  public void Confirm_WithAnInvalidIdOrBlankName_ShowsTheReasonAndStaysOpen(string idText, string name)
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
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
