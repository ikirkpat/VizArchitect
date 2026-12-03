using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Flows;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Flows;

public class ClassBoxRunsTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeNode Service = Type("T:Orders.Service");
  private static readonly CodeNode Store = Type("T:Orders.Store");
  private static readonly CodeNode Mailer = Type("T:Orders.Mailer");
  private static readonly CodeNode Load = Member("M:Orders.Store.Load", Store);
  private static readonly CodeNode Save = Member("M:Orders.Store.Save", Store);
  private static readonly CodeNode Send = Member("M:Orders.Mailer.Send", Mailer);
  private static readonly CodeNode Check = Member("M:Orders.Service.Check", Service);

  [Fact]
  public void Group_RunOfOneType_SharesABox()
  {
    // Given
    ClassBoxRuns runs = NewRuns();

    // When
    IReadOnlyList<FlowTreeNode> grouped = runs.Group(new[] { Use(Load, "a"), Use(Save, "b") });

    // Then
    FlowClassBox box = Assert.Single(runs.Boxes);
    Assert.All(grouped, node => Assert.Equal(box.Id, node.ClassBoxId));
    Assert.Equal(new CodeBoxKey(Api, Store.Key), box.Type);
  }

  [Fact]
  public void Group_UseOfAnotherTypeBetween_SplitsTheRun()
  {
    // Given
    ClassBoxRuns runs = NewRuns();

    // When
    IReadOnlyList<FlowTreeNode> grouped = runs.Group(new[] { Use(Load, "a"), Use(Send, "b"), Use(Save, "c") });

    // Then
    Assert.Equal(3, grouped.Select(node => node.ClassBoxId).Distinct().Count());
    Assert.Equal(3, runs.Boxes.Count);
    Assert.Equal(runs.Boxes[0].CopyKey, runs.Boxes[2].CopyKey);
    Assert.NotEqual(runs.Boxes[0].CopyKey, runs.Boxes[1].CopyKey);
  }

  [Fact]
  public void Group_DecisionBetween_DoesNotSplit()
  {
    // Given
    ClassBoxRuns runs = NewRuns();
    FlowTreeNode decision = new FlowTreeNode("d", "step:d", FlowNodeKind.Decision, "ok", "ok", null, Array.Empty<FlowTreeBranch>(), null, 0);

    // When
    IReadOnlyList<FlowTreeNode> grouped = runs.Group(new[] { Use(Load, "a"), decision, Use(Save, "c") });

    // Then
    FlowClassBox box = Assert.Single(runs.Boxes);
    Assert.Equal(new[] { box.Id, null, box.Id }, grouped.Select(node => node.ClassBoxId));
  }

  [Fact]
  public void Group_ScopedMembersOwnType_HasNoBox()
  {
    // Given
    ClassBoxRuns runs = NewRuns();

    // When
    IReadOnlyList<FlowTreeNode> grouped = runs.Group(new[] { Use(Check, "a") });

    // Then
    Assert.Null(Assert.Single(grouped).ClassBoxId);
    Assert.Empty(runs.Boxes);
  }

  private static ClassBoxRuns NewRuns()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null);
    CodeNode[] nodes = { Service, Store, Mailer, Load, Save, Send, Check };
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(DateTimeOffset.UnixEpoch, null, nodes, Array.Empty<Integration>(), true));
    return new ClassBoxRuns(new CodeIndex(system), new CodeBoxKey(Api, Service.Key));
  }

  private static FlowTreeNode Use(CodeNode member, string path)
  {
    CodeBoxKey box = new CodeBoxKey(Api, member.Key);
    return new FlowTreeNode(path, FlowCopyKeys.OfMember(box), FlowNodeKind.MemberUse, member.Name, null, box, Array.Empty<FlowTreeBranch>(), null, 0);
  }

  private static CodeNode Type(string key)
  {
    return new CodeNode(CodeKey.Parse(key), CodeNodeKind.Type, "«class»", key, null, null);
  }

  private static CodeNode Member(string key, CodeNode type)
  {
    return new CodeNode(CodeKey.Parse(key), CodeNodeKind.Member, "«method»", key, type.Key, type.Key);
  }
}
