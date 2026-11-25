using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RenameComponentDialogViewModelTests
{
  [Fact]
  public void Fields_StartWithTheComponentsIdAndName()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    Component component = Assert.Single(openSystem.System.Components);

    // When
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(openSystem, component);

    // Then
    Assert.Equal(DialogText.RenameComponentTitle, dialog.Title);
    Assert.Equal("orders", dialog.IdText);
    Assert.Equal("Orders", dialog.Name);
  }

  [Fact]
  public void Confirm_ChangesTheIdAndNameAndKeepsTheDescription()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    string description = "Takes orders";
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", description));
    Component component = Assert.Single(openSystem.System.Components);
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(openSystem, component);
    string newId = "orders-api";
    string newName = "Orders API";
    dialog.IdText = newId;
    dialog.Name = newName;

    // When
    bool isClosing = dialog.Confirm();

    // Then
    Component renamed = Assert.Single(openSystem.System.Components);
    Assert.True(isClosing);
    Assert.Equal(newId, renamed.Id.Value);
    Assert.Equal(newName, renamed.Name);
    Assert.Equal(description, renamed.Description);
  }

  [Fact]
  public void Confirm_WithATakenName_StaysOpenWithTheReason()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    openSystem.Apply(new AddComponentChange(ItemId.Parse("billing"), "Billing", null));
    Component orders = openSystem.System.Components.Single(component => component.Id.Value == "orders");
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(openSystem, orders);
    dialog.Name = "billing";

    // When
    bool isClosing = dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.False(string.IsNullOrWhiteSpace(dialog.ErrorMessage));
    Assert.Equal("Orders", orders.Name);
  }

  [Fact]
  public void Confirm_WithABadId_StaysOpenWithTheReason()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    Component component = Assert.Single(openSystem.System.Components);
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(openSystem, component);
    dialog.IdText = "Not An ID";

    // When
    bool isClosing = dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.False(string.IsNullOrWhiteSpace(dialog.ErrorMessage));
    Assert.Equal("orders", Assert.Single(openSystem.System.Components).Id.Value);
  }

  private static OpenSystem NewOpenSystem()
  {
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    return sessions.CreateNew("shop", "Shop", null);
  }
}
