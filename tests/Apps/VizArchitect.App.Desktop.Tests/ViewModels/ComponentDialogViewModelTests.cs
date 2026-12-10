using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class ComponentDialogViewModelTests
{
  [Fact]
  public async Task Confirm_WhenARuleBreaks_ShowsTheReasonAndStaysOpen()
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
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.Equal(reason, dialog.ErrorMessage);
    Assert.Single(openSystem.Current.Components);
  }

  [Fact]
  public async Task Confirm_WithTheMapsActivity_AddsTheComponentInTheBackground()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForAdd(openSystem);
    dialog.Activity = new MapActivity(runner);
    dialog.IdText = "orders";
    dialog.Name = "Orders";

    // When
    Task<bool> confirming = dialog.Confirm();
    bool isAddedOnTheUiThread = openSystem.Current.Components.Count > 0;
    runner.FinishWork();
    bool isClosing = await confirming;

    // Then
    Assert.False(isAddedOnTheUiThread);
    Assert.True(isClosing);
    Assert.Single(openSystem.Current.Components);
  }
}
