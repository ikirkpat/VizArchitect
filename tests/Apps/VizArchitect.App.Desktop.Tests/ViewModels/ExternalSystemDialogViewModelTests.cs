using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class ExternalSystemDialogViewModelTests
{
  private static readonly ItemId PaymentsId = ItemId.Parse("payments");

  [Fact]
  public async Task ForAdd_Confirm_AddsTheExternalSystemAndSetsAddedId()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    ExternalSystemDialogViewModel dialog = ExternalSystemDialogViewModel.ForAdd(openSystem);
    dialog.IdText = "payments";
    dialog.Name = "Payments";
    dialog.Description = " ";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal(DialogText.AddExternalSystemTitle, dialog.Title);
    Assert.Equal(new ExternalSystemDto(PaymentsId, "Payments", null), Assert.Single(openSystem.Current.ExternalSystems));
    Assert.Equal(PaymentsId, dialog.AddedId);
  }

  [Fact]
  public async Task ForAdd_WhenARuleIsBroken_ShowsTheMessageAndStaysOpen()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    string reason = "The open system already has the ID \"shop\".";
    openSystem.FailNextWith(reason);
    ExternalSystemDialogViewModel dialog = ExternalSystemDialogViewModel.ForAdd(openSystem);
    dialog.IdText = "shop";
    dialog.Name = "Another shop";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.Equal(reason, dialog.ErrorMessage);
    Assert.Empty(openSystem.Current.ExternalSystems);
    Assert.Null(dialog.AddedId);
  }

  [Fact]
  public async Task ForEdit_Confirm_EditsTheExternalSystem()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    ExternalSystemDto payments = new ExternalSystemDto(PaymentsId, "Payments", "Takes cards");
    openSystem.StartWithExternalSystems(payments);
    ExternalSystemDialogViewModel dialog = ExternalSystemDialogViewModel.ForEdit(openSystem, payments);
    string idShown = dialog.IdText;
    string? descriptionShown = dialog.Description;
    dialog.IdText = "cards";
    dialog.Name = "Cards";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal("payments", idShown);
    Assert.Equal("Takes cards", descriptionShown);
    Assert.Equal(DialogText.EditExternalSystemTitle, dialog.Title);
    Assert.Equal(new ExternalSystemDto(ItemId.Parse("cards"), "Cards", "Takes cards"), Assert.Single(openSystem.Current.ExternalSystems));
    Assert.Null(dialog.AddedId);
  }
}
