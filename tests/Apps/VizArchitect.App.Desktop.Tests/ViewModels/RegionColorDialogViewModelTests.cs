using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RegionColorDialogViewModelTests
{
  [Fact]
  public async Task Accept_SetsOnlyTheColor()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddRegion(ItemId.Parse("core"), "Core", null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    RegionDto before = openSystem.Current.Regions[0];
    RegionColorDialogViewModel dialog = new RegionColorDialogViewModel(openSystem, before);
    RegionColor pickedAtFirst = dialog.Color.Color;
    RegionColor blue = RegionColor.Parse("#AEC6F6");
    dialog.Color.Color = blue;

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal(before.Color, pickedAtFirst);
    Assert.Equal(before with { Color = blue }, Assert.Single(openSystem.Current.Regions));
    Assert.Contains(nameof(IOpenSystem.SetRegionColor), openSystem.Calls);
  }
}
