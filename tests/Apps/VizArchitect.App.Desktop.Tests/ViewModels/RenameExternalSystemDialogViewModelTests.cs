using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RenameExternalSystemDialogViewModelTests
{
  [Fact]
  public void Confirm_KeepsTheDescription()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    ExternalSystemDto payments = new ExternalSystemDto(ItemId.Parse("payments"), "Payments", "Takes cards");
    openSystem.StartWithExternalSystems(payments);
    RenameExternalSystemDialogViewModel dialog = new RenameExternalSystemDialogViewModel(openSystem, payments);
    dialog.IdText = "cards";
    dialog.Name = "Cards";

    // When
    bool isClosing = dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal(DialogText.RenameExternalSystemTitle, dialog.Title);
    Assert.Equal(new ExternalSystemDto(ItemId.Parse("cards"), "Cards", "Takes cards"), Assert.Single(openSystem.Current.ExternalSystems));
  }
}
