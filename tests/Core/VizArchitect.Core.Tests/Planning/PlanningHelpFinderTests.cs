using VizArchitect.CodePort;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning;

public class PlanningHelpFinderTests
{
  private static readonly IReadOnlyDictionary<string, string> NoDetails = new Dictionary<string, string>();

  private static readonly CodeKey[] NoTypes = Array.Empty<CodeKey>();

  [Fact]
  public void HelpFor_ABuildUnitWithAHelpedAdapter_GivesItsHelp()
  {
    // Given
    FakeCodePlanningHelp help = new FakeCodePlanningHelp();
    PlanningHelpFinder finder = new PlanningHelpFinder(new ICodePlanningHelp[] { help });

    // When
    CodePlanningInfo info = finder.HelpFor(help.AdapterId);
    CodeKey key = finder.KeyFor(help.AdapterId, CodeKey.Parse("N:Shop"), CodeNodeKind.Type, "class", "Order", NoDetails, NoTypes);

    // Then
    Assert.Same(help.Help, info);
    Assert.Equal(CodeKey.Parse("N:Shop.Order"), key);
  }

  [Fact]
  public void HelpFor_NoAdapter_GivesPlainHelp()
  {
    // Given
    PlanningHelpFinder finder = new PlanningHelpFinder(new ICodePlanningHelp[] { new FakeCodePlanningHelp() });

    // When
    CodePlanningInfo noAdapter = finder.HelpFor(null);
    CodePlanningInfo unhelpedAdapter = finder.HelpFor(ItemId.Parse("java"));

    // Then
    Assert.Same(PlanningHelpFinder.PlainHelp, noAdapter);
    Assert.Same(PlanningHelpFinder.PlainHelp, unhelpedAdapter);
    Assert.Equal(
      new[] { CodeNodeKind.Namespace, CodeNodeKind.Folder, CodeNodeKind.File, CodeNodeKind.Type, CodeNodeKind.Member },
      noAdapter.Kinds.Select(kind => kind.Kind));
    Assert.All(noAdapter.Kinds, kind => Assert.Empty(kind.Details));
  }

  [Fact]
  public void KeyFor_NoHelp_MakesAKeyFromParentAndName()
  {
    // Given
    PlanningHelpFinder finder = new PlanningHelpFinder(Array.Empty<ICodePlanningHelp>());

    // When
    CodeKey top = finder.KeyFor(null, null, CodeNodeKind.Namespace, "«namespace»", "Shop", NoDetails, NoTypes);
    CodeKey inside = finder.KeyFor(null, top, CodeNodeKind.Type, "«type»", "Order", NoDetails, NoTypes);

    // Then
    Assert.Equal(CodeKey.Parse("Shop"), top);
    Assert.Equal(CodeKey.Parse("Shop.Order"), inside);
  }

  [Fact]
  public void NameFor_AHelpedAdapter_GivesItsName()
  {
    // Given
    FakeCodePlanningHelp help = new FakeCodePlanningHelp();
    PlanningHelpFinder finder = new PlanningHelpFinder(new ICodePlanningHelp[] { help });

    // When
    string name = finder.NameFor(help.AdapterId, CodeNodeKind.Member, "method", "Pay", NoDetails);

    // Then
    Assert.Equal("Pay()", name);
  }

  [Fact]
  public void NameFor_NoHelp_IsTheNameTyped()
  {
    // Given
    PlanningHelpFinder finder = new PlanningHelpFinder(Array.Empty<ICodePlanningHelp>());

    // When
    string name = finder.NameFor(null, CodeNodeKind.Member, "«member»", " Pay ", NoDetails);

    // Then
    Assert.Equal("Pay", name);
  }
}
