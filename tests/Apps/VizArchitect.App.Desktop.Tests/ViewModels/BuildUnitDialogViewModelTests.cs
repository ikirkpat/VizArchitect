using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class BuildUnitDialogViewModelTests
{
  private static readonly string CodeLocation = Path.GetFullPath("/code/shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [Fact]
  public async Task ForAdd_Accept_AddsTheBuildUnitWithItsRelativeCodePath()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(CodeLocation);
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());
    dialog.IdText = "api";
    dialog.Name = "Orders API";
    dialog.Description = "Web API";
    dialog.CodePath.Text = Path.Combine(CodeLocation, "src", "Orders.Api", "Orders.Api.csproj");

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    BuildUnitDto buildUnit = Assert.Single(openSystem.Current.Components[0].BuildUnits);
    Assert.Equal("api", buildUnit.Id.Value);
    Assert.Equal("Orders API", buildUnit.Name);
    Assert.Equal("Web API", buildUnit.Description);
    Assert.Equal("src/Orders.Api/Orders.Api.csproj", buildUnit.CodePath?.Value);
  }

  [Fact]
  public void Confirm_ForAdd_SetsAddedId()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(CodeLocation);
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());
    dialog.IdText = "api";
    dialog.Name = "Orders API";

    // When
    dialog.Confirm();

    // Then
    Assert.Equal(ItemId.Parse("api"), dialog.AddedId);
  }

  [Fact]
  public async Task ForAdd_BlankCodePath_AddsItWithoutOne()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(null);
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());
    dialog.IdText = "api";
    dialog.Name = "Orders API";
    dialog.CodePath.Text = "  ";

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    Assert.Null(Assert.Single(openSystem.Current.Components[0].BuildUnits).CodePath);
  }

  [Fact]
  public async Task ForAdd_CodePathOutsideTheCodeLocation_StaysOpenWithTheReason()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(CodeLocation);
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());
    dialog.IdText = "api";
    dialog.Name = "Orders API";
    dialog.CodePath.Text = Path.GetFullPath("/elsewhere/Api.csproj");

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.NotNull(dialog.ErrorMessage);
    Assert.Empty(openSystem.Current.Components[0].BuildUnits);
  }

  [Fact]
  public async Task ForAdd_TakenId_StaysOpenWithTheReason()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(null);
    string reason = "Another build unit in \"Orders\" already has the ID \"api\".";
    openSystem.FailNextWith(reason);
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());
    dialog.IdText = "api";
    dialog.Name = "Another API";

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.False(isClosed);
    Assert.Equal(reason, dialog.ErrorMessage);
  }

  [Fact]
  public void ForAdd_Title_IsAddBuildUnit()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(null);

    // When
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());

    // Then
    Assert.Equal(DialogText.AddBuildUnitTitle, dialog.Title);
  }

  [Fact]
  public async Task ForEdit_IsFilledInAndAppliesEveryDetail()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(CodeLocation);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", "Web API", CodePath.Parse("src/Api"), null);
    BuildUnitDto buildUnit = openSystem.Current.Components[0].BuildUnits[0];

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
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.Equal(DialogText.EditBuildUnitTitle, dialog.Title);
    Assert.Equal(("api", "Orders API", "Web API", "src/Api"), (idShown, nameShown, descriptionShown, codePathShown));
    Assert.True(isClosed);
    BuildUnitDto edited = Assert.Single(openSystem.Current.Components[0].BuildUnits);
    Assert.Equal("web-api", edited.Id.Value);
    Assert.Equal("Web API", edited.Name);
    Assert.Null(edited.Description);
    Assert.Equal("src/Web", edited.CodePath?.Value);
  }

  [Fact]
  public async Task UnderAPlan_ChangingTheComponent_MovesTheBuildUnit()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(null);
    ItemId billingId = ItemId.Parse("billing");
    openSystem.AddComponent(billingId, "Billing", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    ItemId planId = ItemId.Parse("add-payments");
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    BuildUnitDto buildUnit = openSystem.Current.Components[0].BuildUnits[0];
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForEdit(openSystem, buildUnit, new ScriptedDialogService());

    // When
    bool isComponentShown = dialog.IsComponentShown;
    dialog.SelectedComponent = dialog.Components.Single(choice => choice.Id == billingId);
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isComponentShown);
    Assert.True(isClosed);
    BuildUnitMove move = Assert.Single(openSystem.BuildUnitMoves);
    Assert.Equal(new[] { new BuildUnitRef(OrdersId, ItemId.Parse("api")) }, move.BuildUnits);
    Assert.Equal(billingId, move.ToComponentId);
  }

  [Fact]
  public void ForEdit_WithNoPlan_ShowsTheComponentPicker()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    BuildUnitDto buildUnit = openSystem.Current.Components[0].BuildUnits[0];

    // When
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForEdit(openSystem, buildUnit, new ScriptedDialogService());

    // Then
    Assert.True(dialog.IsComponentShown);
  }

  [Fact]
  public async Task Accept_WithNoPlanAndAnotherComponent_MovesIt()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(null);
    ItemId billingId = ItemId.Parse("billing");
    openSystem.AddComponent(billingId, "Billing", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    BuildUnitDto buildUnit = openSystem.Current.Components[0].BuildUnits[0];
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForEdit(openSystem, buildUnit, new ScriptedDialogService());
    dialog.SelectedComponent = dialog.Components.Single(choice => choice.Id == billingId);

    // When
    bool isClosed = await dialog.Confirm();

    // Then
    Assert.True(isClosed);
    BuildUnitMove move = Assert.Single(openSystem.BuildUnitMoves);
    Assert.Equal(billingId, move.ToComponentId);
  }

  private static FakeOpenSystem NewOpenSystemWithOrders(string? codeLocation)
  {
    ComponentDto orders = new ComponentDto(OrdersId, "Orders", null, Array.Empty<BuildUnitDto>());
    SystemDto system = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, new[] { orders }, Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    FakeOpenSystem openSystem = new FakeOpenSystem(system, null, false);
    openSystem.StartWithCodeLocations(codeLocation, null, null);
    return openSystem;
  }

  [Fact]
  public void ForAdd_OneAdapter_PreselectsIt()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(null);

    // When
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());

    // Then
    Assert.Collection(
      dialog.LanguageAdapters,
      choice =>
      {
        Assert.Null(choice.Id);
        Assert.Equal(DialogText.NoLanguageAdapter, choice.Name);
      },
      choice =>
      {
        Assert.Equal(ItemId.Parse("csharp"), choice.Id);
        Assert.Equal("C#", choice.Name);
      });
    Assert.Equal(ItemId.Parse("csharp"), dialog.SelectedAdapter.Id);
  }

  [Fact]
  public void Accept_PassesSelectedAdapter()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(null);
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());
    dialog.IdText = "api";
    dialog.Name = "Orders API";

    // When
    dialog.Confirm();

    // Then
    BuildUnitDto buildUnit = Assert.Single(openSystem.Current.Components[0].BuildUnits);
    Assert.Equal(ItemId.Parse("csharp"), buildUnit.LanguageAdapterId);
  }

  [Fact]
  public void ForEdit_ShowsBuildUnitsAdapter()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    BuildUnitDto buildUnit = openSystem.Current.Components[0].BuildUnits[0];

    // When
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForEdit(openSystem, buildUnit, new ScriptedDialogService());

    // Then
    Assert.Null(dialog.SelectedAdapter.Id);
  }

  [Fact]
  public void Accept_NoneSelected_PassesNull()
  {
    // Given
    FakeOpenSystem openSystem = NewOpenSystemWithOrders(null);
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, new ScriptedDialogService());
    dialog.IdText = "api";
    dialog.Name = "Orders API";
    dialog.SelectedAdapter = dialog.LanguageAdapters[0];

    // When
    dialog.Confirm();

    // Then
    BuildUnitDto buildUnit = Assert.Single(openSystem.Current.Components[0].BuildUnits);
    Assert.Null(buildUnit.LanguageAdapterId);
  }
}
