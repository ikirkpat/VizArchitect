using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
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
  public void RemoveComponent_RemovesTheBox()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.Apply(new AddComponentChange(ItemId.Parse("orders"), "Orders", null));
    SystemMapViewModel map = new SystemMapViewModel(openSystem, new ScriptedDialogService());
    map.SelectedBox = map.Boxes[0];

    // When
    map.RemoveComponentCommand.Execute(null);

    // Then
    Assert.Empty(map.Boxes);
    Assert.Empty(openSystem.System.Components);
  }

  private static OpenSystem NewOpenSystem()
  {
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    return sessions.CreateNew("shop", "Shop", null);
  }
}
