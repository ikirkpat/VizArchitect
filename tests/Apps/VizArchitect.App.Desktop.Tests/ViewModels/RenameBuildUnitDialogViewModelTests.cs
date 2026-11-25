using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RenameBuildUnitDialogViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [Fact]
  public void Accept_ChangesIdAndNameAndKeepsDescriptionAndCodePath()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrdersApi(null);
    BuildUnit buildUnit = openSystem.System.Components[0].BuildUnits[0];
    RenameBuildUnitDialogViewModel dialog = new RenameBuildUnitDialogViewModel(openSystem, buildUnit);
    dialog.IdText = "web-api";
    dialog.Name = "Web API";

    // When
    bool isClosed = dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Equal(DialogText.RenameBuildUnitTitle, dialog.Title);
    BuildUnit renamed = Assert.Single(openSystem.System.Components[0].BuildUnits);
    Assert.Equal("web-api", renamed.Id.Value);
    Assert.Equal("Web API", renamed.Name);
    Assert.Equal("Web API", renamed.Description);
    Assert.Equal("src/Api", renamed.CodePath?.Value);
  }

  private static OpenSystem NewOpenSystemWithOrdersApi(string? codeLocation)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", "Web API", CodePath.Parse("src/Api"));
    MachineCodeLocation machine = new MachineCodeLocation(codeLocation, null);
    return new OpenSystem(system, null, new FakeSystemFolderStore(), new FakeCodeLocationSettings(), machine);
  }
}
