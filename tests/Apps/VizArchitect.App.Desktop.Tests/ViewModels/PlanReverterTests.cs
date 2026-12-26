using System.Globalization;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanReverterTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly CodeOwnerRef Domain = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("domain"));
  private static readonly PlanStatusDto Moved = new PlanStatusDto(new[] { PlanStatus.Moved }, null);
  private static readonly PlanStatusDto New = new PlanStatusDto(new[] { PlanStatus.New }, null);
  private static readonly PlanStatusDto Removed = new PlanStatusDto(new[] { PlanStatus.Removed }, null);

  [Fact]
  public async Task RevertChange_OnAMovedBox_CountsTheLinkChangesThatCameWithIt()
  {
    // Given
    PlanItemRef helper = PlanItemRef.ForBox(ItemKind.Type, CodeBoxRef.ForNode(Domain, CodeKey.Parse("T:Web.Helper")));
    PlanChangeDto moved = Change(helper, Moved, null);
    PlanChangeDto added = Change(LinkBetween("pay", "domain"), New, helper);
    PlanChangeDto removed = Change(LinkBetween("pay", "web"), Removed, helper);
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.PlanChanges = new[] { moved, added, removed };
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerConfirm(false);

    // When
    await PlanReverter.Revert(openSystem, dialogs, new MapActivity(new InlineBackgroundRunner()), helper);

    // Then
    string question = string.Format(CultureInfo.CurrentCulture, DialogText.RevertChangesQuestionFormat, 3);
    Assert.Equal(new[] { question }, dialogs.ConfirmQuestionsAsked);
  }

  [Fact]
  public void ChangeCountOf_AChangedRegionHoldingAChange_CountsBoth()
  {
    // Given
    PlanItemRef region = PlanItemRef.ForRegion(ItemId.Parse("domain"));
    PlanItemRef node = PlanItemRef.ForRegionPlacement(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(BillingId)));
    PlanStatusDto modified = new PlanStatusDto(new[] { PlanStatus.Modified }, null);
    PlanChangeDto placement = Change(node, Moved, null);
    PlanChangeDto changed = Change(region, modified, null) with { Children = new[] { placement }, IsOwnChange = true };

    // When
    int count = PlanReverter.ChangeCountOf(new[] { changed }, region);

    // Then
    Assert.Equal(2, count);
  }

  [Fact]
  public async Task RevertChange_WithOneChange_RevertsItInTheBackground()
  {
    // Given
    PlanItemRef helper = PlanItemRef.ForBox(ItemKind.Type, CodeBoxRef.ForNode(Domain, CodeKey.Parse("T:Web.Helper")));
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.StartPlan(ItemId.Parse("move-helper"), "Move helper", null, Array.Empty<string>());
    openSystem.PlanChanges = new[] { Change(helper, Moved, null) };
    HeldBackgroundRunner runner = new HeldBackgroundRunner();

    // When
    Task revert = PlanReverter.Revert(openSystem, new ScriptedDialogService(), new MapActivity(runner), helper);
    bool isRevertedOnTheUiThread = openSystem.PlanWrites.Count > 0;
    runner.FinishWork();
    await revert;

    // Then
    Assert.False(isRevertedOnTheUiThread);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.RevertPlanItem), write.Method);
  }

  private static PlanChangeDto Change(PlanItemRef item, PlanStatusDto status, PlanItemRef? follows)
  {
    return new PlanChangeDto(item, "change", "«class»", status, null, null, null, Array.Empty<PlanChangeDto>(), follows);
  }

  private static PlanItemRef LinkBetween(string source, string target)
  {
    ItemId sourceComponent = source == "pay" ? BillingId : OrdersId;
    LinkEndRef from = LinkEndRef.ForBuildUnit(sourceComponent, ItemId.Parse(source));
    LinkEndRef to = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse(target));
    IntegrationRef link = new IntegrationRef(from, ItemId.Parse("source-reference"), to, ItemId.Parse("source-code"), ItemId.Parse("package-reference"));
    return PlanItemRef.ForLink(link);
  }
}
