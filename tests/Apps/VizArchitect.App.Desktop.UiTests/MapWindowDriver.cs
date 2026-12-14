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
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

/// <summary>
/// Shows a main window with a small system on it, and finds the spots to drive it with the mouse
/// and keys.
/// </summary>
internal static class MapWindowDriver
{
  /// <summary>The id of the "orders" component the shop window starts with.</summary>
  public static readonly ItemId OrdersId = ItemId.Parse("orders");

  /// <summary>The id of the "billing" component the shop window starts with.</summary>
  public static readonly ItemId BillingId = ItemId.Parse("billing");

  /// <summary>The name of the system the shop window starts on.</summary>
  public const string ShopName = "Shop";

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
    viewModel = TestWindows.NewPrimary(dialogs, sessions);
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = ShopName;
      return dialog.Confirm();
    });

    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    foreach (ItemId componentId in new[] { OrdersId, BillingId })
    {
      AddComponent(viewModel, dialogs, componentId.Value);
    }

    window.UpdateLayout();
    return window;
  }

  /// <summary>Adds a component with this id (also its name) on the system level shown in this window.</summary>
  public static void AddComponent(MainWindowViewModel viewModel, ScriptedDialogService dialogs, string componentId)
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

  /// <summary>A find result for the component with this id, on the level being shown.</summary>
  public static FoundItemDto FoundComponent(string componentId)
  {
    ItemId id = ItemId.Parse(componentId);
    return new FoundItemDto(componentId, "«component»", Array.Empty<string>(), FoundPlace.CurrentLevel, null, id, null);
  }

  /// <summary>The platform's command key: Cmd on macOS, Ctrl elsewhere.</summary>
  public static RawInputModifiers CommandKey()
  {
    KeyModifiers commandModifiers = PlatformKeys.CommandModifiers();
    return commandModifiers == KeyModifiers.Meta ? RawInputModifiers.Meta : RawInputModifiers.Control;
  }

  /// <summary>The center of this control, in the coordinates of <paramref name="relativeTo"/>.</summary>
  public static Point CenterOf(Control control, Visual relativeTo)
  {
    Point controlCenter = new Point(control.Bounds.Width / 2, control.Bounds.Height / 2);
    return control.TranslatePoint(controlCenter, relativeTo)!.Value;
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
