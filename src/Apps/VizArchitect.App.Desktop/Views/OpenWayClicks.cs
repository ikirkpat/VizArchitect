using System.Windows.Input;
using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Lets a button in a list open its place the way a web browser link does: a middle-click in a
/// tab behind, the command key with the click in a tab in front, and the command key with Shift
/// in a new window. A plain click is left to the button. Set <c>OpenWayClicks.Command</c> to a
/// command that takes the <see cref="OpenWay"/>.
/// </summary>
public static class OpenWayClicks
{
  /// <summary>The command run with the way a click opens.</summary>
  public static readonly AttachedProperty<ICommand?> CommandProperty =
    AvaloniaProperty.RegisterAttached<InputElement, ICommand?>("Command", typeof(OpenWayClicks));

  static OpenWayClicks()
  {
    CommandProperty.Changed.AddClassHandler<InputElement>(OnCommandChanged);
  }

  /// <summary>
  /// The command run with the way a click on <paramref name="element"/> opens.
  /// </summary>
  public static ICommand? GetCommand(InputElement element) => element.GetValue(CommandProperty);

  /// <summary>
  /// Sets the command run with the way a click on <paramref name="element"/> opens.
  /// </summary>
  public static void SetCommand(InputElement element, ICommand? command) => element.SetValue(CommandProperty, command);

  private static void OnCommandChanged(InputElement element, AvaloniaPropertyChangedEventArgs args)
  {
    element.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
    if (args.NewValue is not null)
    {
      element.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel);
    }
  }

  // Runs before the button's own press, so a click that opens elsewhere doesn't also click it.
  private static void OnPointerPressed(object? sender, PointerPressedEventArgs args)
  {
    if (sender is not InputElement element || GetCommand(element) is not ICommand command)
    {
      return;
    }

    PointerPointProperties properties = args.GetCurrentPoint(element).Properties;
    MouseButton button = ButtonOf(properties);
    OpenWay? way = OpenGesture.WayOf(button, args.KeyModifiers, args.ClickCount, true);
    if (way is not OpenWay elsewhere || elsewhere == OpenWay.InPlace)
    {
      return;
    }

    if (command.CanExecute(elsewhere))
    {
      command.Execute(elsewhere);
    }

    args.Handled = true;
  }

  private static MouseButton ButtonOf(PointerPointProperties properties)
  {
    if (properties.IsMiddleButtonPressed)
    {
      return MouseButton.Middle;
    }

    if (properties.IsRightButtonPressed)
    {
      return MouseButton.Right;
    }

    return properties.IsLeftButtonPressed ? MouseButton.Left : MouseButton.None;
  }
}
