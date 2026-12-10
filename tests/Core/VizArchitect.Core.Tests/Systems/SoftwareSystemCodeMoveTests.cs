using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.CodeMaps.CodeMapBuilderTests;
using static VizArchitect.Core.Tests.Systems.CodeMoveSystems;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemCodeMoveTests
{
  [Fact]
  public void CodeMoveRefusalOf_AKindThatDoesntFitTheParentInAnotherBuildUnit_IsRefused()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    string? reason = system.CodeMoveRefusalOf(WebOwner, Format, DomainOwner, DomainNamespace);

    // Then
    Assert.Equal(string.Format(SoftwareSystem.KindDoesNotFitReasonFormat, "member", "in a namespace"), reason);
  }

  [Fact]
  public void CodeMoveRefusalOf_AParentInsideTheItem_IsRefused()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    string? reason = system.CodeMoveRefusalOf(WebOwner, Helper, WebOwner, Helper);

    // Then
    Assert.Equal(SoftwareSystem.MoveInsideItselfReason, reason);
  }

  [Fact]
  public void CodeMoveRefusalOf_ASameKindSameNameItemInTheOtherBuildUnit_IsRefused()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    string? reason = system.CodeMoveRefusalOf(WebOwner, Helper, DomainOwner, DomainNamespace);

    // Then
    Assert.Equal(string.Format(SoftwareSystem.SameNameTakenReasonFormat, "type", "Helper"), reason);
  }

  [Fact]
  public void CodeMoveRefusalOf_ANodeWithTheSameKeyInTheNewOwner_IsRefused()
  {
    // Given
    SoftwareSystem system = Shop();
    BuildUnitCode code = system.Components[1].BuildUnits[0].Code!;
    CodeNode sameKey = Node(Format.Value, CodeNodeKind.Member, "«method»", "Print()", Invoice.Value, Invoice.Value);
    List<CodeNode> nodes = code.Nodes.Append(sameKey).ToList();
    system.SetBuildUnitCode(BillingId, PayId, new BuildUnitCode(code.LastGeneratedAt, null, nodes, code.Links, true));

    // When
    string? reason = system.CodeMoveRefusalOf(WebOwner, Helper, PayOwner, PayNamespace);

    // Then
    Assert.Equal(string.Format(SoftwareSystem.CodeKeyTakenReasonFormat, Format), reason);
  }

  [Fact]
  public void CodeMoveRefusalOf_AnAllowedMove_IsNull()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    string? reason = system.CodeMoveRefusalOf(WebOwner, Page, PayOwner, PayNamespace);

    // Then
    Assert.Null(reason);
  }

  [Fact]
  public void CodeMoveVerdictFor_AMoveThatMakesABuildUnitLoop_IsRefusedNamingTheLoop()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    CodeMoveVerdict verdict = system.CodeMoveVerdictFor(DomainOwner, Order, PayOwner, PayNamespace);

    // Then
    Assert.Equal("This would make a loop: Web → Pay → Web.", verdict.RefusedReason);
  }

  [Fact]
  public void CodeMoveVerdictFor_AnAllowedMove_GivesTheLinksItAddsAndLeavesUnused()
  {
    // Given
    SoftwareSystem system = Shop();
    BuildUnitCode code = system.Components[0].BuildUnits[1].Code!;
    List<CodeNode> nodes = code.Nodes.Where(node => node.Key != DomainHelper).ToList();
    system.SetBuildUnitCode(OrdersId, DomainId, new BuildUnitCode(code.LastGeneratedAt, null, nodes, code.Links, true));

    // When
    CodeMoveVerdict verdict = system.CodeMoveVerdictFor(WebOwner, Helper, DomainOwner, DomainNamespace);

    // Then
    Assert.Null(verdict.RefusedReason);
    Assert.Equal(SavedReference(PayUnit, DomainUnit) with { IsFromCode = true }, Assert.Single(verdict.LinksAdded));
    Assert.True(Assert.Single(verdict.LinksUnused).IsSameLinkAs(SavedReference(PayUnit, WebUnit)));
  }

  [Fact]
  public void CodeMoveVerdictFor_InsideOneOwner_AddsNoLinks()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    CodeMoveVerdict verdict = system.CodeMoveVerdictFor(WebOwner, Helper, WebOwner, null);

    // Then
    Assert.Null(verdict.RefusedReason);
    Assert.Empty(verdict.LinksAdded);
    Assert.Empty(verdict.LinksUnused);
  }

  [Fact]
  public void CodeMoveVerdictFor_IntoAPackageThatUsesTheSystemsCode_IsAllowed()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    CodeMoveVerdict verdict = system.CodeMoveVerdictFor(WebOwner, Page, JsonOwner, JsonNamespace);

    // Then
    Assert.Null(verdict.RefusedReason);
    Assert.Empty(verdict.LinksAdded);
  }
  [Fact]
  public void PlannedCodeMoveTargetsFor_GivesAReasonOrNullForEveryCodeBoxAndOwnerTop()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    CodeMoveTargets targets = system.PlannedCodeMoveTargetsFor(WebOwner, Helper);

    // Then
    Assert.Equal(17, targets.RefusedReasons.Count);
    Assert.Null(targets.RefusedReasons[new CodeMoveTarget(DomainOwner, null)]);
    Assert.Null(targets.RefusedReasons[new CodeMoveTarget(PayOwner, PayNamespace)]);
    Assert.Equal(string.Format(SoftwareSystem.SameNameTakenReasonFormat, "type", "Helper"), targets.RefusedReasons[new CodeMoveTarget(DomainOwner, DomainNamespace)]);
    Assert.Equal(SoftwareSystem.MoveInsideItselfReason, targets.RefusedReasons[new CodeMoveTarget(WebOwner, Helper)]);
  }

  [Fact]
  public void PlannedCodeMoveTargetsFor_RefusesEveryTargetInABuildUnitThatWouldMakeALoop()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    CodeMoveTargets targets = system.PlannedCodeMoveTargetsFor(DomainOwner, Order);

    // Then
    string loop = "This would make a loop: Web → Pay → Web.";
    Assert.Equal(loop, targets.RefusedReasons[new CodeMoveTarget(PayOwner, null)]);
    Assert.Equal(loop, targets.RefusedReasons[new CodeMoveTarget(PayOwner, PayNamespace)]);
    Assert.Equal(loop, targets.RefusedReasons[new CodeMoveTarget(PayOwner, Invoice)]);
  }
}
