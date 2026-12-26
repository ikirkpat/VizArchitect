using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MoveToRegionDialogViewModelTests
{
  private static readonly ItemId UiId = ItemId.Parse("ui");
  private static readonly ItemId DomainId = ItemId.Parse("domain");
  private static readonly CodeBoxRef Orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("orders")));

  [Fact]
  public void Choices_AreTheSystemsRegions()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithRegions();

    // When
    MoveToRegionDialogViewModel dialog = new MoveToRegionDialogViewModel(openSystem, new[] { Orders });
    IReadOnlyList<ItemId> all = dialog.Choices.Select(choice => choice.Id).ToList();
    dialog.SearchText = "dom";

    // Then
    Assert.Equal(new[] { UiId, DomainId }, all);
    Assert.Equal("Domain", Assert.Single(dialog.Choices).Name);
    Assert.Equal(DomainId, dialog.SelectedChoice?.Id);
  }

  [Fact]
  public async Task Confirm_WithARefusedRegionOrNone_StaysOpenAndSaysWhy()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithRegions();
    openSystem.RefusedRegions[UiId] = "Not in there.";
    MoveToRegionDialogViewModel dialog = new MoveToRegionDialogViewModel(openSystem, new[] { Orders });

    // When
    bool isRefusedAccepted = await dialog.Confirm();
    string? refusal = dialog.ErrorMessage;
    dialog.SelectedChoice = null;
    bool isNoneAccepted = await dialog.Confirm();

    // Then
    Assert.False(isRefusedAccepted);
    Assert.Equal("Not in there.", refusal);
    Assert.False(isNoneAccepted);
    Assert.Equal(DialogText.PickARegionReason, dialog.ErrorMessage);
  }

  private static FakeOpenSystem SystemWithRegions()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddRegion(UiId, "Ui", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    openSystem.AddRegion(DomainId, "Domain", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    return openSystem;
  }
}
