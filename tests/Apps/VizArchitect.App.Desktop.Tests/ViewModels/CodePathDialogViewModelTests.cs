using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CodePathDialogViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly string CodeLocation = Path.GetFullPath("/code/shop");

  [Fact]
  public void Accept_ChangesOnlyTheCodePath()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrdersApi(CodeLocation);
    BuildUnit buildUnit = openSystem.System.Components[0].BuildUnits[0];
    CodePathDialogViewModel dialog = new CodePathDialogViewModel(openSystem, buildUnit, new ScriptedDialogService());
    string shownAtFirst = dialog.CodePath.Text;
    dialog.CodePath.Text = Path.Combine(CodeLocation, "src", "Orders.Api");

    // When
    bool isClosed = dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Equal("src/Api", shownAtFirst);
    Assert.Equal(DialogText.EditCodeTitle, dialog.Title);
    BuildUnit edited = Assert.Single(openSystem.System.Components[0].BuildUnits);
    Assert.Equal("src/Orders.Api", edited.CodePath?.Value);
    Assert.Equal("api", edited.Id.Value);
    Assert.Equal("Orders API", edited.Name);
    Assert.Equal("Web API", edited.Description);
  }

  [Fact]
  public void Accept_BlankClearsTheCodePath()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrdersApi(CodeLocation);
    BuildUnit buildUnit = openSystem.System.Components[0].BuildUnits[0];
    CodePathDialogViewModel dialog = new CodePathDialogViewModel(openSystem, buildUnit, new ScriptedDialogService());
    dialog.CodePath.Text = string.Empty;

    // When
    bool isClosed = dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Null(Assert.Single(openSystem.System.Components[0].BuildUnits).CodePath);
  }

  [Fact]
  public void Accept_OutsideTheCodeLocation_StaysOpenWithTheReason()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrdersApi(CodeLocation);
    BuildUnit buildUnit = openSystem.System.Components[0].BuildUnits[0];
    CodePathDialogViewModel dialog = new CodePathDialogViewModel(openSystem, buildUnit, new ScriptedDialogService());
    dialog.CodePath.Text = Path.GetFullPath("/elsewhere/Api");

    // When
    bool isClosed = dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.NotNull(dialog.ErrorMessage);
    Assert.Equal("src/Api", openSystem.System.Components[0].BuildUnits[0].CodePath?.Value);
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
