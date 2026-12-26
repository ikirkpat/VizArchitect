using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanItemRefsTests
{
  [Fact]
  public void OfCodeBox_APackageGroupBox_GivesTheGroup()
  {
    // Given
    ItemId loggingId = ItemId.Parse("logging");
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(loggingId));

    // When
    PlanItemRef item = PlanItemRefs.OfCodeBox(box, null);

    // Then
    Assert.Equal(PlanItemRef.ForPackageGroup(loggingId), item);
  }

  [Fact]
  public void OfCodeBox_ARegionBox_IsTheRegion()
  {
    // Given
    ItemId domainId = ItemId.Parse("domain");
    CodeBoxRef box = CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(domainId));

    // When
    PlanItemRef item = PlanItemRefs.OfCodeBox(box, null);

    // Then
    Assert.Equal(PlanItemRef.ForRegion(domainId), item);
  }

  [Fact]
  public void NoteTargetOf_Box_GivesTheItemTheLevelNamesItBy()
  {
    // Given
    MapBoxViewModel orders = MapBoxViewModel.ForCode(BoxDto(ComponentBox, "Orders"));

    // When
    NoteTargetRef? target = PlanItemRefs.NoteTargetOf(orders, PlanItemRef.ForComponent(OrdersId));

    // Then
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForComponent(OrdersId)), target);
  }

  [Fact]
  public void NoteTargetOf_Box_CodeBoxTheLevelDoesntName_IsItsCodeItem()
  {
    // Given
    CodeBoxRef service = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Service"));
    MapBoxViewModel box = MapBoxViewModel.ForCode(BoxDto(service, "Service") with { Kind = CodeNodeKind.Type });

    // When
    NoteTargetRef? target = PlanItemRefs.NoteTargetOf(box, null);

    // Then
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForBox(ItemKind.Type, service)), target);
  }

  [Fact]
  public void NoteTargetOf_Box_PackageIsThePackage()
  {
    // Given
    CodeBoxRef serilog = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("serilog@4.0.0"));
    MapBoxViewModel box = MapBoxViewModel.ForCode(BoxDto(serilog, "Serilog"));

    // When
    NoteTargetRef? target = PlanItemRefs.NoteTargetOf(box, null);

    // Then
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForBox(ItemKind.ExternalPackage, serilog)), target);
  }

  [Fact]
  public void NoteTargetOf_Box_FlowDecisionStepGivesTheStep()
  {
    // Given
    FlowStepRef step = new FlowStepRef(Place, "1");
    FlowNodeDto decision = FlowNode("0.1", FlowNodeKind.Decision, null) with { Step = step };
    MapBoxViewModel box = MapBoxViewModel.ForFlowNode(decision);

    // When
    NoteTargetRef? target = PlanItemRefs.NoteTargetOf(box, PlanItemRef.ForFlowStep(Place, "1"));

    // Then
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForFlowStep(Place, "1")), target);
  }

  [Fact]
  public void NoteTargetOf_Box_MemberUseStepGivesItsUsedMember()
  {
    // Given
    CodeBoxRef save = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Store.Save"));
    FlowNodeDto use = FlowNode("0.0", FlowNodeKind.MemberUse, save) with { Step = new FlowStepRef(Place, "0") };
    MapBoxViewModel box = MapBoxViewModel.ForFlowNode(use);

    // When
    NoteTargetRef? target = PlanItemRefs.NoteTargetOf(box, PlanItemRef.ForFlowStep(Place, "0"));

    // Then
    Assert.Equal(NoteTargetRef.ForItem(PlanItemRef.ForBox(ItemKind.Member, save)), target);
  }

  [Fact]
  public void NoteLineOf_Line_GivesBothBoxesAndThePatternId()
  {
    // Given
    MapLineViewModel line = new MapLineViewModel(null, OrdersId.Value, "billing", "calls", 1, null, ArrowHeadStyle.Open);
    IntegrationPatternDto[] patterns = { new IntegrationPatternDto(ItemId.Parse("calls"), "calls") };
    PlanItemRef orders = PlanItemRef.ForComponent(OrdersId);
    PlanItemRef billing = PlanItemRef.ForComponent(ItemId.Parse("billing"));

    // When
    NoteLineRef noteLine = PlanItemRefs.NoteLineOf(line, orders, billing, patterns);

    // Then
    Assert.Equal(new NoteLineRef(orders, billing, ItemId.Parse("calls")), noteLine);
  }

  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeBoxRef ComponentBox = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId));
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeBoxRef Place = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Service.Place"));

  private static CodeBoxDto BoxDto(CodeBoxRef box, string name)
  {
    return new CodeBoxDto(box, name, "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  private static FlowNodeDto FlowNode(string path, FlowNodeKind kind, CodeBoxRef? box)
  {
    return new FlowNodeDto(path, "step:" + path, kind, "step", null, box, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, null);
  }

  public static TheoryData<string, string> BoxKeyCases()
  {
    return new TheoryData<string, string>
    {
      { "component", "orders" },
      { "build unit", "api" },
      { "external system", "stripe" },
      { "code node", MapBoxViewModel.KeyOf(CodeBoxRef.ForNode(CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api")), CodeKey.Parse("T:Shop.Order"))) },
      { "package group", MapBoxViewModel.KeyOf(CodeBoxRef.ForOwner(CodeOwnerRef.ForPackageGroup(ItemId.Parse("logging")))) },
    };
  }

  [Theory]
  [MemberData(nameof(BoxKeyCases))]
  public void BoxKeyOf_ANode_IsTheKeyItsLevelDrawsItUnder(string kind, string expected)
  {
    // Given
    NoteTargetRef target = NoteTargetRef.ForItem(NodeOfKind(kind));

    // When
    string? key = PlanItemRefs.BoxKeyOf(target);

    // Then
    Assert.Equal(expected, key);
  }

  [Fact]
  public void BoxKeyOf_ALine_IsNull()
  {
    // Given
    PlanItemRef orders = PlanItemRef.ForComponent(ItemId.Parse("orders"));
    PlanItemRef billing = PlanItemRef.ForComponent(ItemId.Parse("billing"));
    NoteTargetRef line = NoteTargetRef.ForLine(new NoteLineRef(orders, billing, null));

    // When
    string? key = PlanItemRefs.BoxKeyOf(line);

    // Then
    Assert.Null(key);
  }

  private static PlanItemRef NodeOfKind(string kind)
  {
    ItemId ordersId = ItemId.Parse("orders");
    ItemId apiId = ItemId.Parse("api");
    return kind switch
    {
      "component" => PlanItemRef.ForComponent(ordersId),
      "build unit" => PlanItemRef.ForBuildUnit(ordersId, apiId),
      "external system" => PlanItemRef.ForExternalSystem(ItemId.Parse("stripe")),
      "code node" => PlanItemRef.ForBox(ItemKind.Type, CodeBoxRef.ForNode(CodeOwnerRef.ForBuildUnit(ordersId, apiId), CodeKey.Parse("T:Shop.Order"))),
      _ => PlanItemRef.ForPackageGroup(ItemId.Parse("logging")),
    };
  }
}
