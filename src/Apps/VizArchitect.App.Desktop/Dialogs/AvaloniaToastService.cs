using Avalonia.Controls.Notifications;

namespace VizArchitect.App.Desktop.Dialogs;

/// <summary>
/// Shows toasts in the main window's notification area.
/// </summary>
public sealed class AvaloniaToastService : IToastService
{
  /// <summary>How long a toast stays before it fades.</summary>
  public static readonly TimeSpan ShownFor = TimeSpan.FromSeconds(4);

  private readonly Func<WindowNotificationManager> notificationArea;

  /// <summary>
  /// Creates the service.
  /// </summary>
  /// <param name="notificationArea">The window's notification area, found when the first toast shows.</param>
  public AvaloniaToastService(Func<WindowNotificationManager> notificationArea)
  {
    this.notificationArea = notificationArea;
  }

  /// <inheritdoc />
  public void Show(string message)
  {
    Notification toast = new Notification(null, message, NotificationType.Information, ShownFor);
    notificationArea().Show(toast);
  }
}
