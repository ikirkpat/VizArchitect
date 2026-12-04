namespace VizArchitect.App.Desktop.Dialogs;

/// <summary>
/// Shows short messages that confirm what just happened, without stopping the user: each one fades
/// on its own after a few seconds and can be closed early, and newer ones stack on older ones. View
/// models use it so they can be tested without a real window.
/// </summary>
public interface IToastService
{
  /// <summary>
  /// Shows a toast with this message.
  /// </summary>
  void Show(string message);
}
