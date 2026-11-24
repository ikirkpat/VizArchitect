using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class ComponentDialogViewModelTests
{
  [Fact]
  public void Confirm_WhenARuleBreaks_ShowsTheReasonAndStaysOpen()
  {
    // Given
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForAdd(openSystem);
    dialog.IdText = "orders";
    dialog.Name = "Second orders";

    // When
    bool isClosing = dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.False(string.IsNullOrWhiteSpace(dialog.ErrorMessage));
    Assert.Single(openSystem.System.Components);
  }
}
