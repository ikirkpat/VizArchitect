using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Flows;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Flows;

public class MethodFlowBuilderTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

  [Fact]
  public void Build_MethodWithUses_RootFansOutItsStepsInOrder()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode load = Member("M:Orders.Service.Load", "Load()", service);
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    MethodFlow flow = new MethodFlow(new[]
    {
      FlowStep.ForMemberUse("0", UseOf(load), 10),
      FlowStep.ForMemberUse("1", UseOf(save), 11),
      FlowStep.ForExit("2", "return", 12),
    });
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, flow);
    SoftwareSystem system = SystemWithApiCode(service, load, save, place);

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    FlowTreeNode root = tree.Root;
    Assert.Equal(FlowNodeKind.Method, root.Kind);
    Assert.Equal("Place()", root.Name);
    Assert.Equal(new CodeBoxKey(Api, place.Key), root.Box);
    IReadOnlyList<FlowTreeNode> steps = Assert.Single(root.Branches).Nodes;
    Assert.Equal(new[] { FlowNodeKind.MemberUse, FlowNodeKind.MemberUse, FlowNodeKind.Exit }, steps.Select(step => step.Kind));
    Assert.Equal(new[] { "Load()", "Save()", "return" }, steps.Select(step => step.Name));
    Assert.Equal(new CodeBoxKey(Api, load.Key), steps[0].Box);
    Assert.Equal(4, steps.Select(step => step.Path).Append(root.Path).Distinct().Count());
  }

  [Fact]
  public void Build_UsedOwnedMethodWithFlow_ExpandsUnderItsNode()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    CodeNode load = Member("M:Orders.Service.Load", "Load()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(save), 20)));
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(load), 10)));
    SoftwareSystem system = SystemWithApiCode(service, save, load, place);

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    FlowTreeNode loadNode = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    FlowTreeNode saveNode = Assert.Single(Assert.Single(loadNode.Branches).Nodes);
    Assert.Equal(new CodeBoxKey(Api, save.Key), saveNode.Box);
    Assert.Equal(new FlowStepKey(new CodeBoxKey(Api, load.Key), "0"), saveNode.Step);
    Assert.Empty(saveNode.Branches);
  }

  [Fact]
  public void Build_MethodAlreadyOnPath_IsAnArrowBackToTheEarlierPath()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeKey placeKey = CodeKey.Parse("M:Orders.Service.Place");
    CodeKey loadKey = CodeKey.Parse("M:Orders.Service.Load");
    LinkEnd usePlace = LinkEnd.ForCode(ItemKind.Member, Api, placeKey);
    LinkEnd useLoad = LinkEnd.ForCode(ItemKind.Member, Api, loadKey);
    CodeNode load = Member(loadKey.Value, "Load()", service, FlowOf(FlowStep.ForMemberUse("0", usePlace, 20), FlowStep.ForMemberUse("1", useLoad, 21)));
    CodeNode place = Member(placeKey.Value, "Place()", service, FlowOf(FlowStep.ForMemberUse("0", useLoad, 10)));
    SoftwareSystem system = SystemWithApiCode(service, load, place);

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    FlowTreeNode loadNode = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    IReadOnlyList<FlowTreeNode> underLoad = Assert.Single(loadNode.Branches).Nodes;
    Assert.All(underLoad, node => Assert.Equal(FlowNodeKind.ArrowBack, node.Kind));
    Assert.Equal(new[] { tree.Root.Path, loadNode.Path }, underLoad.Select(node => node.LoopsBackTo));
    Assert.All(underLoad, node => Assert.Empty(node.Branches));
  }

  [Fact]
  public void Build_ArrowBack_IsAMemberUseStep()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeKey placeKey = CodeKey.Parse("M:Orders.Service.Place");
    CodeKey loadKey = CodeKey.Parse("M:Orders.Service.Load");
    CodeNode load = Member(loadKey.Value, "Load()", service, FlowOf(FlowStep.ForMemberUse("0", LinkEnd.ForCode(ItemKind.Member, Api, placeKey), 20)));
    CodeNode place = Member(placeKey.Value, "Place()", service, FlowOf(FlowStep.ForMemberUse("0", LinkEnd.ForCode(ItemKind.Member, Api, loadKey), 10)));
    SoftwareSystem system = SystemWithApiCode(service, load, place);

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    FlowTreeNode loadNode = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    FlowTreeNode arrowBack = Assert.Single(Assert.Single(loadNode.Branches).Nodes);
    Assert.Equal(FlowNodeKind.ArrowBack, arrowBack.Kind);
    Assert.Equal(FlowNodeKind.MemberUse, arrowBack.StepKind);
  }

  [Fact]
  public void Build_ExternalMember_IsALeaf()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode convert = Type("T:Json.Convert", "Convert");
    MethodFlow writeFlow = FlowOf(FlowStep.ForExit("0", "return", 1));
    CodeNode write = Member("M:Json.Convert.Write", "Write()", convert, writeFlow);
    ExternalPackage json = new ExternalPackage("Json", "1.0.0", false, new[] { convert, write });
    CodeOwner jsonOwner = CodeOwner.ForPackage(json.Key);
    LinkEnd useWrite = LinkEnd.ForCode(ItemKind.Member, jsonOwner, write.Key);
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(FlowStep.ForMemberUse("0", useWrite, 10)));
    SoftwareSystem system = SystemWithApiCode(service, place);
    system.SetExternalPackages(new[] { json });

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    FlowTreeNode writeNode = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.Equal(new CodeBoxKey(jsonOwner, write.Key), writeNode.Box);
    Assert.Empty(writeNode.Branches);
  }

  [Fact]
  public void Build_PropertyWithCodeAndOperator_Expand_ConstructorDoesNot()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    MethodFlow usesSave = FlowOf(FlowStep.ForMemberUse("0", UseOf(save), 20));
    CodeNode total = new CodeNode(CodeKey.Parse("P:Orders.Service.Total"), CodeNodeKind.Member, "«property»", "Total", service.Key, service.Key, flow: usesSave);
    CodeNode plus = new CodeNode(CodeKey.Parse("M:Orders.Service.op_Addition"), CodeNodeKind.Member, "«operator»", "operator +", service.Key, service.Key, flow: usesSave);
    CodeNode constructor = new CodeNode(CodeKey.Parse("M:Orders.Service.#ctor"), CodeNodeKind.Member, "«constructor»", "Service()", service.Key, service.Key);
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(
      FlowStep.ForMemberUse("0", UseOf(total), 10),
      FlowStep.ForMemberUse("1", UseOf(plus), 11),
      FlowStep.ForMemberUse("2", UseOf(constructor), 12)));
    SoftwareSystem system = SystemWithApiCode(service, save, total, plus, constructor, place);

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    IReadOnlyList<FlowTreeNode> uses = Assert.Single(tree.Root.Branches).Nodes;
    Assert.Equal(new[] { 1, 1, 0 }, uses.Select(use => use.Branches.Count));
    Assert.Equal(new CodeBoxKey(Api, save.Key), Assert.Single(uses[0].Branches[0].Nodes).Box);
  }

  [Fact]
  public void Build_InterfaceUse_IsADecisionWithABranchPerImplementation()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    CodeNode notifier = new CodeNode(CodeKey.Parse("T:Orders.INotifier"), CodeNodeKind.Type, "«interface»", "INotifier", null, null);
    CodeNode send = Member("M:Orders.INotifier.Send", "Send()", notifier);
    CodeNode email = Type("T:Orders.Email", "Email");
    CodeNode emailSend = Member("M:Orders.Email.Send", "Send()", email, FlowOf(FlowStep.ForMemberUse("0", UseOf(save), 30)));
    CodeNode sms = Type("T:Orders.Sms", "Sms");
    CodeNode smsSend = Member("M:Orders.Sms.Send", "Send()", sms, FlowOf(FlowStep.ForExit("0", "return", 40)));
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(send), 10)));
    Integration[] links = { Implements(email, notifier), Implements(sms, notifier) };
    SoftwareSystem system = SystemWithApiCode(links, service, save, notifier, send, email, emailSend, sms, smsSend, place);

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    FlowTreeNode decision = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.Equal(FlowNodeKind.Decision, decision.Kind);
    Assert.Equal(new CodeBoxKey(Api, send.Key), decision.Box);
    Assert.Equal(new[] { "Email", "Sms" }, decision.Branches.Select(branch => branch.Label));
    FlowTreeNode emailNode = Assert.Single(decision.Branches[0].Nodes);
    Assert.Equal(new CodeBoxKey(Api, emailSend.Key), emailNode.Box);
    Assert.Equal(new CodeBoxKey(Api, save.Key), Assert.Single(Assert.Single(emailNode.Branches).Nodes).Box);
  }

  [Fact]
  public void Build_UseOfAnInterfaceMemberWithImplementsLinks_IsADecisionOverImplementations()
  {
    // Given
    CodeNode module = new CodeNode(CodeKey.Parse("module:src/shapes.ts"), CodeNodeKind.Type, "«module»", "shapes", null, null);
    CodeNode shape = new CodeNode(CodeKey.Parse("type:src/shapes.ts#Shape"), CodeNodeKind.Type, "«interface»", "Shape", module.Key, module.Key);
    CodeNode area = Member("member:src/shapes.ts#Shape.area()", "area()", shape);
    CodeNode square = new CodeNode(CodeKey.Parse("type:src/shapes.ts#Square"), CodeNodeKind.Type, "«class»", "Square", module.Key, module.Key);
    CodeNode squareArea = Member("member:src/shapes.ts#Square.area()", "area()", square, FlowOf(FlowStep.ForExit("0", "return", 12)));
    CodeNode circle = new CodeNode(CodeKey.Parse("type:src/shapes.ts#Circle"), CodeNodeKind.Type, "«class»", "Circle", module.Key, module.Key);
    CodeNode circleArea = Member("member:src/shapes.ts#Circle.area()", "area()", circle, FlowOf(FlowStep.ForExit("0", "return", 18)));
    CodeNode measure = Member("member:src/shapes.ts#measure(Shape)", "measure(Shape)", module, FlowOf(FlowStep.ForMemberUse("0", UseOf(area), 23)));
    Integration[] links = { Implements(square, shape), Implements(circle, shape) };
    SoftwareSystem system = SystemWithApiCode(links, module, shape, area, square, squareArea, circle, circleArea, measure);

    // When
    MethodFlowTree tree = Build(system, measure);

    // Then
    FlowTreeNode decision = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.Equal(FlowNodeKind.Decision, decision.Kind);
    Assert.Equal(new CodeBoxKey(Api, area.Key), decision.Box);
    Assert.Equal(new[] { "Circle", "Square" }, decision.Branches.Select(branch => branch.Label).Order(StringComparer.Ordinal));
  }

  [Fact]
  public void Build_InterfaceUse_IsAMemberUseStepDrawnAsADecision()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode notifier = new CodeNode(CodeKey.Parse("T:Orders.INotifier"), CodeNodeKind.Type, "«interface»", "INotifier", null, null);
    CodeNode send = Member("M:Orders.INotifier.Send", "Send()", notifier);
    CodeNode email = Type("T:Orders.Email", "Email");
    CodeNode emailSend = Member("M:Orders.Email.Send", "Send()", email, FlowOf(FlowStep.ForExit("0", "return", 30)));
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(send), 10)));
    SoftwareSystem system = SystemWithApiCode(new[] { Implements(email, notifier) }, service, notifier, send, email, emailSend, place);

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    FlowTreeNode decision = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.Equal(FlowNodeKind.Decision, decision.Kind);
    Assert.Equal(FlowNodeKind.MemberUse, decision.StepKind);
  }

  [Fact]
  public void Build_OverridableUse_IncludesTheBaseBodyAsABranch()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    CodeNode animal = Type("T:Orders.Animal", "Animal");
    CodeNode speak = Member("M:Orders.Animal.Speak", "Speak()", animal, FlowOf(FlowStep.ForMemberUse("0", UseOf(save), 30)));
    CodeNode dog = Type("T:Orders.Dog", "Dog");
    CodeNode bark = Member("M:Orders.Dog.Speak", "Speak()", dog, FlowOf(FlowStep.ForExit("0", "return", 40)));
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(speak), 10)));
    SoftwareSystem system = SystemWithApiCode(new[] { Inherits(dog, animal) }, service, save, animal, speak, dog, bark, place);

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    FlowTreeNode decision = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.Equal(FlowNodeKind.Decision, decision.Kind);
    Assert.Equal(new[] { "Animal", "Dog" }, decision.Branches.Select(branch => branch.Label));
    Assert.Equal(new CodeBoxKey(Api, speak.Key), Assert.Single(decision.Branches[0].Nodes).Box);
    Assert.Equal(new CodeBoxKey(Api, bark.Key), Assert.Single(decision.Branches[1].Nodes).Box);
  }

  [Fact]
  public void Build_InterfaceUseWithNoImplementation_IsALeaf()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode notifier = new CodeNode(CodeKey.Parse("T:Orders.INotifier"), CodeNodeKind.Type, "«interface»", "INotifier", null, null);
    CodeNode send = Member("M:Orders.INotifier.Send", "Send()", notifier);
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(send), 10)));
    SoftwareSystem system = SystemWithApiCode(service, notifier, send, place);

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    FlowTreeNode use = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.Equal(FlowNodeKind.MemberUse, use.Kind);
    Assert.Empty(use.Branches);
  }

  [Fact]
  public void Build_PlatformLibraryUse_IsLeftOutUnlessShown()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode console = Type("T:System.Console", "Console");
    CodeNode writeLine = Member("M:System.Console.WriteLine", "WriteLine()", console);
    ExternalPackage runtime = new ExternalPackage("System.Runtime", "10.0.0", true, new[] { console, writeLine });
    LinkEnd useWriteLine = LinkEnd.ForCode(ItemKind.Member, CodeOwner.ForPackage(runtime.Key), writeLine.Key);
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(
      FlowStep.ForMemberUse("0", useWriteLine, 10),
      FlowStep.ForExit("1", "return", 11)));
    SoftwareSystem system = SystemWithApiCode(service, place);
    system.SetExternalPackages(new[] { runtime });

    // When
    MethodFlowTree hidden = Build(system, place);
    MethodFlowTree shown = Build(system, place, showsPlatformLibraries: true);

    // Then
    Assert.Equal(new[] { FlowNodeKind.Exit }, Assert.Single(hidden.Root.Branches).Nodes.Select(node => node.Kind));
    Assert.Equal(new[] { FlowNodeKind.MemberUse, FlowNodeKind.Exit }, Assert.Single(shown.Root.Branches).Nodes.Select(node => node.Kind));
  }

  [Fact]
  public void Build_CollapsedPath_HasNoChildren()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    CodeNode load = Member("M:Orders.Service.Load", "Load()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(save), 20)));
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(load), 10)));
    SoftwareSystem system = SystemWithApiCode(service, save, load, place);
    string loadPath = Assert.Single(Build(system, place).Root.Branches[0].Nodes).Path;

    // When
    MethodFlowTree tree = Build(system, place, false, loadPath);

    // Then
    FlowTreeNode loadNode = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.True(loadNode.IsCollapsed);
    Assert.True(loadNode.CanCollapse);
    Assert.Empty(loadNode.Branches);
  }

  [Fact]
  public void Build_UsedMemberBelowTheTop_StartsWithItsOwnFlowClosed()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    CodeNode load = Member("M:Orders.Service.Load", "Load()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(save), 20)));
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(load), 10)));
    SoftwareSystem system = SystemWithApiCode(service, save, load, place);

    // When
    MethodFlowTree tree = BuildScopedInto(system, place);

    // Then
    FlowTreeNode loadNode = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.True(loadNode.IsCollapsed);
    Assert.True(loadNode.CanCollapse);
    Assert.Empty(loadNode.Branches);
  }

  [Fact]
  public void Build_UsedMemberInOpened_ExpandsItsOwnFlow()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    CodeNode load = Member("M:Orders.Service.Load", "Load()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(save), 20)));
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(load), 10)));
    SoftwareSystem system = SystemWithApiCode(service, save, load, place);
    string loadPath = Assert.Single(BuildScopedInto(system, place).Root.Branches[0].Nodes).Path;

    // When
    MethodFlowTree tree = BuildScopedInto(system, place, loadPath);

    // Then
    FlowTreeNode loadNode = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.False(loadNode.IsCollapsed);
    FlowTreeNode saveNode = Assert.Single(Assert.Single(loadNode.Branches).Nodes);
    Assert.Equal(new CodeBoxKey(Api, save.Key), saveNode.Box);
  }

  [Fact]
  public void Build_ClosedUsedMember_KeepsTheInnerFunctionsPassedToIt()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    CodeNode each = Member("M:Orders.Service.Each", "Each()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(save), 30)));
    FlowStep lambda = new FlowStep("1", FlowNodeKind.InnerFunction, null, null, "item => …", 11, new[] { new FlowBranch(null, new[] { FlowStep.ForMemberUse("0", UseOf(save), 11) }) });
    FlowStep eachUse = new FlowStep("0", FlowNodeKind.MemberUse, UseOf(each), null, null, 10, new[] { new FlowBranch(null, new[] { lambda }) });
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(eachUse));
    SoftwareSystem system = SystemWithApiCode(service, save, each, place);

    // When
    MethodFlowTree tree = BuildScopedInto(system, place);

    // Then
    FlowTreeNode eachNode = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.True(eachNode.IsCollapsed);
    FlowTreeNode lambdaNode = Assert.Single(Assert.Single(eachNode.Branches).Nodes);
    Assert.Equal(FlowNodeKind.InnerFunction, lambdaNode.Kind);
    Assert.Single(Assert.Single(lambdaNode.Branches).Nodes);
  }

  [Fact]
  public void Build_OpensUsedMembers_ExpandsEveryUsedMember()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    CodeNode load = Member("M:Orders.Service.Load", "Load()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(save), 20)));
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(FlowStep.ForMemberUse("0", UseOf(load), 10)));
    SoftwareSystem system = SystemWithApiCode(service, save, load, place);
    MethodFlowQuery query = new MethodFlowQuery(new CodeBoxKey(Api, place.Key), Array.Empty<string>(), Array.Empty<string>(), true, false);

    // When
    MethodFlowTree tree = MethodFlowBuilder.Build(system, new CodeIndex(system), query);

    // Then
    FlowTreeNode loadNode = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.False(loadNode.IsCollapsed);
    Assert.Single(Assert.Single(loadNode.Branches).Nodes);
  }

  [Fact]
  public void Build_DecisionInTheScopedMethod_StartsOpen()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    FlowStep decision = new FlowStep("0", FlowNodeKind.Decision, null, "valid", null, 10, new[] { new FlowBranch("valid", new[] { FlowStep.ForMemberUse("0", UseOf(save), 11) }) });
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(decision));
    SoftwareSystem system = SystemWithApiCode(service, save, place);

    // When
    MethodFlowTree tree = BuildScopedInto(system, place);

    // Then
    FlowTreeNode decisionNode = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.False(decisionNode.IsCollapsed);
    Assert.Single(Assert.Single(decisionNode.Branches).Nodes);
  }

  [Fact]
  public void Build_SameMemberTwice_SameCopyKeyDifferentPaths()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode save = Member("M:Orders.Service.Save", "Save()", service);
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(
      FlowStep.ForMemberUse("0", UseOf(save), 10),
      FlowStep.ForMemberUse("1", UseOf(save), 11)));
    SoftwareSystem system = SystemWithApiCode(service, save, place);

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    IReadOnlyList<FlowTreeNode> uses = Assert.Single(tree.Root.Branches).Nodes;
    Assert.Equal(uses[0].CopyKey, uses[1].CopyKey);
    Assert.NotEqual(uses[0].Path, uses[1].Path);
  }

  [Fact]
  public void Build_DecisionInMethodExpandedTwice_SameCopyKey()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    FlowStep decision = new FlowStep("0", FlowNodeKind.Decision, null, "ok", null, 20, new[] { new FlowBranch("ok", Array.Empty<FlowStep>()) });
    CodeNode load = Member("M:Orders.Service.Load", "Load()", service, FlowOf(decision));
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(
      FlowStep.ForMemberUse("0", UseOf(load), 10),
      FlowStep.ForMemberUse("1", UseOf(load), 11)));
    SoftwareSystem system = SystemWithApiCode(service, load, place);

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    IReadOnlyList<FlowTreeNode> uses = Assert.Single(tree.Root.Branches).Nodes;
    FlowTreeNode first = Assert.Single(uses[0].Branches[0].Nodes);
    FlowTreeNode second = Assert.Single(uses[1].Branches[0].Nodes);
    Assert.Equal(first.CopyKey, second.CopyKey);
    Assert.NotEqual(first.CopyKey, uses[0].CopyKey);
  }

  [Fact]
  public void Build_MemberWithoutFlow_ThrowsDomainRuleException()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service);
    SoftwareSystem system = SystemWithApiCode(service, place);

    // When
    DomainRuleException error = Assert.Throws<DomainRuleException>(() => Build(system, place));

    // Then
    Assert.Equal(MethodFlowBuilder.NoFlowReason, error.Message);
  }

  [Fact]
  public void Build_AMemberWithItsOwnFlowInABuildUnitNotReadSinceFlows_ShowsItsFlow()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, FlowOf(FlowStep.ForExit("0", "return", 10)));
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, new[] { service, place }, Array.Empty<Integration>()));

    // When
    MethodFlowTree tree = Build(system, place);

    // Then
    FlowTreeNode exit = Assert.Single(Assert.Single(tree.Root.Branches).Nodes);
    Assert.Equal(FlowNodeKind.Exit, exit.Kind);
  }

  [Fact]
  public void Build_AMemberWithNoFlowInABuildUnitNotReadSinceFlows_ThrowsDomainRuleException()
  {
    // Given
    CodeNode service = Type("T:Orders.Service", "Service");
    CodeNode place = Member("M:Orders.Service.Place", "Place()", service, null);
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, new[] { service, place }, Array.Empty<Integration>()));

    // When
    DomainRuleException error = Assert.Throws<DomainRuleException>(() => Build(system, place));

    // Then
    Assert.Equal(MethodFlowBuilder.NotRefreshedReason, error.Message);
  }

  private static Integration Implements(CodeNode type, CodeNode contract)
  {
    LinkEnd source = LinkEnd.ForCode(ItemKind.Type, Api, type.Key);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, Api, contract.Key);
    return new Integration(source, IntegrationCatalog.TypePointId, target, IntegrationCatalog.InterfaceId, IntegrationCatalog.ImplementsId);
  }

  private static Integration Inherits(CodeNode type, CodeNode baseType)
  {
    LinkEnd source = LinkEnd.ForCode(ItemKind.Type, Api, type.Key);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Type, Api, baseType.Key);
    return new Integration(source, IntegrationCatalog.DerivedId, target, IntegrationCatalog.BaseId, IntegrationCatalog.InheritsId);
  }

  private static MethodFlow FlowOf(params FlowStep[] steps)
  {
    return new MethodFlow(steps);
  }

  private static MethodFlowTree Build(SoftwareSystem system, CodeNode member, bool showsPlatformLibraries = false, params string[] collapsed)
  {
    MethodFlowQuery query = new MethodFlowQuery(new CodeBoxKey(Api, member.Key), collapsed, Array.Empty<string>(), true, showsPlatformLibraries);
    return MethodFlowBuilder.Build(system, new CodeIndex(system), query);
  }

  // Asks the way the desktop does on scoping in: used members start closed unless opened.
  private static MethodFlowTree BuildScopedInto(SoftwareSystem system, CodeNode member, params string[] opened)
  {
    MethodFlowQuery query = new MethodFlowQuery(new CodeBoxKey(Api, member.Key), Array.Empty<string>(), opened, false, false);
    return MethodFlowBuilder.Build(system, new CodeIndex(system), query);
  }

  private static SoftwareSystem SystemWithApiCode(params CodeNode[] nodes)
  {
    return SystemWithApiCode(Array.Empty<Integration>(), nodes);
  }

  private static SoftwareSystem SystemWithApiCode(IReadOnlyList<Integration> links, params CodeNode[] nodes)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null);
    system.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(GeneratedAt, null, nodes, links, true));
    return system;
  }

  private static CodeNode Type(string key, string name)
  {
    return new CodeNode(CodeKey.Parse(key), CodeNodeKind.Type, "«class»", name, null, null);
  }

  private static CodeNode Member(string key, string name, CodeNode type, MethodFlow? flow = null)
  {
    return new CodeNode(CodeKey.Parse(key), CodeNodeKind.Member, "«method»", name, type.Key, type.Key, flow: flow);
  }

  private static LinkEnd UseOf(CodeNode member)
  {
    return LinkEnd.ForCode(ItemKind.Member, Api, member.Key);
  }
}
