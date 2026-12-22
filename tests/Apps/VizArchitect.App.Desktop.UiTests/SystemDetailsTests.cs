using VizArchitect.App.Desktop.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Domain.Common;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;

namespace VizArchitect.App.Desktop.UiTests;

public class SystemDetailsTests
{
  [AvaloniaFact]
  public void EditSystemDetails_UpdatesTheWindowTitle()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = TestWindows.NewPrimary(dialogs, sessions);
    MainWindow window = new MainWindow(viewModel);
    string newName = "Web shop";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    dialogs.AnswerDialog(dialogViewModel =>
    {
      SystemDetailsDialogViewModel dialog = (SystemDetailsDialogViewModel)dialogViewModel;
      dialog.Name = newName;
      return dialog.Confirm();
    });
    window.Show();
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // When
    window.FindControl<MenuItem>(MainWindow.EditSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.UnsavedMark + newName + WindowText.TitleSeparator + WindowText.AppName, window.Title);
  }

  [AvaloniaFact]
  public void MapView_HasNoEditSystemOrRefreshButtons()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = TestWindows.NewPrimary(dialogs);
    MainWindow window = new MainWindow(viewModel);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.Show();

    // When
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    Assert.Null(mapView.FindControl<Button>("EditSystemDetailsButton"));
    Assert.Null(mapView.FindControl<Button>("RefreshAllCodeButton"));
  }

  [AvaloniaFact]
  public async Task EditSystem_ShowsWhereCodeArtifactsAreSavedAndSetsTheChoice()
  {
    // Given
    Window owner = new Window();
    owner.Show();
    string folder = Path.GetFullPath("/artifacts/shop");
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, folder);
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => owner);
    SystemDetailsDialogViewModel dialogViewModel = new SystemDetailsDialogViewModel(openSystem, dialogs);

    // When
    Task<bool> showing = dialogs.ShowDialog(dialogViewModel);
    Dispatcher.UIThread.RunJobs();
    Window dialog = Assert.Single(owner.OwnedWindows);
    TextBox folderBox = dialog.FindControl<TextBox>(SystemDetailsDialog.ArtifactsFolderBoxName)!;
    string? folderShown = folderBox.Text;
    bool isFolderShownAtFirst = folderBox.IsEffectivelyVisible;
    dialog.FindControl<RadioButton>(SystemDetailsDialog.SystemFilesChoiceName)!.IsChecked = true;
    Dispatcher.UIThread.RunJobs();
    bool isFolderShownAfter = folderBox.IsEffectivelyVisible;
    ClickOk(dialog);

    // Then
    Assert.IsType<SystemDetailsDialog>(dialog);
    Assert.Equal(folder, folderShown);
    Assert.True(isFolderShownAtFirst);
    Assert.False(isFolderShownAfter);
    Assert.True(await showing);
    Assert.Equal(CodeArtifactsStorage.SystemFiles, openSystem.Current.CodeArtifacts);
  }

  private static void ClickOk(Window dialog)
  {
    Button ok = dialog.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, DialogText.Ok));
    ok.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
  }
}
