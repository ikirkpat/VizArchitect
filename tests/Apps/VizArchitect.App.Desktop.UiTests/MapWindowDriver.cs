using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;

namespace VizArchitect.App.Desktop.UiTests;

/// <summary>
/// Shows a main window with a small system on it, and drives the map with the mouse and keys, for
/// the tab and window tests.
/// </summary>
internal static class MapWindowDriver
{
  /// <summary>Shows a window on a new system "Shop" with the components "orders" and "billing".</summary>
  public static MainWindow ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel)
  {
    return ShowShopWithOrdersAndBilling(out viewModel, out _, out _);
  }

  /// <summary>
  /// Shows a window on a new system "Shop" with the components "orders" and "billing", and hands
  /// back the dialog fake and sessions behind it.
  /// </summary>
  public static MainWindow ShowShopWithOrdersAndBilling(
    out MainWindowViewModel viewModel,
    out ScriptedDialogService dialogs,
    out FakeSystemSessions sessions)
  {
    dialogs = new ScriptedDialogService();
    sessions = new FakeSystemSessions();
    viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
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
    foreach (string componentId in new[] { "orders", "billing" })
    {
      dialogs.AnswerDialog(dialogViewModel =>
      {
        ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
        dialog.IdText = componentId;
        dialog.Name = componentId;
        return dialog.Confirm();
      });

      ((SystemLevelViewModel)viewModel.Map!.Level).AddComponentCommand.Execute(null);
      Dispatcher.UIThread.RunJobs();
    }

    window.UpdateLayout();
    return window;
  }

  /// <summary>The platform's command key: Cmd on macOS, Ctrl elsewhere.</summary>
  public static RawInputModifiers CommandKey()
  {
    KeyModifiers commandModifiers = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
    return commandModifiers == KeyModifiers.Meta ? RawInputModifiers.Meta : RawInputModifiers.Control;
  }

  /// <summary>The center of the box with this key, in window coordinates.</summary>
  public static Point BoxCenter(MainWindow window, MapCanvas canvas, string key)
  {
    Point canvasPoint = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[key].Center);
    return canvas.TranslatePoint(canvasPoint, window)!.Value;
  }

  /// <summary>Double-clicks the box with this key while holding the given keys.</summary>
  public static void DoubleClickBox(MainWindow window, MapCanvas canvas, string key, RawInputModifiers modifiers)
  {
    Point center = BoxCenter(window, canvas, key);
    window.MouseDown(center, MouseButton.Left, modifiers);
    window.MouseUp(center, MouseButton.Left, modifiers);
    window.MouseDown(center, MouseButton.Left, modifiers);
    window.MouseUp(center, MouseButton.Left, modifiers);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  /// <summary>The map canvas shown in this window.</summary>
  public static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }
}
