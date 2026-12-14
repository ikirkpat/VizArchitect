using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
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
  public void NewPlan_SaveTo_ShowsThePickedPath()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerPlanFileToSave("/archive/add-payments.vap");
    PlanDialogViewModel dialogViewModel = PlanDialogViewModel.ForNew(SavedShop(), dialogs);
    PlanDialog dialog = new PlanDialog(dialogViewModel);
    dialog.Show();
    TextBlock saveTo = dialog.FindControl<TextBlock>(PlanDialog.SaveToTextName)!;
    string before = saveTo.Text!;

    // When
    dialog.FindControl<Button>(PlanDialog.SaveToButtonName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal((DialogText.PlansFolderSaveTo, "/archive/add-payments.vap"), (before, saveTo.Text));
  }

  [AvaloniaFact]
  public void OpenPlan_ListsRecentPlansAndBrowse()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerPlanFileToOpen("/archive/split-orders.vap");
    PlanDto inPlansFolder = new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), "/systems/shop/plans/add-payments.vap");
    PlanDto recent = new PlanDto(ItemId.Parse("refunds"), "Refunds", null, Array.Empty<string>(), StartedAt, StartedAt, PlanRef.ForFile("/archive/refunds.vap"), "/archive/refunds.vap", true);
    OpenPlanDialogViewModel dialogViewModel = new OpenPlanDialogViewModel(new[] { inPlansFolder, recent }, dialogs, "/systems/shop");
    OpenPlanDialog dialog = new OpenPlanDialog(dialogViewModel);
    dialog.Show();
    Dispatcher.UIThread.RunJobs();
    List<string?> shownTexts = dialog.FindControl<ListBox>(OpenPlanDialog.PlanListName)!
      .GetVisualDescendants()
      .OfType<TextBlock>()
      .Where(textBlock => textBlock.IsEffectivelyVisible)
      .Select(textBlock => textBlock.Text)
      .ToList();

    // When
    dialog.FindControl<Button>(OpenPlanDialog.BrowseButtonName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(new[] { "Add payments", "Refunds", "/archive/refunds.vap" }, shownTexts);
    Assert.Equal("/archive/split-orders.vap", dialogViewModel.PickedFile);
  }

  [AvaloniaFact]
  public void PlanDeletePlan_Confirm_PlanGoesAndTitleDropsIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = SavedShop();
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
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
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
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
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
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
  public void FileMenu_SaveAs_ShowsOnlyWhileAPlanIsOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = SavedShop();
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
    MainWindow window = OpenWindowOn(openSystem, dialogs);
    MenuItem saveAs = window.FindControl<MenuItem>(MainWindow.SavePlanAsMenuItemName)!;
    bool isShownWithNoPlan = saveAs.IsVisible;

    // When
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal((false, true), (isShownWithNoPlan, saveAs.IsVisible));
  }

  [AvaloniaFact]
  public void AddComponent_WithAPlanOpen_ShowsItAndClosingThePlanHidesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = SavedShop();
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
    MainWindow window = OpenWindowOn(openSystem, dialogs);
    MainWindowViewModel viewModel = (MainWindowViewModel)window.DataContext!;
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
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
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
    MainWindow window = OpenWindowOn(openSystem, dialogs);
    MainWindowViewModel viewModel = (MainWindowViewModel)window.DataContext!;
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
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
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    dialogs.AnswerSystemFileToOpen(SystemFile);
    window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    return window;
  }

  [AvaloniaFact]
  public void PlanSubmenu_IsUnderFile()
  {
    // Given
    MainWindowViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), new ScriptedDialogService(), new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;

    // When
    MainWindow window = new MainWindow(viewModel);

    // Then
    MenuItem fileMenu = window.FindControl<MenuItem>(MainWindow.FileMenuName)!;
    MenuItem planMenu = window.FindControl<MenuItem>(MainWindow.PlanMenuName)!;
    Assert.Same(fileMenu, planMenu.Parent);
  }
}
