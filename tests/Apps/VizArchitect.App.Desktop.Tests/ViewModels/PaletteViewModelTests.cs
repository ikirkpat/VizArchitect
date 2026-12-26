using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PaletteViewModelTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));

  private static readonly PlanningHelpDto CSharpHelp = new PlanningHelpDto(new[]
  {
    new PlanningKindDto(CodeNodeKind.Namespace, new[] { "«namespace»" }, Array.Empty<PlanningDetailDto>()),
    new PlanningKindDto(CodeNodeKind.Folder, new[] { "«folder»" }, Array.Empty<PlanningDetailDto>()),
    new PlanningKindDto(CodeNodeKind.Type, new[] { "«class»", "«interface»" }, Array.Empty<PlanningDetailDto>()),
    new PlanningKindDto(CodeNodeKind.Member, new[] { "«method»" }, Array.Empty<PlanningDetailDto>()),
  });

  [Fact]
  public void Reload_OnTheSystemLevel_OffersComponent()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    PaletteViewModel palette = new PaletteViewModel(openSystem, () => CodeGrouping.Namespace);

    // When
    palette.Reload(level);

    // Then
    Assert.True(palette.IsShown);
    Assert.Equal(new[] { PaletteItemKind.Component, PaletteItemKind.Region }, palette.Items.Select(item => item.Kind));
    Assert.Equal(new[] { MapText.PaletteComponent, MapText.PaletteRegion }, palette.Items.Select(item => item.Label));
  }

  [Fact]
  public void Reload_OnABuildUnitsLevel_OffersTheHelpsKinds()
  {
    // Given
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    openSystem.PlanningHelp = CSharpHelp;
    CodeLevelViewModel level = CodeLevelViewModelTests.NewLevel(openSystem, ApiScope);
    PaletteViewModel palette = new PaletteViewModel(openSystem, () => CodeGrouping.Namespace);

    // When
    palette.Reload(level);

    // Then
    Assert.True(palette.IsShown);
    Assert.Equal(new[] { "«namespace»", "«class»", "«interface»", "«method»", MapText.PaletteRegion }, palette.Items.Select(item => item.Label));
    Assert.All(palette.Items.SkipLast(1), item => Assert.Equal(PaletteItemKind.Code, item.Kind));
    Assert.Equal(CodeNodeKind.Type, palette.Items[1].CodeKind);
    Assert.Equal(new[] { Api }, openSystem.PlanningHelpRequests);
  }

  [Fact]
  public void Reload_WithNoPlanOpen_IsHidden()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { }, new MapActivity(new InlineBackgroundRunner()));
    PaletteViewModel palette = new PaletteViewModel(openSystem, () => CodeGrouping.Namespace);

    // When
    palette.Reload(level);

    // Then
    Assert.False(palette.IsShown);
    Assert.Empty(palette.Items);
  }

  [Fact]
  public void FlowLevel_OffersMemberUseDecisionLoopTryBlockAndExit()
  {
    // Given
    FakeOpenSystem openSystem = CodeLevelViewModelTests.OpenSystemWithApi(hasCode: true);
    OpenAPlan(openSystem);
    CodeBoxRef member = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Service.Place"));
    MethodFlowLevelViewModel level = new MethodFlowLevelViewModel(
      openSystem,
      member,
      new ScriptedDialogService(),
      () => CodeShowOptions.Default,
      NoCodeEditor.Open,
      new MapActivity(new InlineBackgroundRunner()),
      scope => { });
    PaletteViewModel palette = new PaletteViewModel(openSystem, () => CodeGrouping.Namespace);

    // When
    palette.Reload(level);

    // Then
    Assert.True(palette.IsShown);
    PaletteItemKind[] kinds = { PaletteItemKind.MemberUse, PaletteItemKind.Decision, PaletteItemKind.Loop, PaletteItemKind.TryBlock, PaletteItemKind.Exit };
    Assert.Equal(kinds, palette.Items.Select(item => item.Kind));
    Assert.Equal(MapText.PaletteDecision, palette.Items[1].Label);
  }

  private static FakeOpenSystem SystemWithPlanOpen()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    OpenAPlan(openSystem);
    return openSystem;
  }

  private static void OpenAPlan(FakeOpenSystem openSystem)
  {
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, StartedAt, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
  }
}
