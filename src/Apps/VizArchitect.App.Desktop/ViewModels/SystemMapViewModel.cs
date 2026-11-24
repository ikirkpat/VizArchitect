using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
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
  [NotifyCanExecuteChangedFor(nameof(RemoveComponentCommand))]
  private ComponentBoxViewModel? selectedBox;

  /// <summary>
  /// Creates the map for an open system.
  /// </summary>
  public SystemMapViewModel(OpenSystem openSystem, IDialogService dialogs)
  {
    OpenSystem = openSystem;
    this.dialogs = dialogs;

    ReloadBoxes();
    openSystem.Changed += (sender, args) => ReloadBoxes();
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
  public string StatusText => MapText.NeverRefreshed;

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
  private void RemoveComponent()
  {
    Component component = SelectedComponent();
    OpenSystem.Apply(new RemoveComponentChange(component.Id));
  }

  private bool HasSelectedBox() => SelectedBox is not null;

  private Component SelectedComponent()
  {
    ItemId selectedId = SelectedBox!.ComponentId;
    return OpenSystem.System.Components.Single(component => component.Id == selectedId);
  }

  private void ReloadBoxes()
  {
    string? selectedKey = SelectedBox?.Key;

    Boxes.Clear();
    foreach (Component component in OpenSystem.System.Components)
    {
      Boxes.Add(new ComponentBoxViewModel(component));
    }

    SelectedBox = Boxes.FirstOrDefault(box => box.Key == selectedKey);
  }
}
