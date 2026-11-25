using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class BuildUnitDialogViewModelTests
{
  private static readonly string CodeLocation = Path.GetFullPath("/code/shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [Fact]
  public void ForAdd_Accept_AddsTheBuildUnitWithItsRelativeCodePath()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders(CodeLocation);
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());
    dialog.IdText = "api";
    dialog.Name = "Orders API";
    dialog.Description = "Web API";
    dialog.CodePath.Text = Path.Combine(CodeLocation, "src", "Orders.Api", "Orders.Api.csproj");

    // When
    bool isClosed = dialog.Confirm();

    // Then
    Assert.True(isClosed);
    BuildUnit buildUnit = Assert.Single(openSystem.System.Components[0].BuildUnits);
    Assert.Equal("api", buildUnit.Id.Value);
    Assert.Equal("Orders API", buildUnit.Name);
    Assert.Equal("Web API", buildUnit.Description);
    Assert.Equal("src/Orders.Api/Orders.Api.csproj", buildUnit.CodePath?.Value);
  }

  [Fact]
  public void ForAdd_BlankCodePath_AddsItWithoutOne()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders(null);
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());
    dialog.IdText = "api";
    dialog.Name = "Orders API";
    dialog.CodePath.Text = "  ";

    // When
    bool isClosed = dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Null(Assert.Single(openSystem.System.Components[0].BuildUnits).CodePath);
  }

  [Fact]
  public void ForAdd_CodePathOutsideTheCodeLocation_StaysOpenWithTheReason()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders(CodeLocation);
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());
    dialog.IdText = "api";
    dialog.Name = "Orders API";
    dialog.CodePath.Text = Path.GetFullPath("/elsewhere/Api.csproj");

    // When
    bool isClosed = dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.NotNull(dialog.ErrorMessage);
    Assert.Empty(openSystem.System.Components[0].BuildUnits);
  }

  [Fact]
  public void ForAdd_TakenId_StaysOpenWithTheReason()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders(null);
    openSystem.Apply(new AddBuildUnitChange(OrdersId, ItemId.Parse("api"), "Orders API", null, null));
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());
    dialog.IdText = "api";
    dialog.Name = "Another API";

    // When
    bool isClosed = dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.NotNull(dialog.ErrorMessage);
  }

  [Fact]
  public void ForAdd_Title_IsAddBuildUnit()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders(null);

    // When
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());

    // Then
    Assert.Equal(DialogText.AddBuildUnitTitle, dialog.Title);
  }

  [Fact]
  public void ForEdit_IsFilledInAndAppliesEveryDetail()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders(CodeLocation);
    openSystem.Apply(new AddBuildUnitChange(OrdersId, ItemId.Parse("api"), "Orders API", "Web API", CodePath.Parse("src/Api")));
    BuildUnit buildUnit = openSystem.System.Components[0].BuildUnits[0];

    // When
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForEdit(openSystem, buildUnit, new ScriptedDialogService());
    string idShown = dialog.IdText;
    string nameShown = dialog.Name;
    string? descriptionShown = dialog.Description;
    string codePathShown = dialog.CodePath.Text;
    dialog.IdText = "web-api";
    dialog.Name = "Web API";
    dialog.Description = null;
    dialog.CodePath.Text = "src/Web";
    bool isClosed = dialog.Confirm();

    // Then
    Assert.Equal(DialogText.EditBuildUnitTitle, dialog.Title);
    Assert.Equal(("api", "Orders API", "Web API", "src/Api"), (idShown, nameShown, descriptionShown, codePathShown));
    Assert.True(isClosed);
    BuildUnit edited = Assert.Single(openSystem.System.Components[0].BuildUnits);
    Assert.Equal("web-api", edited.Id.Value);
    Assert.Equal("Web API", edited.Name);
    Assert.Null(edited.Description);
    Assert.Equal("src/Web", edited.CodePath?.Value);
  }

  private static OpenSystem NewOpenSystemWithOrders(string? codeLocation)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    MachineCodeLocation machine = new MachineCodeLocation(codeLocation, null);
    return new OpenSystem(system, null, new FakeSystemFolderStore(), new FakeCodeLocationSettings(), machine);
  }
}
