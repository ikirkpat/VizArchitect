using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class PlanTests
{
  private const string SystemFile = "/systems/shop/shop.vas";
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

  [AvaloniaFact]
  public void PlanNewPlan_FillTheDialog_TitleShowsThePlanAndStar()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = SavedShop();
    MainWindow window = OpenWindowOn(openSystem, dialogs);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      PlanDialogViewModel dialog = (PlanDialogViewModel)dialogViewModel;
      dialog.IdText = "add-payments";
      dialog.PlanTitle = "Add payments";
      return dialog.Confirm();
    });

    // When
    window.FindControl<MenuItem>(MainWindow.NewPlanMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    string expected = WindowText.UnsavedMark + "Shop" + WindowText.TitleSeparator + "Add payments" + WindowText.TitleSeparator + WindowText.AppName;
    Assert.Equal(expected, window.Title);
  }

  [AvaloniaFact]
  public void PlanDeletePlan_Confirm_PlanGoesAndTitleDropsIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = SavedShop();
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt));
    openSystem.OpenPlanId = PlanId;
    MainWindow window = OpenWindowOn(openSystem, dialogs);
    dialogs.AnswerConfirm(true);

    // When
    window.FindControl<MenuItem>(MainWindow.DeletePlanMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Empty(openSystem.Plans);
    Assert.Equal("Shop" + WindowText.TitleSeparator + WindowText.AppName, window.Title);
  }

  [AvaloniaFact]
  public void PlanOpenPlan_PickAPlan_TitleShowsIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = SavedShop();
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt));
    MainWindow window = OpenWindowOn(openSystem, dialogs);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      OpenPlanDialogViewModel dialog = (OpenPlanDialogViewModel)dialogViewModel;
      dialog.Selected = dialog.Plans[0];
      return dialog.Confirm();
    });

    // When
    window.FindControl<MenuItem>(MainWindow.OpenPlanMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal("Shop" + WindowText.TitleSeparator + "Add payments" + WindowText.TitleSeparator + WindowText.AppName, window.Title);
  }

  [AvaloniaFact]
  public void PlanClosePlan_WithUnsavedWork_AsksSaveDiscardCancel()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, "/systems/shop", true);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt));
    openSystem.OpenPlanId = PlanId;
    MainWindow window = OpenWindowOn(openSystem, dialogs);
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);

    // When
    window.FindControl<MenuItem>(MainWindow.ClosePlanMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(new[] { true }, dialogs.UnsavedDiscardOffers);
    Assert.Equal(PlanId, openSystem.OpenPlanId);
  }

  [AvaloniaFact]
  public void AddComponent_WithAPlanOpen_ShowsItAndClosingThePlanHidesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = SavedShop();
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt));
    MainWindow window = OpenWindowOn(openSystem, dialogs);
    MainWindowViewModel viewModel = (MainWindowViewModel)window.DataContext!;
    openSystem.OpenPlan(PlanId);
    Dispatcher.UIThread.RunJobs();

    // When
    openSystem.AddComponent(ItemId.Parse("shipping"), "Shipping", null);
    Dispatcher.UIThread.RunJobs();
    bool isShownUnderThePlan = viewModel.Map!.Level.Boxes.Any(box => box.Name == "Shipping");
    openSystem.ClosePlan();
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(isShownUnderThePlan);
    Assert.DoesNotContain(viewModel.Map!.Level.Boxes, box => box.Name == "Shipping");
  }

  [AvaloniaFact]
  public void DiffsOnly_AddingAChange_ShowsItsBoxRightAway()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = SavedShop();
    openSystem.AddComponent(ItemId.Parse("billing"), "Billing", null);
    openSystem.AnswerCodeMap(request => ComponentBoxesOf(openSystem));
    openSystem.OutsideDiffs.Add(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("billing"))));
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt));
    MainWindow window = OpenWindowOn(openSystem, dialogs);
    MainWindowViewModel viewModel = (MainWindowViewModel)window.DataContext!;
    openSystem.OpenPlan(PlanId);
    Dispatcher.UIThread.RunJobs();
    viewModel.ToggleDiffsOnlyCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    bool isBillingHidden = viewModel.Map!.Level.Boxes.All(box => box.Name != "Billing");

    // When
    openSystem.AddComponent(ItemId.Parse("shipping"), "Shipping", null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(isBillingHidden);
    Assert.Equal(new[] { "Shipping" }, viewModel.Map!.Level.Boxes.Select(box => box.Name));
  }

  // The System level as Core gives it: one box per component.
  private static CodeMapDto ComponentBoxesOf(FakeOpenSystem openSystem)
  {
    List<CodeBoxDto> boxes = openSystem.Current.Components
      .Select(component => new CodeBoxDto(
        CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(component.Id)),
        component.Name,
        "«component»",
        null,
        CodeOwnership.Viewed,
        true,
        false,
        false,
        Array.Empty<CodeBoxDto>(),
        null,
        null,
        false))
      .ToList();

    return new CodeMapDto(boxes, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
  }

  internal static FakeOpenSystem SavedShop()
  {
    return new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, "/systems/shop", false);
  }

  internal static MainWindow OpenWindowOn(FakeOpenSystem openSystem, ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(SystemFile, openSystem);
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    dialogs.AnswerSystemFileToOpen(SystemFile);
    window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    return window;
  }
}
