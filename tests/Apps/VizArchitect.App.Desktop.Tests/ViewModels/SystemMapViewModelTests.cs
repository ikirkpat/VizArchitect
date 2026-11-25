using VizArchitect.App.Desktop.Text;
using System.Globalization;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class SystemMapViewModelTests
{
  [Fact]
  public void StatusText_IsNeverRefreshedWhenTheCodeHasNeverBeenRead()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());

    // Then
    Assert.Equal(MapText.NeverRefreshed, map.StatusText);
  }

  [Fact]
  public void StatusText_ShowsTheLastRefreshedTimeWhenThereIsOne()
  {
    // Given
    DateTimeOffset lastRefreshedAt = new DateTimeOffset(2026, 11, 24, 9, 30, 0, TimeSpan.Zero);
    SoftwareSystem system = SoftwareSystem.Restore(
      ItemId.Parse("shop"),
      "Shop",
      null,
      null,
      lastRefreshedAt,
      Array.Empty<Component>());

    OpenSystem openSystem = new OpenSystem(system, "/systems/shop", new FakeSystemFolderStore(), new FakeCodeLocationSettings());

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());

    // Then
    string expected = string.Format(CultureInfo.CurrentCulture, MapText.LastRefreshedFormat, lastRefreshedAt.ToLocalTime());
    Assert.Equal(expected, map.StatusText);
  }

  [Fact]
  public async Task EditSystemDetails_WhenConfirmed_ChangesTheSystemAndMarksItUnsaved()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs);
    string newName = "Web shop";
    string? idShownInDialog = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      SystemDetailsDialogViewModel dialog = (SystemDetailsDialogViewModel)dialogViewModel;
      idShownInDialog = dialog.IdText;
      dialog.IdText = "web-shop";
      dialog.Name = newName;
      return dialog.Confirm();
    });

    // When
    await map.EditSystemDetailsCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("shop", idShownInDialog);
    Assert.Equal("web-shop", openSystem.System.Id.Value);
    Assert.Equal(newName, openSystem.System.Name);
    Assert.IsType<EditSystemDetailsChange>(openSystem.PendingChanges[^1]);
  }

  [Fact]
  public async Task SetCodeLocation_KeptOnThisMachine_DoesNotMarkUnsaved()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenSystem openSystem = NewSavedOpenSystem(null, null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs);
    string codePath = Path.GetFullPath("/code/shop");
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodeLocationDialogViewModel dialog = (CodeLocationDialogViewModel)dialogViewModel;
      dialog.CodePath = codePath;
      dialog.IsShared = false;
      return dialog.Confirm();
    });

    // When
    await map.SetCodeLocationCommand.ExecuteAsync(null);

    // Then
    Assert.False(openSystem.HasUnsavedChanges);
    Assert.Equal(codePath, openSystem.CodeLocation);
    Assert.Contains(codePath, map.CodeLocationText);
  }

  [Fact]
  public async Task SetCodeLocation_KeptShared_MarksUnsaved()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenSystem openSystem = NewSavedOpenSystem(null, null);
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs);
    string codePath = Path.GetFullPath("/systems/shop-code");
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodeLocationDialogViewModel dialog = (CodeLocationDialogViewModel)dialogViewModel;
      dialog.CodePath = codePath;
      dialog.IsShared = true;
      return dialog.Confirm();
    });

    // When
    await map.SetCodeLocationCommand.ExecuteAsync(null);

    // Then
    Assert.True(openSystem.HasUnsavedChanges);
    Assert.Equal(codePath, openSystem.CodeLocation);
  }

  [Fact]
  public async Task SetCodeLocation_SwitchingWhichIsUsed_ChangesTheCodeLocationShown()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    string machinePath = Path.GetFullPath("/code/shop");
    OpenSystem openSystem = NewSavedOpenSystem(machinePath, "../shop-code");
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs);
    string sharedPath = Path.GetFullPath("/systems/shop-code");
    bool wasSwitchOffered = false;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodeLocationDialogViewModel dialog = (CodeLocationDialogViewModel)dialogViewModel;
      wasSwitchOffered = dialog.HasBoth;
      dialog.CodePath = string.Empty;
      dialog.IsUsingShared = true;
      return dialog.Confirm();
    });

    // When
    await map.SetCodeLocationCommand.ExecuteAsync(null);

    // Then
    Assert.True(wasSwitchOffered);
    Assert.Equal(sharedPath, openSystem.CodeLocation);
    Assert.Contains(sharedPath, map.CodeLocationText);
  }

  [Fact]
  public void OpenComponent_ReusesTheSameLevelWhenOpenedAgain()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.Apply(new AddComponentChange(ordersId, "Orders", null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());
    map.OpenComponent(ordersId);
    MapLevelViewModel firstTime = map.Level;

    // When
    map.OpenComponent(ordersId);

    // Then
    Assert.Same(firstTime, map.Level);
  }

  [Fact]
  public void Breadcrumbs_OnTheSystemLevel_AreJustTheSystem()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();

    // When
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());

    // Then
    BreadcrumbViewModel crumb = Assert.Single(map.Breadcrumbs);
    Assert.Equal("Shop", crumb.Text);
    Assert.True(crumb.IsCurrent);
  }

  [Fact]
  public void Breadcrumbs_InAComponent_AreTheSystemThenTheComponent()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.Apply(new AddComponentChange(ordersId, "Orders", null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());

    // When
    map.OpenComponent(ordersId);

    // Then
    Assert.Equal(new[] { "Shop", "Orders" }, map.Breadcrumbs.Select(crumb => crumb.Text));
    Assert.Equal(new[] { false, true }, map.Breadcrumbs.Select(crumb => crumb.IsCurrent));
  }

  [Fact]
  public void GoToSystemLevel_ShowsTheSystemLevel()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.Apply(new AddComponentChange(ordersId, "Orders", null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());
    MapLevelViewModel systemLevel = map.Level;
    map.OpenComponent(ordersId);

    // When
    map.Breadcrumbs[0].Command.Execute(null);

    // Then
    Assert.Same(systemLevel, map.Level);
    Assert.Single(map.Breadcrumbs);
  }

  [Fact]
  public void Breadcrumbs_FollowASystemRename()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());

    // When
    openSystem.Apply(new EditSystemDetailsChange(ItemId.Parse("shop"), "Store", null));

    // Then
    Assert.Equal("Store", Assert.Single(map.Breadcrumbs).Text);
  }

  [Fact]
  public void RemovingAComponent_DropsItsLevel()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.Apply(new AddComponentChange(ordersId, "Orders", null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());
    map.OpenComponent(ordersId);
    MapLevelViewModel firstLevel = map.Level;
    map.GoToSystemLevelCommand.Execute(null);
    openSystem.Apply(new RemoveComponentChange(ordersId));
    openSystem.Apply(new AddComponentChange(ordersId, "Orders again", null));

    // When
    map.OpenComponent(ordersId);

    // Then
    Assert.NotSame(firstLevel, map.Level);
  }

  [Fact]
  public void ChangingAComponentsId_KeepsItsLevelUnderTheNewId()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("orders-service");
    openSystem.Apply(new AddComponentChange(oldId, "Orders", null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());
    map.OpenComponent(oldId);
    ComponentLevelViewModel firstLevel = (ComponentLevelViewModel)map.Level;
    map.GoToSystemLevelCommand.Execute(null);
    openSystem.Apply(new EditComponentChange(oldId, newId, "Orders service", null));

    // When
    map.OpenComponent(newId);

    // Then
    Assert.Same(firstLevel, map.Level);
    Assert.Equal(newId, firstLevel.ComponentId);
  }

  private static OpenSystem NewSavedOpenSystem(string? machinePath, string? sharedPath)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.SetSharedCodeLocation(sharedPath);
    MachineCodeLocation machine = new MachineCodeLocation(machinePath, null);
    string folderPath = Path.GetFullPath("/systems/shop");
    return new OpenSystem(system, folderPath, new FakeSystemFolderStore(), new FakeCodeLocationSettings(), machine);
  }

  private static OpenSystem NewOpenSystem()
  {
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    return sessions.CreateNew("shop", "Shop", null);
  }
}
