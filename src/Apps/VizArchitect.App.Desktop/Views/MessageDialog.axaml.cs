using Avalonia.Controls;
using Avalonia.Interactivity;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Tells the user something went wrong.
/// </summary>
public partial class MessageDialog : Window
{
  /// <summary>
  /// Creates the dialog showing a message.
  /// </summary>
  public MessageDialog(string message)
  {
    InitializeComponent();

    MessageText.Text = message;
  }

  private void OnOk(object? sender, RoutedEventArgs args) => Close();
}
