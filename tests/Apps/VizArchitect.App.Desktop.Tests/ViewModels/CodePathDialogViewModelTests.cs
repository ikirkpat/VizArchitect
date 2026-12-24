using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CodePathDialogViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly string CodeLocation = Path.GetFullPath("/code/shop");

  [Fact]
  public async Task Accept_ChangesOnlyTheCodePath()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrdersApi(CodeLocation);
    BuildUnitDto buildUnit = openSystem.Current.Components[0].BuildUnits[0];
    CodePathDialogViewModel dialog = new CodePathDialogViewModel(openSystem, buildUnit, new ScriptedDialogService());
    string shownAtFirst = dialog.CodePath.Text;
    dialog.CodePath.Text = Path.Combine(CodeLocation, "src", "Orders.Api");

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Equal("src/Api", shownAtFirst);
    Assert.Equal(DialogText.EditCodeTitle, dialog.Title);
    BuildUnitDto edited = Assert.Single(openSystem.Current.Components[0].BuildUnits);
    Assert.Equal("src/Orders.Api", edited.CodePath?.Value);
    Assert.Equal("api", edited.Id.Value);
    Assert.Equal("Orders API", edited.Name);
    Assert.Equal("Web API", edited.Description);
  }

  [Fact]
  public async Task Accept_BlankClearsTheCodePath()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrdersApi(CodeLocation);
    BuildUnitDto buildUnit = openSystem.Current.Components[0].BuildUnits[0];
    CodePathDialogViewModel dialog = new CodePathDialogViewModel(openSystem, buildUnit, new ScriptedDialogService());
    dialog.CodePath.Text = string.Empty;

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Null(Assert.Single(openSystem.Current.Components[0].BuildUnits).CodePath);
  }

  [Fact]
  public async Task Accept_OutsideTheCodeLocation_StaysOpenWithTheReason()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrdersApi(CodeLocation);
    BuildUnitDto buildUnit = openSystem.Current.Components[0].BuildUnits[0];
    CodePathDialogViewModel dialog = new CodePathDialogViewModel(openSystem, buildUnit, new ScriptedDialogService());
    dialog.CodePath.Text = Path.GetFullPath("/elsewhere/Api");

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.NotNull(dialog.ErrorMessage);
    Assert.Equal("src/Api", openSystem.Current.Components[0].BuildUnits[0].CodePath?.Value);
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
