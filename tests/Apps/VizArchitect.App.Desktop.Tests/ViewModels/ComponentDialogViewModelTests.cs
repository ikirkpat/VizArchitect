using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class ComponentDialogViewModelTests
{
  [Fact]
  public void Confirm_WhenARuleBreaks_ShowsTheReasonAndStaysOpen()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    string reason = "Another component already has the ID \"orders\".";
    openSystem.FailNextWith(reason);
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForAdd(openSystem);
    dialog.IdText = "orders";
    dialog.Name = "Second orders";

    // When
    bool isClosing = dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.Equal(reason, dialog.ErrorMessage);
    Assert.Single(openSystem.Current.Components);
  }
}
