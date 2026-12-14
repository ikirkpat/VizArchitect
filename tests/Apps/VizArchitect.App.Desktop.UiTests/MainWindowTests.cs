using VizArchitect.App.Desktop.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.Input;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;

namespace VizArchitect.App.Desktop.UiTests;

public class MainWindowTests
{
  [AvaloniaFact]
  public void Startup_ShowsNoSystemAndAFileMenu()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, new ScriptedDialogService(), new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);

    // When
    window.Show();

    // Then
    MenuItem newSystem = window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!;
    MenuItem openSystem = window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!;
    MenuItem save = window.FindControl<MenuItem>(MainWindow.SaveMenuItemName)!;
    MenuItem exit = window.FindControl<MenuItem>(MainWindow.ExitMenuItemName)!;
    Assert.Equal(WindowText.AppName, window.Title);
    Assert.Equal(WindowText.NewSystem, newSystem.Header);
    Assert.Equal(WindowText.OpenSystem, openSystem.Header);
    Assert.Equal(WindowText.Save, save.Header);
    Assert.False(save.IsEffectivelyEnabled);
    Assert.Equal(WindowText.Exit, exit.Header);
  }

  [AvaloniaFact]
  public void FileMenu_ShowsTheShortcutsOnNewOpenAndSave()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, new ScriptedDialogService(), new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);

    // When
    window.Show();

    // Then
    KeyModifiers commandModifiers = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
    MenuItem newSystem = window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!;
    MenuItem openSystem = window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!;
    MenuItem save = window.FindControl<MenuItem>(MainWindow.SaveMenuItemName)!;
    Assert.Equal(new KeyGesture(Key.N, commandModifiers), newSystem.InputGesture);
    Assert.Equal(new KeyGesture(Key.O, commandModifiers), openSystem.InputGesture);
    Assert.Equal(new KeyGesture(Key.S, commandModifiers), save.InputGesture);
  }

  [AvaloniaFact]
  public void EditMenu_HasEditSystemCodeLocationWithItsShortcut()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, new ScriptedDialogService(), new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);

    // When
    window.Show();

    // Then
    KeyModifiers commandModifiers = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
    MenuItem editMenu = window.FindControl<MenuItem>(MainWindow.EditMenuName)!;
    MenuItem editCodeLocation = window.FindControl<MenuItem>(MainWindow.EditSystemCodeLocationMenuItemName)!;
    Assert.Equal(WindowText.Edit, editMenu.Header);
    Assert.Equal(WindowText.EditSystemCodeLocation, editCodeLocation.Header);
    Assert.Equal(new KeyGesture(Key.L, commandModifiers | KeyModifiers.Shift), editCodeLocation.InputGesture);
    Assert.False(editCodeLocation.IsEffectivelyEnabled);
  }

  [AvaloniaFact]
  public void ViewMenu_ShowsFitToViewAndResetLayoutShortcuts()
  {
    // Given
    MainWindowViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), new ScriptedDialogService(), new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);

    // When
    window.Show();

    // Then
    KeyModifiers commandModifiers = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
    MenuItem fitToView = window.FindControl<MenuItem>(MainWindow.FitToViewMenuItemName)!;
    MenuItem resetLayout = window.FindControl<MenuItem>(MainWindow.ResetLayoutMenuItemName)!;
    Assert.Equal(new KeyGesture(Key.D0, commandModifiers), fitToView.InputGesture);
    Assert.Equal(new KeyGesture(Key.L, commandModifiers), resetLayout.InputGesture);
  }

  [AvaloniaFact]
  public void EditMenu_RefreshAllCode_HasCtrlR_AndRuns()
  {
    // Given
    FakeSystemSessions sessions = new FakeSystemSessions();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    KeyModifiers commandModifiers = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
    RawInputModifiers rawModifiers = commandModifiers == KeyModifiers.Meta ? RawInputModifiers.Meta : RawInputModifiers.Control;

    // When
    window.KeyPress(Key.R, rawModifiers, PhysicalKey.R, "r");
    Dispatcher.UIThread.RunJobs();

    // Then
    MenuItem refreshAll = window.FindControl<MenuItem>(MainWindow.RefreshAllCodeMenuItemName)!;
    Assert.Equal(WindowText.RefreshAllCode, refreshAll.Header);
    Assert.Equal(new KeyGesture(Key.R, commandModifiers), refreshAll.InputGesture);
    Assert.Equal(1, sessions.Created[0].RefreshAllCount);
  }

  [AvaloniaFact]
  public void EditMenu_HasEditSystem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    string newName = "Web shop";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    dialogs.AnswerDialog(dialogViewModel =>
    {
      SystemDetailsDialogViewModel dialog = (SystemDetailsDialogViewModel)dialogViewModel;
      dialog.Name = newName;
      return dialog.Confirm();
    });
    window.Show();
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // When
    window.FindControl<MenuItem>(MainWindow.EditSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.UnsavedMark + newName + WindowText.TitleSeparator + WindowText.AppName, window.Title);
  }
}
