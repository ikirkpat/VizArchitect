using System.Globalization;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class ComponentLevelViewModelTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [Fact]
  public void Boxes_AreItsComponentsBuildUnits()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.Apply(new AddBuildUnitChange(OrdersId, ItemId.Parse("api"), "Orders API", null, null));
    openSystem.Apply(new AddComponentChange(ItemId.Parse("billing"), "Billing", null));
    openSystem.Apply(new AddBuildUnitChange(ItemId.Parse("billing"), ItemId.Parse("worker"), "Billing worker", null, null));

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService());

    // Then
    MapBoxViewModel box = Assert.Single(level.Boxes);
    Assert.Equal("api", box.Key);
    Assert.Equal("Orders API", box.Name);
  }

  [Fact]
  public void Boxes_ReloadWhenABuildUnitIsAdded()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService());

    // When
    openSystem.Apply(new AddBuildUnitChange(OrdersId, ItemId.Parse("api"), "Orders API", null, null));

    // Then
    Assert.Equal("api", Assert.Single(level.Boxes).Key);
  }

  [Fact]
  public void OpenBoxCommand_CannotRun()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.Apply(new AddBuildUnitChange(OrdersId, ItemId.Parse("api"), "Orders API", null, null));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService());

    // When
    bool canOpen = level.OpenBoxCommand.CanExecute(level.Boxes[0]);

    // Then
    Assert.False(canOpen);
  }

  [Fact]
  public void Depth_IsOne()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders();

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService());

    // Then
    Assert.Equal(1, level.Depth);
  }

  [Fact]
  public void EmptyHint_IsTheAddBuildUnitHint()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders();

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService());

    // Then
    Assert.Equal(MapText.EmptyComponentHint, level.EmptyHint);
    Assert.True(level.IsEmpty);
  }

  [Fact]
  public void IsEmpty_IsFalseOnceABuildUnitIsAdded()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService());

    // When
    openSystem.Apply(new AddBuildUnitChange(OrdersId, ItemId.Parse("api"), "Orders API", null, null));

    // Then
    Assert.False(level.IsEmpty);
  }

  [Fact]
  public void MapMenuItems_AreOnlyAddBuildUnit()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders();

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService());

    // Then
    MapMenuItemViewModel item = Assert.Single(level.MapMenuItems);
    Assert.Equal(MapText.AddBuildUnit, item.Header);
  }

  [Fact]
  public async Task AddBuildUnitCommand_ShowsTheAddBuildUnitDialog()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenSystem openSystem = NewOpenSystemWithOrders();
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs);
    string? titleShown = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      BuildUnitDialogViewModel dialog = (BuildUnitDialogViewModel)dialogViewModel;
      titleShown = dialog.Title;
      dialog.IdText = "api";
      dialog.Name = "Orders API";
      return dialog.Confirm();
    });

    // When
    await level.AddBuildUnitCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(DialogText.AddBuildUnitTitle, titleShown);
    Assert.Equal("api", Assert.Single(level.Boxes).Key);
    Assert.True(openSystem.HasUnsavedChanges);
  }

  [Fact]
  public void BoxMenuItems_AreEditRenameEditCodeRemove()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders();

    // When
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService());

    // Then
    List<string> headers = level.BoxMenuItems.Select(item => item.Header).ToList();
    Assert.Equal(new[] { MapText.EditBuildUnit, MapText.RenameBuildUnit, MapText.EditCode, MapText.RemoveBuildUnit }, headers);
  }

  [Fact]
  public async Task RemoveBuildUnit_AsksFirstThenRemovesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    OpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.Apply(new AddBuildUnitChange(OrdersId, ItemId.Parse("api"), "Orders API", null, null));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs);
    level.SelectedBox = level.Boxes[0];

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Equal(string.Format(CultureInfo.CurrentCulture, DialogText.RemoveBuildUnitQuestionFormat, "Orders API"), question);
    Assert.Empty(level.Boxes);
    Assert.Empty(openSystem.System.Components[0].BuildUnits);
  }

  [Fact]
  public async Task RemoveBuildUnit_Cancelled_KeepsIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    OpenSystem openSystem = NewOpenSystemWithOrders();
    openSystem.Apply(new AddBuildUnitChange(OrdersId, ItemId.Parse("api"), "Orders API", null, null));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, dialogs);
    level.SelectedBox = level.Boxes[0];

    // When
    await level.RemoveSelectedCommand.ExecuteAsync(null);

    // Then
    Assert.Single(level.Boxes);
  }

  [Fact]
  public void Reload_GivesARenamedBuildUnitItsPreviousKey()
  {
    // Given
    OpenSystem openSystem = NewOpenSystemWithOrders();
    ItemId oldId = ItemId.Parse("api");
    ItemId newId = ItemId.Parse("web-api");
    openSystem.Apply(new AddBuildUnitChange(OrdersId, oldId, "Orders API", null, null));
    openSystem.Apply(new AddBuildUnitChange(OrdersId, ItemId.Parse("worker"), "Worker", null, null));
    ComponentLevelViewModel level = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService());

    // When
    openSystem.Apply(new EditBuildUnitChange(OrdersId, oldId, newId, "Web API", null, null));

    // Then
    Assert.Equal(oldId.Value, level.Boxes.Single(box => box.Key == newId.Value).PreviousKey);
    Assert.Null(level.Boxes.Single(box => box.Key == "worker").PreviousKey);
  }

  private static OpenSystem NewOpenSystemWithOrders()
  {
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);
    openSystem.Apply(new AddComponentChange(OrdersId, "Orders", null));
    return openSystem;
  }
}
