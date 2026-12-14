using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class ToastTests
{
  [AvaloniaFact]
  public void AddComponent_ShowsAToastNamingIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindow? window = null;
    AvaloniaToastService toasts = new AvaloniaToastService(() => window!.Toasts);
    MainWindowViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), toasts: toasts).Primary;
    window = new MainWindow(viewModel);
    window.Show();
    StartSystem(window, dialogs);

    // When
    ((FakeOpenSystem)viewModel.Map!.OpenSystem).AddComponent(ItemId.Parse("orders"), "Orders", null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    List<string?> messages = window.GetVisualDescendants()
      .OfType<NotificationCard>()
      .Select(card => (card.Content as Notification)?.Message)
      .ToList();
    Assert.Contains("Orders added", messages);
  }

  private static void StartSystem(MainWindow window, ScriptedDialogService dialogs)
  {
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }
}
