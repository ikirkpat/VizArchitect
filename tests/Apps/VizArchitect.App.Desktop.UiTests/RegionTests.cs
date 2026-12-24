using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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

public class RegionTests
{
  [AvaloniaFact]
  public void AddRegionFromTheMapMenu_AsksForItsDetailsAndAddsIt()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    Point emptySpace = new Point(30, canvas.Bounds.Height - 30);
    Point mapSpot = canvas.Viewport.ToMapPoint(emptySpace);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RegionDialogViewModel dialog = (RegionDialogViewModel)dialogViewModel;
      dialog.IdText = "domain";
      dialog.Name = "Domain";
      return dialog.Confirm();
    });

    // When
    RightClickAt(window, canvas, emptySpace);
    MenuItem addRegion = canvas.MapMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.AddRegion));
    addRegion.Command!.Execute(addRegion.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    RegionDto region = Assert.Single(viewModel.Map!.Level.OpenSystem.Current.Regions);
    Assert.Equal("Domain", region.Name);
    RegionPlacementOnLevelDto level = Assert.Single(region.Levels);
    Assert.Equal(CodeScopeRef.ForSystem(), level.Level);
    Assert.Equal(new RegionArrangementDto(X: mapSpot.X, Y: mapSpot.Y), level.Arrangement);
  }

  [AvaloniaFact]
  public void TheRegionDialog_KeepsThePickedColorAndTakesOneFromTheRing()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    RegionDialogViewModel viewModel = RegionDialogViewModel.ForAdd(openSystem, CodeScopeRef.ForSystem(), null);
    RegionDialog dialog = new RegionDialog(viewModel);
    dialog.Show();
    Dispatcher.UIThread.RunJobs();
    RegionColorField field = dialog.FindControl<RegionColorField>("ColorField")!;
    ColorSpectrum ring = field.FindControl<ColorSpectrum>("Ring")!;
    ColorSlider brightness = field.FindControl<ColorSlider>("Brightness")!;
    RegionColor colorWhenShown = viewModel.Color.Color;

    // When
    viewModel.Color.PickCommand.Execute(openSystem.RegionPastels[0]);
    Dispatcher.UIThread.RunJobs();
    Avalonia.Media.Color ringAfterThePick = ring.Color;
    brightness.HsvColor = new Avalonia.Media.HsvColor(1, 0, 1, 0);
    brightness.HsvColor = new Avalonia.Media.HsvColor(1, 0, 1, 1);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(openSystem.SuggestedRegionColor, colorWhenShown);
    Assert.Equal(Avalonia.Media.Color.Parse(openSystem.RegionPastels[0].Value), ringAfterThePick);
    Assert.Equal(RegionColor.Parse("#FF0000"), viewModel.Color.Color);
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }
}
