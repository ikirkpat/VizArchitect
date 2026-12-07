using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemPlanTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly DateTimeOffset EditedAt = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
  private static readonly IReadOnlyList<string> Links = new[] { "https://tickets.example/PAY-1" };

  [Fact]
  public void AddPlan_WithAValidIdAndTitle_AddsItWithCreatedAndUpdatedTimes()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);

    // When
    system.AddPlan(PlanId, "Add payments", "Take card payments", Links, StartedAt);

    // Then
    Plan plan = Assert.Single(system.Plans);
    Assert.Equal(PlanId, plan.Id);
    Assert.Equal("Add payments", plan.Title);
    Assert.Equal("Take card payments", plan.Description);
    Assert.Equal(Links, plan.Links);
    Assert.Equal(StartedAt, plan.CreatedAt);
    Assert.Equal(StartedAt, plan.UpdatedAt);
  }

  [Fact]
  public void AddPlan_WithATakenId_Throws()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Links, StartedAt);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddPlan(PlanId, "Other", null, Links, StartedAt));
    Assert.Single(system.Plans);
  }

  [Fact]
  public void AddPlan_WithABlankTitle_Throws()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);

    // When / Then
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.AddPlan(PlanId, "  ", null, Links, StartedAt));
    Assert.Equal(SoftwareSystem.BlankPlanTitleReason, exception.Message);
    Assert.Empty(system.Plans);
  }

  [Fact]
  public void AddPlan_WithABadId_Throws()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddPlan(ItemId.Parse("Add Payments"), "Add payments", null, Links, StartedAt));
    Assert.Empty(system.Plans);
  }

  [Fact]
  public void EditPlan_ChangesIdTitleDescriptionAndLinks_KeepsCreatedAt_SetsUpdatedAt()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Links, StartedAt);
    ItemId newId = ItemId.Parse("card-payments");
    string[] newLinks = { "https://docs.example/payments" };

    // When
    PlanPlace place = PlanPlace.InPlansFolderFor(PlanId);
    system.EditPlan(place, newId, "Card payments", "Cards only", newLinks, EditedAt, place);

    // Then
    Plan plan = Assert.Single(system.Plans);
    Assert.Equal(newId, plan.Id);
    Assert.Equal("Card payments", plan.Title);
    Assert.Equal("Cards only", plan.Description);
    Assert.Equal(newLinks, plan.Links);
    Assert.Equal(StartedAt, plan.CreatedAt);
    Assert.Equal(EditedAt, plan.UpdatedAt);
  }

  [Fact]
  public void RemovePlan_RemovesIt()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Links, StartedAt);

    // When
    system.RemovePlan(PlanPlace.InPlansFolderFor(PlanId));

    // Then
    Assert.Empty(system.Plans);
  }

  [Fact]
  public void AddPlan_SameIdAtAFileOutsideThePlansFolder_IsAllowed()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Links, StartedAt);
    string archived = Path.Combine(Path.GetTempPath(), "archive", "add-payments.vap");
    PlanPlace place = PlanPlace.AtFile(archived);

    // When
    system.AddPlan(PlanId, "Add payments (archived)", null, Links, StartedAt, place);

    // Then
    Assert.Equal(2, system.Plans.Count);
    Assert.Equal(place, system.Plans[1].Place);
  }

  [Fact]
  public void AddPlan_SameIdInThePlansFolder_IsRefusedNamingThePlan()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Links, StartedAt);
    PlanPlace place = PlanPlace.InPlansFolder("payments-again.vap");

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(
      () => system.AddPlan(PlanId, "Other", null, Links, StartedAt, place));

    // Then
    Assert.Contains("add-payments.vap", exception.Message);
    Assert.Single(system.Plans);
  }
}
