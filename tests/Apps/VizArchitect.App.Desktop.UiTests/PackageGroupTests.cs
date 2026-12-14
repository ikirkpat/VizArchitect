using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class PackageGroupTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly CodeBoxRef Serilog = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("serilog@3.1.0"));
  private static readonly CodeBoxRef NLog = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("nlog@5.2.0"));
  private static readonly ItemId LoggingId = ItemId.Parse("logging");
  private static readonly CodeBoxRef LoggingGroup = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(LoggingId));

  [AvaloniaFact]
  public void GroupPackages_FromTwoSelectedPackages_OpensTheDialogAndMakesTheGroup()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MapCanvas canvas = ShowApiLevel(dialogs, out MainWindow window, out MainWindowViewModel viewModel, out FakeOpenSystem openSystem);
    MapLevelViewModel level = viewModel.Map!.Level;
    level.Selection.Replace(level.Boxes.Select(box => box.Key).ToList(), Array.Empty<MapLineViewModel>());
    string? dialogTitle = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      PackageGroupDialogViewModel dialog = (PackageGroupDialogViewModel)dialogViewModel;
      dialogTitle = dialog.Title;
      dialog.IdText = "logging";
      dialog.Name = "Logging";
      return dialog.Confirm();
    });

    // When
    RightClickAt(window, canvas, canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Serilog)].Center);
    MenuItem groupPackages = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.GroupPackages));
    groupPackages.Command!.Execute(groupPackages.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(DialogText.AddPackageGroupTitle, dialogTitle);
    Assert.Contains(nameof(IOpenSystem.AddPackageGroup), openSystem.Calls);
    PackageGroupDto group = Assert.Single(openSystem.Current.PackageGroups);
    Assert.Equal("Logging", group.Name);
    Assert.Equal(new[] { "NLog", "Serilog" }, group.PackageNames.Order());
    Assert.Equal(ApiScope, openSystem.LastGroupHome);
  }

  [AvaloniaFact]
  public void ACodeLevel_ShowsAClosedGrayGroupWithOneRolledUpLine()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    CodeBoxRef logging = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(ItemId.Parse("logging")));
    CodeBoxRef order = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"));
    CodeBoxDto orderBox = new CodeBoxDto(order, "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto groupBox = new CodeBoxDto(logging, "Logging", "«package group»", null, CodeOwnership.External, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeLineDto line = new CodeLineDto(order, logging, "references", 2, null, IsRollUp: true);
    CodeMapDto map = new CodeMapDto(new[] { orderBox, groupBox }, new[] { line }, new[] { new CodeCrumbDto("Orders API", ApiScope) });

    // When
    MapCanvas canvas = ShowApiLevel(dialogs, out _, out _, out _, map);

    // Then
    string groupKey = MapBoxViewModel.KeyOf(logging);
    Assert.True(canvas.LaidOutBoxes.ContainsKey(groupKey));
    Assert.Same(MapCanvas.ExternalBoxFill, canvas.FillOf(groupKey));
    Assert.Single(canvas.DrawnLines);
  }

  [AvaloniaFact]
  public void DragAPackageOutOfItsGroup_TakesItOutAndShowsAToast()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    ScriptedToastService toasts = new ScriptedToastService();
    MapCanvas canvas = ShowApiLevel(dialogs, out MainWindow window, out _, out FakeOpenSystem openSystem, toasts: toasts, startGrouped: true);
    string serilogKey = MapBoxViewModel.KeyOf(Serilog);
    Rect group = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(LoggingGroup)];
    Point start = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[serilogKey].Center);
    Point end = canvas.Viewport.ToScreenPoint(new Point(group.Right + 300, group.Bottom + 200));

    // When
    DragFrom(window, canvas, start, end);

    // Then
    Assert.Contains(nameof(IOpenSystem.MovePackagesToGroup), openSystem.Calls);
    Assert.Empty(Assert.Single(openSystem.Current.PackageGroups).PackageNames);
    Assert.Contains("Serilog removed from group Logging", toasts.Shown);
  }

  [AvaloniaFact]
  public void RenameAGroup_FromItsMenu_ShowsTheNewName()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MapCanvas canvas = ShowApiLevel(dialogs, out MainWindow window, out _, out FakeOpenSystem openSystem, startGrouped: true);
    string groupKey = MapBoxViewModel.KeyOf(LoggingGroup);
    Point groupCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[groupKey].TopLeft + new Vector(10, 10));
    DragFrom(window, canvas, groupCenter, groupCenter + new Vector(200, 100));
    Rect spotBefore = canvas.LaidOutBoxes[groupKey];
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RenamePackageGroupDialogViewModel dialog = (RenamePackageGroupDialogViewModel)dialogViewModel;
      dialog.IdText = "log-writers";
      dialog.Name = "Log writers";
      return dialog.Confirm();
    });

    // When
    RightClickAt(window, canvas, spotBefore.TopLeft + new Vector(10, 10));
    MenuItem rename = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.RenamePackageGroup));
    rename.Command!.Execute(rename.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    string newKey = MapBoxViewModel.KeyOf(CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(ItemId.Parse("log-writers"))));
    MapBoxViewModel renamed = canvas.Level!.Boxes.Single(box => box.Key == newKey);
    Assert.Equal("Log writers", renamed.Name);
    Assert.Equal(spotBefore.TopLeft, canvas.LaidOutBoxes[newKey].TopLeft);
  }

  [AvaloniaFact]
  public void Ungroup_PutsThePackagesBackOnTheLevel()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MapCanvas canvas = ShowApiLevel(dialogs, out MainWindow window, out _, out FakeOpenSystem openSystem, startGrouped: true);
    string groupKey = MapBoxViewModel.KeyOf(LoggingGroup);
    Rect group = canvas.LaidOutBoxes[groupKey];

    // When
    RightClickAt(window, canvas, group.TopLeft + new Vector(10, 10));
    MenuItem ungroup = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.Ungroup));
    ungroup.Command!.Execute(ungroup.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(openSystem.Current.PackageGroups);
    Assert.False(canvas.LaidOutBoxes.ContainsKey(groupKey));
    Assert.True(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Serilog)));
    Assert.True(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(NLog)));
  }

  private static void DragFrom(MainWindow window, MapCanvas canvas, Point canvasStart, Point canvasEnd)
  {
    Point start = canvas.TranslatePoint(canvasStart, window)!.Value;
    Point end = canvas.TranslatePoint(canvasEnd, window)!.Value;
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + ((end - start) / 2), RawInputModifiers.LeftMouseButton);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    window.MouseUp(end, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  // The level's map as the open system now has it: the Logging group, open, holding its packages,
  // and the other packages beside it.
  private static CodeMapDto GroupedMapOf(FakeOpenSystem openSystem)
  {
    PackageGroupDto? logging = openSystem.Current.PackageGroups.SingleOrDefault();
    if (logging is null)
    {
      IEnumerable<CodeBoxDto> ungrouped = openSystem.Current.ExternalPackages
        .Select(package => PackageBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage(package.Key)), package.Name));
      return new CodeMapDto(ungrouped.ToList(), Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) });
    }

    CodeBoxDto[] inGroup = openSystem.Current.ExternalPackages
      .Where(package => logging.PackageNames.Contains(package.Name))
      .Select(package => PackageBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage(package.Key)), package.Name))
      .ToArray();
    IEnumerable<CodeBoxDto> outside = openSystem.Current.ExternalPackages
      .Where(package => !logging.PackageNames.Contains(package.Name))
      .Select(package => PackageBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage(package.Key)), package.Name));
    CodeBoxRef groupRef = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(logging.Id));
    CodeBoxDto groupBox = new CodeBoxDto(groupRef, logging.Name, "«package group»", null, CodeOwnership.External, true, inGroup.Length > 0, false, inGroup, null, null, false);
    return new CodeMapDto(outside.Prepend(groupBox).ToList(), Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) });
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point mapPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static MapCanvas ShowApiLevel(ScriptedDialogService dialogs, out MainWindow window, out MainWindowViewModel viewModel, out FakeOpenSystem openSystem, CodeMapDto? map = null, ScriptedToastService? toasts = null, bool startGrouped = false)
  {
    viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner(), toasts: toasts).Primary;
    window = new MainWindow(viewModel);
    window.Show();
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.StartWithExternalPackages(
      new ExternalPackageDto("serilog@3.1.0", "Serilog", "3.1.0", false),
      new ExternalPackageDto("nlog@5.2.0", "NLog", "5.2.0", false));
    CodeMapDto packagesMap = new CodeMapDto(new[] { PackageBox(Serilog, "Serilog"), PackageBox(NLog, "NLog") }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) });
    FakeOpenSystem shown = openSystem;
    if (startGrouped)
    {
      openSystem.StartWithPackageGroups(new PackageGroupDto(LoggingId, "Logging", null, new[] { "Serilog" }));
      openSystem.AnswerCodeMap(request => GroupedMapOf(shown));
    }
    else
    {
      openSystem.AnswerCodeMap(request => map ?? packagesMap);
    }

    viewModel.Map.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static CodeBoxDto PackageBox(CodeBoxRef box, string name)
  {
    return new CodeBoxDto(box, name, "«external package»", null, CodeOwnership.External, true, false, true, Array.Empty<CodeBoxDto>(), null, null, false);
  }
}
