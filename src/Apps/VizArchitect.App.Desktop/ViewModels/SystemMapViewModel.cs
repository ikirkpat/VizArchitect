using VizArchitect.App.Desktop.Text;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The map of the open system at the System level: a box per component, and the status bar.
/// </summary>
public partial class SystemMapViewModel : ObservableObject
{
  private readonly IDialogService dialogs;

  [ObservableProperty]
  [NotifyCanExecuteChangedFor(nameof(EditComponentCommand))]
  [NotifyCanExecuteChangedFor(nameof(RenameComponentCommand))]
  [NotifyCanExecuteChangedFor(nameof(RemoveComponentCommand))]
  private ComponentBoxViewModel? selectedBox;

  /// <summary>
  /// Creates the map for an open system.
  /// </summary>
  public SystemMapViewModel(OpenSystem openSystem, IDialogService dialogs)
  {
    OpenSystem = openSystem;
    this.dialogs = dialogs;

    ReloadBoxes(null);
    openSystem.Changed += OnOpenSystemChanged;
  }

  /// <summary>
  /// The system shown.
  /// </summary>
  public OpenSystem OpenSystem { get; }

  /// <summary>
  /// One box per component.
  /// </summary>
  public ObservableCollection<ComponentBoxViewModel> Boxes { get; } = new ObservableCollection<ComponentBoxViewModel>();

  /// <summary>
  /// The status bar text: when the code was last read.
  /// </summary>
  public string StatusText
  {
    get
    {
      DateTimeOffset? lastRefreshedAt = OpenSystem.System.LastRefreshedAt;
      if (lastRefreshedAt is null)
      {
        return MapText.NeverRefreshed;
      }

      DateTimeOffset localTime = lastRefreshedAt.Value.ToLocalTime();
      return string.Format(CultureInfo.CurrentCulture, MapText.LastRefreshedFormat, localTime);
    }
  }

  /// <summary>
  /// The status bar text for the code location in use.
  /// </summary>
  public string CodeLocationText
  {
    get
    {
      string? codeLocation = OpenSystem.CodeLocation;
      if (codeLocation is null)
      {
        return MapText.NoCodeLocation;
      }

      return string.Format(CultureInfo.CurrentCulture, MapText.CodeLocationFormat, codeLocation);
    }
  }

  [RelayCommand]
  private async Task SetCodeLocation()
  {
    CodeLocationDialogViewModel dialog = new CodeLocationDialogViewModel(OpenSystem, dialogs);
    bool isConfirmed = await dialogs.ShowDialog(dialog);
    if (!isConfirmed)
    {
      return;
    }

    try
    {
      await ApplyCodeLocation(dialog);
    }
    catch (Exception exception) when (exception is DomainRuleException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
    }
  }

  [RelayCommand]
  private async Task EditSystemDetails()
  {
    SystemDetailsDialogViewModel dialog = new SystemDetailsDialogViewModel(OpenSystem);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand]
  private async Task AddComponent()
  {
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForAdd(OpenSystem);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task EditComponent()
  {
    Component component = SelectedComponent();
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForEdit(OpenSystem, component);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task RenameComponent()
  {
    Component component = SelectedComponent();
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(OpenSystem, component);
    await dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private async Task RemoveComponent()
  {
    Component component = SelectedComponent();
    string question = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveComponentQuestionFormat, component.Name);
    bool isConfirmed = await dialogs.Confirm(DialogText.RemoveComponentTitle, question, DialogText.Remove);
    if (!isConfirmed)
    {
      return;
    }

    OpenSystem.Apply(new RemoveComponentChange(component.Id));
  }

  private async Task ApplyCodeLocation(CodeLocationDialogViewModel dialog)
  {
    string? newCodePath = dialog.NewCodePath;
    if (newCodePath is null)
    {
      CodeLocationSource usedSource = dialog.IsUsingShared ? CodeLocationSource.Shared : CodeLocationSource.Machine;
      await OpenSystem.PickCodeLocationSource(usedSource);
      return;
    }

    if (dialog.IsShared)
    {
      await OpenSystem.SetSharedCodeLocation(newCodePath);
      return;
    }

    await OpenSystem.SetMachineCodeLocation(newCodePath);
  }

  private void OnOpenSystemChanged(object? sender, SystemChangedEventArgs args)
  {
    ReloadBoxes(args.Change);
    OnPropertyChanged(nameof(StatusText));
    OnPropertyChanged(nameof(CodeLocationText));
  }

  // A component whose ID just changed gets a new box key; the map keeps it where it was by its
  // previous key.
  private static string? PreviousKeyOf(Component component, ISystemChange? change)
  {
    EditComponentChange? edit = change as EditComponentChange;
    if (edit is null)
    {
      return null;
    }

    bool isThisComponent = edit.Id == component.Id;
    bool hasIdChanged = edit.CurrentId != edit.Id;
    if (!isThisComponent || !hasIdChanged)
    {
      return null;
    }

    return edit.CurrentId.Value;
  }

  private bool HasSelectedBox() => SelectedBox is not null;

  private Component SelectedComponent()
  {
    ItemId selectedId = SelectedBox!.ComponentId;
    return OpenSystem.System.Components.Single(component => component.Id == selectedId);
  }

  private void ReloadBoxes(ISystemChange? change)
  {
    string? selectedKey = SelectedBox?.Key;

    Boxes.Clear();
    foreach (Component component in OpenSystem.System.Components)
    {
      string? previousKey = PreviousKeyOf(component, change);
      Boxes.Add(new ComponentBoxViewModel(component, previousKey));
    }

    SelectedBox = Boxes.FirstOrDefault(box => box.Key == selectedKey);
  }
}
