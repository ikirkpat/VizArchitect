using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapSelectionTests
{
  [Fact]
  public void Replace_ThenToggle_AddsAndTakesOutItems()
  {
    // Given
    MapBoxViewModel web = new MapBoxViewModel(ItemId.Parse("web"), "Web");
    MapBoxViewModel data = new MapBoxViewModel(ItemId.Parse("data"), "Data");
    MapLineViewModel line = new MapLineViewModel(null, "web", "data", "uses");
    MapSelection selection = new MapSelection(() => new[] { web, data }, () => new[] { line });
    selection.Replace(new[] { "web" }, Array.Empty<MapLineViewModel>());

    // When
    selection.Toggle("data");
    selection.Toggle("web");
    selection.Toggle(line);

    // Then
    Assert.False(selection.Contains("web"));
    Assert.True(selection.Contains("data"));
    Assert.True(selection.Contains(line));
    Assert.Equal(new[] { data }, selection.ShownBoxes());
  }

  [Fact]
  public void Add_KeepsWhatWasSelected()
  {
    // Given
    MapBoxViewModel web = new MapBoxViewModel(ItemId.Parse("web"), "Web");
    MapBoxViewModel data = new MapBoxViewModel(ItemId.Parse("data"), "Data");
    MapSelection selection = new MapSelection(() => new[] { web, data }, Array.Empty<MapLineViewModel>);
    selection.Replace(new[] { "web" }, Array.Empty<MapLineViewModel>());

    // When
    selection.Add(new[] { "data" }, Array.Empty<MapLineViewModel>());

    // Then
    Assert.Equal(new[] { web, data }, selection.ShownBoxes());
  }

  [Fact]
  public void SingleBox_IsNullWithSeveralOrALineSelected()
  {
    // Given
    MapBoxViewModel web = new MapBoxViewModel(ItemId.Parse("web"), "Web");
    MapBoxViewModel data = new MapBoxViewModel(ItemId.Parse("data"), "Data");
    MapLineViewModel line = new MapLineViewModel(null, "web", "data", "uses");
    MapSelection selection = new MapSelection(() => new[] { web, data }, () => new[] { line });

    // When
    selection.Replace(new[] { "web" }, Array.Empty<MapLineViewModel>());
    MapBoxViewModel? alone = selection.SingleBox;
    selection.Add(new[] { "data" }, Array.Empty<MapLineViewModel>());
    MapBoxViewModel? withAnotherBox = selection.SingleBox;
    selection.Replace(new[] { "web" }, new[] { line });
    MapBoxViewModel? withALine = selection.SingleBox;

    // Then
    Assert.Same(web, alone);
    Assert.Null(withAnotherBox);
    Assert.Null(withALine);
    Assert.Null(selection.SingleLine);
  }

  [Fact]
  public void ShownBoxes_LeavesOutHiddenKeysButKeepsThemSelected()
  {
    // Given
    MapBoxViewModel web = new MapBoxViewModel(ItemId.Parse("web"), "Web");
    List<MapBoxViewModel> shown = new List<MapBoxViewModel> { web };
    MapSelection selection = new MapSelection(() => shown, Array.Empty<MapLineViewModel>);

    // When
    selection.Replace(new[] { "web", "data" }, Array.Empty<MapLineViewModel>());

    // Then
    Assert.Equal(new[] { web }, selection.ShownBoxes());
    Assert.True(selection.Contains("data"));
    Assert.Same(web, selection.SingleBox);
  }
}
