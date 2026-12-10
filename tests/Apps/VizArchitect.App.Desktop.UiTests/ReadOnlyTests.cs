using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class ReadOnlyTests
{
  private static readonly DateTimeOffset TwentyToEleven = new DateTime(2026, 11, 30, 10, 42, 0, DateTimeKind.Local);
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");

  [AvaloniaFact]
  public async Task WhenAnotherAppHoldsTheLock_TheBannerShowsWithTakeOver_AndEditMenuItemsAreDisabled()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = SavedSystem();
    MainWindow window = await ShowWindowWith(openSystem, dialogs);
    bool wasBannerShown = window.FindControl<Border>(MainWindow.LockBannerName)!.IsVisible;

    // When
    openSystem.LockBy(EditLockHolder.CliSession, TwentyToEleven);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.False(wasBannerShown);
    Assert.True(window.FindControl<Border>(MainWindow.LockBannerName)!.IsVisible);
    TextBlock bannerText = window.FindControl<TextBlock>(MainWindow.LockBannerTextName)!;
    Assert.Equal("Read only: the command-line app is editing this system (since 10:42).", bannerText.Text);
    Assert.True(window.FindControl<Button>(MainWindow.TakeOverButtonName)!.IsVisible);
    Assert.False(CanRun(window, MainWindow.EditSystemCodeLocationMenuItemName));
    Assert.False(CanRun(window, MainWindow.RefreshAllCodeMenuItemName));
    Assert.True(CanRun(window, MainWindow.FindMenuItemName));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    Assert.False(mapView.FindControl<Button>(SystemMapView.EditSystemDetailsButtonName)!.IsEffectivelyEnabled);
  }

  [AvaloniaFact]
  public async Task TakeOver_ConfirmedHidesTheBannerAndEnablesEditing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = SavedSystem();
    MainWindow window = await ShowWindowWith(openSystem, dialogs);
    openSystem.LockBy(EditLockHolder.CliSession, TwentyToEleven);
    Dispatcher.UIThread.RunJobs();
    dialogs.AnswerConfirm(true);

    // When
    IAsyncRelayCommand takeOver = (IAsyncRelayCommand)window.FindControl<Button>(MainWindow.TakeOverButtonName)!.Command!;
    await takeOver.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.False(window.FindControl<Border>(MainWindow.LockBannerName)!.IsVisible);
    Assert.True(CanRun(window, MainWindow.EditSystemCodeLocationMenuItemName));
  }

  [AvaloniaFact]
  public async Task ReadOnly_WithAPlanOpen_PaletteAndPlanWritesAreOff()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = SavedSystem();
    PlanDto payments = new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), TwentyToEleven, TwentyToEleven, FakePlans.InPlansFolder(PlanId), null);
    openSystem.StartWithPlans(payments);
    openSystem.OpenPlanId = PlanId;
    MainWindow window = await ShowWindowWith(openSystem, dialogs);
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PalettePanel palette = mapView.FindControl<PalettePanel>(SystemMapView.PaletteName)!;
    bool wasPaletteShown = palette.IsVisible;

    // When
    openSystem.LockBy(EditLockHolder.CliSession, TwentyToEleven);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.True(wasPaletteShown);
    Assert.False(palette.IsVisible);
    Assert.False(CanRun(window, MainWindow.NewPlanMenuItemName));
    Assert.False(CanRun(window, MainWindow.EditPlanMenuItemName));
    Assert.False(CanRun(window, MainWindow.DeletePlanMenuItemName));
    Assert.True(CanRun(window, MainWindow.OpenPlanMenuItemName));
    Assert.True(CanRun(window, MainWindow.ClosePlanMenuItemName));
  }

  [AvaloniaFact]
  public async Task ReadOnly_CommentStillWorks()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ItemId ordersId = ItemId.Parse("orders");
    ComponentDto[] components = { new ComponentDto(ordersId, "Orders", null, Array.Empty<BuildUnitDto>(), null) };
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { Components = components };
    FakeOpenSystem openSystem = new FakeOpenSystem(shop, Path.GetFullPath("/systems/shop"), false);
    PlanDto payments = new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), TwentyToEleven, TwentyToEleven, FakePlans.InPlansFolder(PlanId), null);
    openSystem.StartWithPlans(payments);
    openSystem.OpenPlanId = PlanId;
    MainWindow window = await ShowWindowWith(openSystem, dialogs);
    openSystem.LockBy(EditLockHolder.CliSession, TwentyToEleven);
    Dispatcher.UIThread.RunJobs();
    MapLevelViewModel level = ((MainWindowViewModel)window.DataContext!).Map!.Level;
    level.Selection.Replace(level.Boxes.Single(box => box.Key == ordersId.Value));
    dialogs.AnswerComment("Why?");

    // When
    MapMenuItemViewModel comment = level.BoxMenuItems.Single(item => item.Header == MapText.Comment);
    await ((IAsyncRelayCommand)comment.Command!).ExecuteAsync(null);

    // Then
    Assert.False(openSystem.CanEdit);
    Assert.Single(openSystem.NoteWrites);
  }

  // A menu item in a closed menu never reads as enabled, so its bound command is asked instead.
  private static bool CanRun(MainWindow window, string menuItemName)
  {
    MenuItem menuItem = window.FindControl<MenuItem>(menuItemName)!;
    return menuItem.Command!.CanExecute(menuItem.CommandParameter);
  }

  private static FakeOpenSystem SavedSystem()
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    return new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, folderPath, false);
  }

  private static async Task<MainWindow> ShowWindowWith(FakeOpenSystem openSystem, ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(openSystem.FolderPath!, openSystem);
    dialogs.AnswerSystemFileToOpen(openSystem.FolderPath);
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    IAsyncRelayCommand openSystemCommand = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!;
    await openSystemCommand.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }
}
