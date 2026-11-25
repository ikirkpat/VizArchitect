using VizArchitect.App.Desktop.Text;
using System.Globalization;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class SystemLevelViewModelTests
{
  [Fact]
  public async Task AddComponent_WhenConfirmed_ShowsANewBoxAndKeepsTheSystemUnsaved()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenSystem openSystem = NewOpenSystem();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing);
    string name = "Orders";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
      dialog.IdText = "orders";
      dialog.Name = name;
      return dialog.Confirm();
    });

    // When
    await level.AddComponentCommand.ExecuteAsync(null);

    // Then
    MapBoxViewModel box = Assert.Single(level.Boxes);
    Assert.Equal(name, box.Name);
    Assert.True(openSystem.HasUnsavedChanges);
  }

  [Fact]
  public async Task EditComponent_WhenConfirmed_UpdatesTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing);
    level.SelectedBox = level.Boxes[0];
    string newName = "Orders API";
    string? idShownInDialog = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
      idShownInDialog = dialog.IdText;
      dialog.Name = newName;
      return dialog.Confirm();
    });

    // When
    await level.EditComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("orders", idShownInDialog);
    Assert.Equal(newName, Assert.Single(level.Boxes).Name);
  }

  [Fact]
  public async Task RemoveComponent_RemovesTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing);
    level.SelectedBox = level.Boxes[0];

    // When
    await level.RemoveComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(level.Boxes);
    Assert.Empty(openSystem.System.Components);
  }

  [Fact]
  public async Task RemoveComponent_AsksFirstNamingItAndWhatItOwns()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    OpenSystem openSystem = NewOpenSystem();
    string name = "Orders";
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), name, null));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing);
    level.SelectedBox = level.Boxes[0];

    // When
    await level.RemoveComponentCommand.ExecuteAsync(null);

    // Then
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Equal(string.Format(CultureInfo.CurrentCulture, DialogText.RemoveComponentQuestionFormat, name), question);
  }

  [Fact]
  public async Task RemoveComponent_WhenCancelled_KeepsTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing);
    level.SelectedBox = level.Boxes[0];

    // When
    await level.RemoveComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Single(level.Boxes);
    Assert.Single(openSystem.System.Components);
  }

  [Fact]
  public void EditComponent_ThatChangesTheId_GivesTheNewBoxThePreviousKey()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("orders-api");
    openSystem.Apply(new AddComponentChange(oldId, "Orders", null));
    openSystem.Apply(new AddComponentChange(ItemId.Parse("billing"), "Billing", null));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing);

    // When
    openSystem.Apply(new EditComponentChange(oldId, newId, "Orders API", null));

    // Then
    MapBoxViewModel renamedBox = level.Boxes.Single(box => box.Key == newId.Value);
    MapBoxViewModel otherBox = level.Boxes.Single(box => box.Key == "billing");
    Assert.Equal(oldId.Value, renamedBox.PreviousKey);
    Assert.Null(otherBox.PreviousKey);
  }

  [Fact]
  public void EditComponent_ThatKeepsTheId_LeavesNoPreviousKey()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ItemId id = ItemId.Parse("orders");
    openSystem.Apply(new AddComponentChange(id, "Orders", null));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing);

    // When
    openSystem.Apply(new EditComponentChange(id, id, "Orders API", null));

    // Then
    Assert.Null(Assert.Single(level.Boxes).PreviousKey);
  }

  [Fact]
  public async Task RenameComponent_OpensTheRenameDialogForTheSelectedBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, dialogs, OpenNothing);
    level.SelectedBox = level.Boxes[0];
    string newName = "Orders API";
    string? idShownInDialog = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RenameComponentDialogViewModel dialog = (RenameComponentDialogViewModel)dialogViewModel;
      idShownInDialog = dialog.IdText;
      dialog.Name = newName;
      return dialog.Confirm();
    });

    // When
    await level.RenameComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("orders", idShownInDialog);
    Assert.Equal(newName, Assert.Single(level.Boxes).Name);
  }

  [Fact]
  public void RenameComponent_IsDisabledWithNothingSelected()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing);

    // When
    bool canRenameWithNothingSelected = level.RenameComponentCommand.CanExecute(null);
    level.SelectedBox = level.Boxes[0];
    bool canRenameWithABoxSelected = level.RenameComponentCommand.CanExecute(null);

    // Then
    Assert.False(canRenameWithNothingSelected);
    Assert.True(canRenameWithABoxSelected);
  }


  [Fact]
  public void OpenBoxCommand_OpensThatComponentsLevel()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.Apply(new AddComponentChange(ordersId, "Orders", null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());
    MapBoxViewModel ordersBox = map.Level.Boxes[0];

    // When
    map.Level.OpenBoxCommand.Execute(ordersBox);

    // Then
    ComponentLevelViewModel shown = Assert.IsType<ComponentLevelViewModel>(map.Level);
    Assert.Equal(ordersId, shown.ComponentId);
  }

  [Fact]
  public void BoxMenuItems_AreOpenEditRenameRemove()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());

    // When
    List<string> headers = map.Level.BoxMenuItems.Select(item => item.Header).ToList();

    // Then
    Assert.Equal(new[] { MapText.Open, MapText.EditComponent, MapText.RenameComponent, MapText.RemoveComponent }, headers);
  }

  [Fact]
  public void EmptyHint_IsTheAddComponentHint()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();

    // When
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing);

    // Then
    Assert.Equal(MapText.EmptySystemHint, level.EmptyHint);
    Assert.True(level.IsEmpty);
  }

  [Fact]
  public void IsEmpty_IsFalseOnceAComponentIsAdded()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), OpenNothing);
    List<string?> changedProperties = new List<string?>();
    level.PropertyChanged += (sender, args) => changedProperties.Add(args.PropertyName);

    // When
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));

    // Then
    Assert.False(level.IsEmpty);
    Assert.Contains(nameof(MapLevelViewModel.IsEmpty), changedProperties);
  }

  private static void OpenNothing(ItemId componentId)
  {
  }

  private static OpenSystem NewOpenSystem()
  {
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    return sessions.CreateNew("shop", "Shop", null);
  }
}
