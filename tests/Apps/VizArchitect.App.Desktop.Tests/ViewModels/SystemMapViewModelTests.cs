using VizArchitect.App.Desktop.Text;
using System.Globalization;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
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
  public async Task AddComponent_WhenConfirmed_ShowsANewBoxAndKeepsTheSystemUnsaved()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenSystem openSystem = NewOpenSystem();
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs);
    string name = "Orders";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
      dialog.IdText = "orders";
      dialog.Name = name;
      return dialog.Confirm();
    });

    // When
    await map.AddComponentCommand.ExecuteAsync(null);

    // Then
    ComponentBoxViewModel box = Assert.Single(map.Boxes);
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
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs);
    map.SelectedBox = map.Boxes[0];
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
    await map.EditComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("orders", idShownInDialog);
    Assert.Equal(newName, Assert.Single(map.Boxes).Name);
  }

  [Fact]
  public async Task RemoveComponent_RemovesTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(true);
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs);
    map.SelectedBox = map.Boxes[0];

    // When
    await map.RemoveComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Empty(map.Boxes);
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
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs);
    map.SelectedBox = map.Boxes[0];

    // When
    await map.RemoveComponentCommand.ExecuteAsync(null);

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
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs);
    map.SelectedBox = map.Boxes[0];

    // When
    await map.RemoveComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Single(map.Boxes);
    Assert.Single(openSystem.System.Components);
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
  public void EditComponent_ThatChangesTheId_GivesTheNewBoxThePreviousKey()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ItemId oldId = ItemId.Parse("orders");
    ItemId newId = ItemId.Parse("orders-api");
    openSystem.Apply(new AddComponentChange(oldId, "Orders", null));
    openSystem.Apply(new AddComponentChange(ItemId.Parse("billing"), "Billing", null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());

    // When
    openSystem.Apply(new EditComponentChange(oldId, newId, "Orders API", null));

    // Then
    ComponentBoxViewModel renamedBox = map.Boxes.Single(box => box.Key == newId.Value);
    ComponentBoxViewModel otherBox = map.Boxes.Single(box => box.Key == "billing");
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
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());

    // When
    openSystem.Apply(new EditComponentChange(id, id, "Orders API", null));

    // Then
    Assert.Null(Assert.Single(map.Boxes).PreviousKey);
  }

  [Fact]
  public async Task RenameComponent_OpensTheRenameDialogForTheSelectedBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, dialogs);
    map.SelectedBox = map.Boxes[0];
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
    await map.RenameComponentCommand.ExecuteAsync(null);

    // Then
    Assert.Equal("orders", idShownInDialog);
    Assert.Equal(newName, Assert.Single(map.Boxes).Name);
  }

  [Fact]
  public void RenameComponent_IsDisabledWithNothingSelected()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());

    // When
    bool canRenameWithNothingSelected = map.RenameComponentCommand.CanExecute(null);
    map.SelectedBox = map.Boxes[0];
    bool canRenameWithABoxSelected = map.RenameComponentCommand.CanExecute(null);

    // Then
    Assert.False(canRenameWithNothingSelected);
    Assert.True(canRenameWithABoxSelected);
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
