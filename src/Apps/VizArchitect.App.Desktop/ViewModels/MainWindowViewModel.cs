using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The main window: its title, the File menu's commands, and the map of the open system.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
  private readonly SystemSessions sessions;
  private readonly IDialogService dialogs;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(Title))]
  [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
  private SystemMapViewModel? map;

  /// <summary>
  /// Creates the main window's view model with no system open.
  /// </summary>
  public MainWindowViewModel(SystemSessions sessions, IDialogService dialogs)
  {
    this.sessions = sessions;
    this.dialogs = dialogs;
  }

  /// <summary>
  /// Raised when the window should close.
  /// </summary>
  public event EventHandler? CloseRequested;

  /// <summary>
  /// The window title: the open system's name, marked while there's unsaved work.
  /// </summary>
  public string Title
  {
    get
    {
      if (Map is null)
      {
        return WindowText.AppName;
      }

      OpenSystem openSystem = Map.OpenSystem;
      string unsavedMark = openSystem.HasUnsavedChanges ? WindowText.UnsavedMark : string.Empty;
      return unsavedMark + openSystem.System.Name + WindowText.TitleSeparator + WindowText.AppName;
    }
  }

  [RelayCommand]
  private async Task NewSystem()
  {
    NewSystemDialogViewModel dialog = new NewSystemDialogViewModel(sessions);
    bool isConfirmed = await dialogs.ShowDialog(dialog);
    if (!isConfirmed || dialog.CreatedSystem is null)
    {
      return;
    }

    Show(dialog.CreatedSystem);
  }

  [RelayCommand]
  private void OpenSystem()
  {
  }

  [RelayCommand(CanExecute = nameof(CanSave))]
  private void Save()
  {
  }

  private bool CanSave() => Map is not null;

  [RelayCommand]
  private void Exit()
  {
    CloseRequested?.Invoke(this, EventArgs.Empty);
  }

  private void Show(OpenSystem openSystem)
  {
    openSystem.Changed += OnOpenSystemChanged;
    Map = new SystemMapViewModel(openSystem, dialogs);
  }

  private void OnOpenSystemChanged(object? sender, EventArgs args)
  {
    OnPropertyChanged(nameof(Title));
    SaveCommand.NotifyCanExecuteChanged();
  }
}
