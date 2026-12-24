using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RegionColorFieldViewModelTests
{
  [Fact]
  public void PickingAPastel_SetsTheColor()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    RegionColorFieldViewModel field = new RegionColorFieldViewModel(openSystem.RegionPastels, RegionColor.Parse("#123456"));

    // When
    field.PickCommand.Execute(field.Pastels[2]);

    // Then
    Assert.Equal(openSystem.RegionPastels, field.Pastels);
    Assert.Equal(openSystem.RegionPastels[2], field.Color);
  }
}
