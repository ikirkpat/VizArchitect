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
  [Fact]
  public void MovePlannedCodeNode_ToAnotherBuildUnit_TakesEverythingInsideIt()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    system.MovePlannedCodeNode(WebOwner, WebNamespace, PayOwner, null);

    // Then
    CodeKey[] moved = { WebNamespace, Page, Show, Helper, Format };
    Assert.All(moved, key => Assert.NotNull(system.CodeNodeOf(PayOwner, key)));
    Assert.All(moved, key => Assert.Null(system.CodeNodeOf(WebOwner, key)));
    Assert.Null(system.CodeNodeOf(PayOwner, WebNamespace)!.NamespaceParent);
    Assert.Equal(Page, system.CodeNodeOf(PayOwner, Show)!.NamespaceParent);
  }

  [Fact]
  public void MovePlannedCodeNode_ToAnotherBuildUnit_RePointsEveryLinkEndInTheSubtree()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    system.MovePlannedCodeNode(WebOwner, Helper, DomainOwner, null);

    // Then
    Integration sendCallsFormat = Calls(PayOwner, Send.Value, DomainOwner, Format.Value, ItemKind.Member);
    Assert.Contains(sendCallsFormat, system.AllLinks());
    Assert.DoesNotContain(SendCallsFormat(), system.AllLinks());
  }

  [Fact]
  public void MovePlannedCodeNode_LinksThatStartInTheSubtree_MoveToTheNewOwnersList()
  {
    // Given
    SoftwareSystem toBuildUnit = Shop();
    SoftwareSystem toPackage = Shop();

    // When
    toBuildUnit.MovePlannedCodeNode(WebOwner, Page, PayOwner, PayNamespace);
    toPackage.MovePlannedCodeNode(WebOwner, Page, JsonOwner, null);

    // Then
    Integration payShowCallsPlace = Calls(PayOwner, Show.Value, DomainOwner, Place.Value, ItemKind.Member);
    Assert.Contains(payShowCallsPlace, toBuildUnit.Components[1].BuildUnits[0].Code!.Links);
    Assert.Empty(toBuildUnit.Components[0].BuildUnits[0].Code!.Links);
    Integration jsonShowCallsPlace = Calls(JsonOwner, Show.Value, DomainOwner, Place.Value, ItemKind.Member);
    Assert.Equal(new[] { jsonShowCallsPlace }, toPackage.ExternalPackages[0].Links);
  }

  [Fact]
  public void MovePlannedCodeNode_OutOfAPackage_IntoABuildUnit_Works()
  {
    // Given
    SoftwareSystem system = Shop();
    CodeNode[] jsonNodes =
    {
      Node(JsonNamespace.Value, CodeNodeKind.Namespace, "«namespace»", "Json", null, null),
      Node("T:Json.Writer", CodeNodeKind.Type, "«class»", "Writer", JsonNamespace.Value, null),
      Node("M:Json.Writer.Write", CodeNodeKind.Member, "«method»", "Write()", "T:Json.Writer", "T:Json.Writer"),
    };
    system.SetExternalPackages(new[] { new ExternalPackage("Json", "1.0.0", false, jsonNodes) });

    // When
    system.MovePlannedCodeNode(JsonOwner, CodeKey.Parse("T:Json.Writer"), DomainOwner, DomainNamespace);

    // Then
    Assert.Equal(DomainNamespace, system.CodeNodeOf(DomainOwner, CodeKey.Parse("T:Json.Writer"))!.NamespaceParent);
    Assert.NotNull(system.CodeNodeOf(DomainOwner, CodeKey.Parse("M:Json.Writer.Write")));
    Assert.Single(system.ExternalPackages[0].Nodes);
  }

  [Fact]
  public void MovePlannedCodeNode_RePointsEveryFlowStepThatUsesAMovedMember()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    system.MovePlannedCodeNode(DomainOwner, Order, JsonOwner, null);

    // Then
    FlowStep step = Assert.Single(system.CodeNodeOf(WebOwner, Show)!.Flow!.Steps);
    Assert.Equal(LinkEnd.ForCode(ItemKind.Member, JsonOwner, Place), step.Uses);
  }

  [Fact]
  public void MovePlannedCodeNode_AMovedMemberKeepsItsFlow()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    system.MovePlannedCodeNode(WebOwner, Page, PayOwner, null);

    // Then
    FlowStep step = Assert.Single(system.CodeNodeOf(PayOwner, Show)!.Flow!.Steps);
    Assert.Equal(ShowCallsPlaceKey, step.Key);
  }

  [Fact]
  public void MovePlannedCodeNode_AMovedTypeSitsAtTheTopOfItsNewOwnerInTheOtherGrouping()
  {
    // Given
    SoftwareSystem system = Shop();
    BuildUnitCode code = system.Components[0].BuildUnits[0].Code!;
    CodeNode folder = Node("F:src", CodeNodeKind.Folder, "«folder»", "src", null, null);
    List<CodeNode> nodes = code.Nodes
      .Select(node => node.Key == Helper ? Node(Helper.Value, CodeNodeKind.Type, "«class»", "Helper", WebNamespace.Value, "F:src") : node)
      .Append(folder)
      .ToList();
    system.SetBuildUnitCode(OrdersId, WebId, new BuildUnitCode(code.LastGeneratedAt, null, nodes, code.Links, true));
    system.SetBuildUnitCode(OrdersId, DomainId, WithoutDomainHelper(system));

    // When
    system.MovePlannedCodeNode(WebOwner, Helper, DomainOwner, DomainNamespace);

    // Then
    CodeNode moved = system.CodeNodeOf(DomainOwner, Helper)!;
    Assert.Equal((DomainNamespace, (CodeKey?)null), (moved.NamespaceParent, moved.FolderParent));
  }

  [Fact]
  public void MovePlannedCodeNode_ARefusedMove_ChangesNothing()
  {
    // Given
    SoftwareSystem system = Shop();
    List<Integration> linksBefore = system.AllLinks().ToList();

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.MovePlannedCodeNode(DomainOwner, Order, PayOwner, PayNamespace));

    // Then
    Assert.Equal("This would make a loop: Web → Pay → Web.", exception.Message);
    Assert.NotNull(system.CodeNodeOf(DomainOwner, Order));
    Assert.Null(system.CodeNodeOf(PayOwner, Order));
    Assert.Equal(linksBefore, system.AllLinks());
  }

  private static BuildUnitCode WithoutDomainHelper(SoftwareSystem system)
  {
    BuildUnitCode code = system.Components[0].BuildUnits[1].Code!;
    List<CodeNode> nodes = code.Nodes.Where(node => node.Key != DomainHelper).ToList();
    return new BuildUnitCode(code.LastGeneratedAt, null, nodes, code.Links, true);
  }
}
