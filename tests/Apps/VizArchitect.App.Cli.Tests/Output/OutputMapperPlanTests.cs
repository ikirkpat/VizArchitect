using VizArchitect.App.Cli.Output;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests.Output;

public class OutputMapperPlanTests
{
  private static readonly ItemId Orders = ItemId.Parse("orders");
  private static readonly CodeBoxRef OrdersBox = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(Orders));
  private static readonly CodeBoxRef BillingBox = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("billing")));

  [Fact]
  public void Component_UnderAPlan_WritesPlanStatusAsLowerCaseList()
  {
    // Given
    ComponentDto component = new ComponentDto(Orders, "Orders", null, Array.Empty<BuildUnitDto>(), StatusOf(PlanStatus.Renamed, PlanStatus.Moved));

    // When
    ComponentOutput output = OutputMapper.ComponentOf(component);

    // Then
    Assert.Equal(new[] { "renamed", "moved" }, output.PlanStatus);
  }

  [Fact]
  public void AFlaggedItem_WritesPlanProblem()
  {
    // Given
    PlanStatusDto flagged = new PlanStatusDto(new[] { PlanStatus.Renamed }, "There's already a component named Billing.");
    ComponentDto component = new ComponentDto(Orders, "Orders", null, Array.Empty<BuildUnitDto>(), flagged);
    CodeBoxDto box = new CodeBoxDto(OrdersBox, "Orders", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false, PlanStatus: flagged);
    StringWriter text = new StringWriter();

    // When
    ComponentOutput output = OutputMapper.ComponentOf(component);
    BoxOutput boxOutput = OutputMapper.BoxOf(box);
    new AnswerWriter(text).Ok(output, false);

    // Then
    Assert.Equal("There's already a component named Billing.", output.PlanProblem);
    Assert.Equal("There's already a component named Billing.", boxOutput.PlanProblem);
    Assert.Contains("\"planProblem\"", text.ToString());
    Assert.Null(OutputMapper.ComponentOf(component with { PlanStatus = new PlanStatusDto(new[] { PlanStatus.Renamed }, null) }).PlanProblem);
  }

  [Fact]
  public void Unchanged_WritesUnchanged()
  {
    // Given
    ExternalSystemDto externalSystem = new ExternalSystemDto(ItemId.Parse("bank"), "Bank", null, StatusOf(PlanStatus.Unchanged));

    // When
    ExternalSystemOutput output = OutputMapper.ExternalSystemOf(externalSystem);

    // Then
    Assert.Equal(new[] { "unchanged" }, output.PlanStatus);
  }

  [Fact]
  public void NoPlan_LeavesPlanStatusOut()
  {
    // Given
    ComponentDto component = new ComponentDto(Orders, "Orders", null, Array.Empty<BuildUnitDto>());
    StringWriter text = new StringWriter();

    // When
    ComponentOutput output = OutputMapper.ComponentOf(component);
    new AnswerWriter(text).Ok(output, false);

    // Then
    Assert.Null(output.PlanStatus);
    Assert.DoesNotContain("planStatus", text.ToString());
  }

  [Fact]
  public void MapShowBoxesAndLines_CarryPlanStatus()
  {
    // Given
    CodeBoxDto orders = new CodeBoxDto(OrdersBox, "Orders", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false, PlanStatus: StatusOf(PlanStatus.New));
    CodeLineDto line = new CodeLineDto(OrdersBox, BillingBox, null, 1, null, PlanStatus: StatusOf(PlanStatus.Removed));
    CodeMapDto map = new CodeMapDto(new[] { orders }, new[] { line }, Array.Empty<CodeCrumbDto>());

    // When
    CodeMapOutput output = OutputMapper.CodeMapOf(CodeScopeRef.ForSystem(), map);

    // Then
    Assert.Equal(new[] { "new" }, Assert.Single(output.Boxes).PlanStatus);
    Assert.Equal(new[] { "removed" }, Assert.Single(output.Lines).PlanStatus);
  }

  [Fact]
  public void FindItems_CarryPlanStatus()
  {
    // Given
    FoundItemDto item = new FoundItemDto("Orders", "«component»", Array.Empty<string>(), FoundPlace.CurrentLevel, null, Orders, null, StatusOf(PlanStatus.Modified));

    // When
    FoundItemOutput output = OutputMapper.FoundItemOf(item);

    // Then
    Assert.Equal(new[] { "modified" }, output.PlanStatus);
  }

  private static PlanStatusDto StatusOf(params PlanStatus[] statuses) => new PlanStatusDto(statuses, null);
}
