using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using Markdown.Avalonia;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class CommentThreadTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");

  [AvaloniaFact]
  public async Task Reply_ShowsAtTheEndOfTheOpenThread()
  {
    // Given
    (MainWindow window, MapCanvas canvas) = await OpenThreadOnOrders();
    CommentThreadView thread = Assert.Single(ThreadViewsOf(window));
    TextBox replyBox = thread.FindControl<TextBox>(CommentThreadView.ReplyTextBoxName)!;
    Button replyButton = thread.FindControl<Button>(CommentThreadView.ReplyButtonName)!;

    // When
    replyBox.Text = "Agreed";
    await ((IAsyncRelayCommand)replyButton.Command!).ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    CommentThreadView shown = Assert.Single(ThreadViewsOf(window));
    List<string?> texts = shown.GetVisualDescendants().OfType<MarkdownScrollViewer>().Select(viewer => viewer.Markdown).ToList();
    Assert.Equal(new[] { "Why?", "Agreed" }, texts);
    Assert.Single(canvas.CommentMarkers);
  }

  [AvaloniaFact]
  public async Task EditOwnNote_ShowsTheNewTextAndEdited()
  {
    // Given
    (MainWindow window, _) = await OpenThreadOnOrders();
    CommentThreadView thread = Assert.Single(ThreadViewsOf(window));
    Button edit = DescendantNamed<Button>(thread, CommentThreadView.EditButtonName);
    edit.Command!.Execute(null);
    window.UpdateLayout();
    TextBox editBox = DescendantNamed<TextBox>(thread, CommentThreadView.EditTextBoxName);
    Button save = DescendantNamed<Button>(thread, CommentThreadView.SaveButtonName);

    // When
    editBox.Text = "Why **that**?";
    await ((IAsyncRelayCommand)save.Command!).ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    CommentThreadView shown = Assert.Single(ThreadViewsOf(window));
    MarkdownScrollViewer text = shown.GetVisualDescendants().OfType<MarkdownScrollViewer>().Single();
    Assert.Equal("Why **that**?", text.Markdown);
    Assert.Contains(shown.GetVisualDescendants().OfType<TextBlock>(), block => block.Text?.StartsWith("edited ", StringComparison.Ordinal) == true);
  }

  [AvaloniaFact]
  public async Task OthersNote_HasNoEditOrDelete()
  {
    // Given
    NoteDto theirs = new NoteDto("n-1", "Why?", new NoteAuthorDto("kim@example.com", false), DateTimeOffset.UnixEpoch, null, false);

    // When
    (MainWindow window, _) = await OpenThreadOnOrders(theirs);

    // Then
    CommentThreadView thread = Assert.Single(ThreadViewsOf(window));
    Assert.DoesNotContain(thread.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && (button.Name == CommentThreadView.EditButtonName || button.Name == CommentThreadView.DeleteButtonName));
  }

  [AvaloniaFact]
  public async Task DeleteOwnComment_AsksThenRemovesTheThreadAndItsMarker()
  {
    // Given
    (MainWindow window, MapCanvas canvas, ScriptedDialogService dialogs) = await OpenThreadOnOrdersWithDialogs(null);
    CommentThreadView thread = Assert.Single(ThreadViewsOf(window));
    Button delete = DescendantNamed<Button>(thread, CommentThreadView.DeleteButtonName);
    dialogs.AnswerConfirm(true);

    // When
    await ((IAsyncRelayCommand)delete.Command!).ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(canvas.CommentMarkers);
    Assert.Empty(ThreadViewsOf(window));
  }

  [AvaloniaFact]
  public async Task DeleteOwnReply_RemovesOnlyIt()
  {
    // Given
    NoteDto reply = new NoteDto("n-2", "Agreed", FakeOpenSystem.NoteAuthor, DateTimeOffset.UnixEpoch, null, true);
    (MainWindow window, MapCanvas canvas, ScriptedDialogService dialogs) = await OpenThreadOnOrdersWithDialogs(null, reply);
    CommentThreadView thread = Assert.Single(ThreadViewsOf(window));
    Button deleteReply = thread.GetVisualDescendants().OfType<Button>().Where(button => button.Name == CommentThreadView.DeleteButtonName).Last();

    // When
    await ((IAsyncRelayCommand)deleteReply.Command!).ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    CommentThreadView shown = Assert.Single(ThreadViewsOf(window));
    List<string?> texts = shown.GetVisualDescendants().OfType<MarkdownScrollViewer>().Select(viewer => viewer.Markdown).ToList();
    Assert.Equal(new[] { "Why?" }, texts);
    Assert.Single(canvas.CommentMarkers);
  }

  [AvaloniaFact]
  public async Task OtherAppsReply_AppearsWithoutReloadAndKeepsUnsavedWork()
  {
    // Given
    (MainWindow window, _, _) = await OpenThreadOnOrdersWithDialogs(null);
    FakeOpenSystem openSystem = (FakeOpenSystem)((MainWindowViewModel)window.DataContext!).Map!.OpenSystem;
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    Dispatcher.UIThread.RunJobs();
    ThreadDto thread = openSystem.Thread("t-1");
    NoteDto reply = new NoteDto("n-2", "From the agent", new NoteAuthorDto("ian@example.com", true), DateTimeOffset.UnixEpoch, null, false);

    // When
    openSystem.RaiseNotesChanged(thread with { Replies = new[] { reply } });
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    CommentThreadView shown = Assert.Single(ThreadViewsOf(window));
    List<string?> texts = shown.GetVisualDescendants().OfType<MarkdownScrollViewer>().Select(viewer => viewer.Markdown).ToList();
    Assert.Equal(new[] { "Why?", "From the agent" }, texts);
    Assert.StartsWith("* ", window.Title, StringComparison.Ordinal);
    Assert.True(openSystem.HasUnsavedChanges);
  }

  internal static T DescendantNamed<T>(Control root, string name)
    where T : Control
  {
    return root.GetVisualDescendants().OfType<T>().First(control => control.Name == name && control.IsEffectivelyVisible);
  }

  internal static async Task<(MainWindow Window, MapCanvas Canvas)> OpenThreadOnOrders(NoteDto? comment = null)
  {
    (MainWindow window, MapCanvas canvas, _) = await OpenThreadOnOrdersWithDialogs(comment);
    return (window, canvas);
  }

  // The shop's Orders under an open plan, with one thread on it (the comment given, or this app's
  // "Why?", then the replies given), opened.
  internal static async Task<(MainWindow Window, MapCanvas Canvas, ScriptedDialogService Dialogs)> OpenThreadOnOrdersWithDialogs(NoteDto? comment, params NoteDto[] replies)
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    ComponentDto[] components = { new ComponentDto(OrdersId, "Orders", null, Array.Empty<BuildUnitDto>(), null) };
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { Components = components };
    FakeOpenSystem openSystem = new FakeOpenSystem(shop, folderPath, false);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    NoteTargetRef orders = NoteTargetRef.ForItem(PlanItemRef.ForComponent(OrdersId));
    NoteDto shownComment = comment ?? new NoteDto("n-1", "Why?", FakeOpenSystem.NoteAuthor, DateTimeOffset.UnixEpoch, null, true);
    openSystem.RaiseNotesChanged(new ThreadDto("t-1", ThreadPlaceDto.OnItems(new[] { orders }), shownComment, replies));

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(folderPath);
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    IAsyncRelayCommand openCommand = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!;
    await openCommand.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    Point markerSpot = canvas.ScreenSpotOf(Assert.Single(canvas.CommentMarkers));
    Point windowPoint = canvas.TranslatePoint(markerSpot, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return (window, canvas, dialogs);
  }

  internal static IReadOnlyList<CommentThreadView> ThreadViewsOf(MainWindow window)
  {
    return window.GetVisualDescendants().OfType<CommentThreadView>().ToList();
  }
}
