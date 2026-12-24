using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RenameBuildUnitDialogViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [Fact]
  public async Task Accept_ChangesIdAndNameAndKeepsDescriptionAndCodePath()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrdersApi(null);
    BuildUnitDto buildUnit = openSystem.Current.Components[0].BuildUnits[0];
    RenameBuildUnitDialogViewModel dialog = new RenameBuildUnitDialogViewModel(openSystem, buildUnit);
    dialog.IdText = "web-api";
    dialog.Name = "Web API";

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Equal(DialogText.RenameBuildUnitTitle, dialog.Title);
    BuildUnitDto renamed = Assert.Single(openSystem.Current.Components[0].BuildUnits);
    Assert.Equal("web-api", renamed.Id.Value);
    Assert.Equal("Web API", renamed.Name);
    Assert.Equal("Web API", renamed.Description);
    Assert.Equal("src/Api", renamed.CodePath?.Value);
  }

  private static FakeOpenSystem NewOpenSystemWithOrdersApi(string? codeLocation)
  {
    BuildUnitDto api = new BuildUnitDto(ItemId.Parse("api"), "Orders API", "Web API", CodePath.Parse("src/Api"), OrdersId, null, false, null, null, false);
    ComponentDto orders = new ComponentDto(OrdersId, "Orders", null, new[] { api });
    SystemDto system = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, new[] { orders }, Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    FakeOpenSystem openSystem = new FakeOpenSystem(system, null, false);
    openSystem.StartWithCodeLocations(codeLocation, null, null);
    return openSystem;
  }

}
