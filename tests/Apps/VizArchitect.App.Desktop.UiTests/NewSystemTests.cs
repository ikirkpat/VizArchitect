using VizArchitect.App.Desktop.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.UiTests;

public class NewSystemTests
{
  [AvaloniaFact]
  public void FileNewSystem_OpensAnEmptyMapWithStarredTitleAndNeverRefreshed()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs);
    MainWindow window = new MainWindow(viewModel);
    string name = "Shop";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = name;
      return dialog.Confirm();
    });
    window.Show();

    // When
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);

    // Then
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    TextBlock status = mapView.FindControl<TextBlock>(SystemMapView.StatusTextName)!;
    Assert.Equal(WindowText.UnsavedMark + name + WindowText.TitleSeparator + WindowText.AppName, window.Title);
    Assert.True(mapView.IsEffectivelyVisible);
    Assert.Equal(MapText.NeverRefreshed, status.Text);
  }
}
