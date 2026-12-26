using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RenameRegionDialogViewModelTests
{
  [Fact]
  public async Task Accept_ChangesOnlyTheIdAndName()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddRegion(ItemId.Parse("core"), "Core", "The rules", RegionShape.Hexagon, true, null, null, null, CodeScopeRef.ForSystem(), null);
    RegionDto before = openSystem.Current.Regions[0];
    RenameRegionDialogViewModel dialog = new RenameRegionDialogViewModel(openSystem, before);
    dialog.IdText = "domain";
    dialog.Name = "Domain";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal(DialogText.RenameRegionTitle, dialog.Title);
    Assert.Equal(before with { Id = ItemId.Parse("domain"), Name = "Domain" }, Assert.Single(openSystem.Current.Regions));
  }
}
