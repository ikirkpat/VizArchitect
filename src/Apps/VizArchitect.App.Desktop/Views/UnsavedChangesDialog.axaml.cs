using Avalonia.Controls;
using Avalonia.Interactivity;
using VizArchitect.App.Desktop.Dialogs;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// Asks whether to save, discard or keep unsaved work. Closes with the user's
/// <see cref="UnsavedChoice"/>.
/// </summary>
public partial class UnsavedChangesDialog : Window
{
  /// <summary>
  /// Creates the dialog, for the designer.
  /// </summary>
  public UnsavedChangesDialog()
    : this(true)
  {
  }

  /// <summary>
  /// Creates the dialog.
  /// </summary>
  /// <param name="canDiscard">Whether to offer Discard.</param>
  public UnsavedChangesDialog(bool canDiscard)
  {
    InitializeComponent();
    DiscardButton.IsVisible = canDiscard;
  }

  private void OnSave(object? sender, RoutedEventArgs args) => Close(UnsavedChoice.Save);

  private void OnDiscard(object? sender, RoutedEventArgs args) => Close(UnsavedChoice.Discard);

  private void OnCancel(object? sender, RoutedEventArgs args) => Close(UnsavedChoice.Cancel);
}
