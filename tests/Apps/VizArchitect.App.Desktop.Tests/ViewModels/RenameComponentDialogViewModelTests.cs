using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RenameComponentDialogViewModelTests
{
  [Fact]
  public void Fields_StartWithTheComponentsIdAndName()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    ComponentDto component = Assert.Single(openSystem.Current.Components);

    // When
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(openSystem, component);

    // Then
    Assert.Equal(DialogText.RenameComponentTitle, dialog.Title);
    Assert.Equal("orders", dialog.IdText);
    Assert.Equal("Orders", dialog.Name);
  }

  [Fact]
  public async Task Confirm_ChangesTheIdAndNameAndKeepsTheDescription()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    string description = "Takes orders";
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", description);
    ComponentDto component = Assert.Single(openSystem.Current.Components);
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(openSystem, component);
    string newId = "orders-api";
    string newName = "Orders API";
    dialog.IdText = newId;
    dialog.Name = newName;

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    ComponentDto renamed = Assert.Single(openSystem.Current.Components);
    Assert.True(isClosing);
    Assert.Equal(newId, renamed.Id.Value);
    Assert.Equal(newName, renamed.Name);
    Assert.Equal(description, renamed.Description);
  }

  [Fact]
  public async Task Confirm_WithATakenName_StaysOpenWithTheReason()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    ComponentDto orders = openSystem.Current.Components.Single(component => component.Id.Value == "orders");
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(openSystem, orders);
    dialog.Name = "billing";
    string reason = "Another component is already named \"Billing\".";
    openSystem.FailNextWith(reason);

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.Equal(reason, dialog.ErrorMessage);
    Assert.Equal("Orders", openSystem.Current.Components.Single(component => component.Id.Value == "orders").Name);
  }

  [Fact]
  public async Task Confirm_WithABadId_StaysOpenWithTheReason()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystem();
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);
    ComponentDto component = Assert.Single(openSystem.Current.Components);
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(openSystem, component);
    dialog.IdText = "Not An ID";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.False(string.IsNullOrWhiteSpace(dialog.ErrorMessage));
    Assert.Equal("orders", Assert.Single(openSystem.Current.Components).Id.Value);
  }

  private static FakeOpenSystem NewOpenSystem()
  {
    return FakeOpenSystem.NewSystem();
  }
}
