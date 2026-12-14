using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class ConnectionVisibilityTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [Fact]
  public void HideAllConnections_LeavesNoLinesOnTheLevel()
  {
    // Given
    ComponentLevelViewModel level = LevelWithWebToDomainToData(out _);

    // When
    level.HideAllConnectionsCommand.Execute(null);

    // Then
    Assert.Empty(level.Lines);
  }

  [Fact]
  public void ShowConnectionsTo_ABox_ShowsOnlyTheLinesEndingAtIt()
  {
    // Given
    ComponentLevelViewModel level = LevelWithWebToDomainToData(out _);
    level.HideAllConnectionsCommand.Execute(null);
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "domain"));

    // When
    level.ShowConnectionsToCommand.Execute(null);

    // Then
    MapLineViewModel line = Assert.Single(level.Lines);
    Assert.Equal(("web", "domain"), (line.SourceKey, line.TargetKey));
  }

  [Fact]
  public void ShowConnectionsFrom_ABox_ShowsOnlyTheLinesStartingAtIt_AlongsideOnesShownBefore()
  {
    // Given
    ComponentLevelViewModel level = LevelWithWebToDomainToData(out _);
    level.HideAllConnectionsCommand.Execute(null);
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "domain"));
    level.ShowConnectionsToCommand.Execute(null);

    // When
    level.ShowConnectionsFromCommand.Execute(null);

    // Then
    Assert.Equal(new[] { ("web", "domain"), ("domain", "data") }, level.Lines.Select(line => (line.SourceKey, line.TargetKey)).OrderByDescending(pair => pair.Item1));
  }

  [Fact]
  public void ViewStateCopy_ThenApply_KeepsHiddenConnections()
  {
    // Given
    ComponentLevelViewModel source = LevelWithWebToDomainToData(out FakeOpenSystem openSystem);
    source.HideAllConnectionsCommand.Execute(null);
    MapBoxViewModel domainBox = source.Boxes.Single(box => box.Key == "domain");
    source.Selection.Replace(domainBox);
    source.ShowConnectionsToCommand.Execute(null);
    ComponentLevelViewModel copy = new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), buildUnits => Task.CompletedTask, scope => { }, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
    LevelViewState viewState = source.ViewStateCopy();

    // When
    copy.ApplyViewState(viewState);

    // Then
    MapLineViewModel line = Assert.Single(copy.Lines);
    Assert.Equal(("web", "domain"), (line.SourceKey, line.TargetKey));
  }

  [Fact]
  public void ShowAllConnections_BringsEveryLineBack()
  {
    // Given
    ComponentLevelViewModel level = LevelWithWebToDomainToData(out _);
    level.HideAllConnectionsCommand.Execute(null);

    // When
    level.ShowAllConnectionsCommand.Execute(null);

    // Then
    Assert.Equal(2, level.Lines.Count);
  }

  [Fact]
  public void HiddenConnections_StayHidden_WhenTheLevelReloads()
  {
    // Given
    ComponentLevelViewModel level = LevelWithWebToDomainToData(out FakeOpenSystem openSystem);
    level.HideAllConnectionsCommand.Execute(null);

    // When
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("jobs"), "Jobs", null, null, null);

    // Then
    Assert.Empty(level.Lines);
  }

  [Fact]
  public void BoxMenu_HasTheTwoShowConnectionsActions_EnabledOnlyWhileConnectionsAreHidden()
  {
    // Given
    ComponentLevelViewModel level = LevelWithWebToDomainToData(out _);
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "domain"));
    List<string> headers = level.BoxMenuItems.Select(item => item.Header).ToList();
    bool couldShowBefore = level.ShowConnectionsToCommand.CanExecute(null) || level.ShowConnectionsFromCommand.CanExecute(null);

    // When
    level.HideAllConnectionsCommand.Execute(null);

    // Then
    Assert.Contains(MapText.ShowConnectionsTo, headers);
    Assert.Contains(MapText.ShowConnectionsFrom, headers);
    Assert.False(couldShowBefore);
    Assert.True(level.ShowConnectionsToCommand.CanExecute(null));
    Assert.True(level.ShowConnectionsFromCommand.CanExecute(null));
  }

  [Fact]
  public void IsConnectedToSelection_CoversEverySelectedBox()
  {
    // Given
    ComponentLevelViewModel level = LevelWithWebToDomainToData(out _);

    // When
    level.Selection.Replace(new[] { "web", "data" }, Array.Empty<MapLineViewModel>());

    // Then
    Assert.Equal(2, level.Lines.Count);
    Assert.All(level.Lines, line => Assert.True(level.IsConnectedToSelection(line)));
  }

  private static ComponentLevelViewModel LevelWithWebToDomainToData(out FakeOpenSystem openSystem)
  {
    openSystem = FakeOpenSystem.NewSystem();
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("web"), "Web", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("domain"), "Domain", null, null, null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("data"), "Data", null, null, null);
    openSystem.StartWithIntegrations(PackageLink("web", "domain"), PackageLink("domain", "data"));
    return new ComponentLevelViewModel(openSystem, OrdersId, new ScriptedDialogService(), buildUnits => Task.CompletedTask, scope => { }, () => CodeShowOptions.Default, NoCodeEditor.Open, new MapActivity(new InlineBackgroundRunner()));
  }

  private static IntegrationDto PackageLink(string sourceId, string targetId)
  {
    LinkEndRef source = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse(sourceId));
    LinkEndRef target = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse(targetId));
    IntegrationRef link = new IntegrationRef(source, ItemId.Parse("package-manager"), target, ItemId.Parse("package"), ItemId.Parse("package-reference"));
    return new IntegrationDto(link, "package reference", false);
  }
}
