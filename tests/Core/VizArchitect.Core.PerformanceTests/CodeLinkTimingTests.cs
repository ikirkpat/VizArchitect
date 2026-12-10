using System.Diagnostics;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.PerformanceTests;

/// <summary>
/// How long Core takes to take in the generated code of a build unit with as many code links as
/// MiRead's backend tests (about 93,000). The target is for a Release build, so run this with
/// <c>-c Release -- xUnit.Explicit=only</c>.
/// </summary>
[Trait("Category", "Performance")]
public class CodeLinkTimingTests
{
  private const int MemberCount = 1000;
  private const int CallsPerMember = 100;

  // A quarter above setting the code (about 100 ms), rounded up to 100 ms. Before the duplicate
  // check used a set, it took about 48 s.
  private static readonly TimeSpan SetCodeTarget = TimeSpan.FromMilliseconds(200);
  private static readonly ItemId ComponentId = ItemId.Parse("tests");
  private static readonly ItemId BuildUnitId = ItemId.Parse("backend-tests");
  private static readonly ItemId CalledBuildUnitId = ItemId.Parse("business");
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

  [Fact(Explicit = true)]
  public void SetBuildUnitCode_100000CodeLinks_StaysUnderTheTarget()
  {
    // Given
    SoftwareSystem system = SystemWithTwoBuildUnits();
    BuildUnitCode code = CodeWithManyCalls();

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    system.SetBuildUnitCode(ComponentId, BuildUnitId, code);
    stopwatch.Stop();

    // Then
    Assert.Equal(MemberCount * CallsPerMember, code.Links.Count);
    Assert.True(stopwatch.Elapsed <= SetCodeTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {SetCodeTarget.TotalMilliseconds} ms.");
  }

  private static SoftwareSystem SystemWithTwoBuildUnits()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("miread"), "MiRead", null);
    system.AddComponent(ComponentId, "Tests", null);
    system.AddBuildUnit(ComponentId, BuildUnitId, "Backend Tests", null, null);
    system.AddBuildUnit(ComponentId, CalledBuildUnitId, "Business", null, null);
    return system;
  }

  // Each test method calls a hundred methods of the business build unit, so no link is there twice.
  private static BuildUnitCode CodeWithManyCalls()
  {
    CodeNode testClass = new CodeNode(CodeKey.Parse("T:Tests.BackendTests"), CodeNodeKind.Type, "«class»", "BackendTests", null, null);
    List<CodeNode> nodes = new List<CodeNode> { testClass };
    List<Integration> links = new List<Integration>();
    for (int member = 0; member < MemberCount; member++)
    {
      CodeKey memberKey = CodeKey.Parse($"M:Tests.BackendTests.Test{member}");
      nodes.Add(new CodeNode(memberKey, CodeNodeKind.Member, "«method»", $"Test{member}", testClass.Key, testClass.Key));
      for (int call = 0; call < CallsPerMember; call++)
      {
        links.Add(CallFrom(memberKey, $"M:Business.Service.Method{call}"));
      }
    }

    return new BuildUnitCode(GeneratedAt, null, nodes, links);
  }

  private static Integration CallFrom(CodeKey memberKey, string calledKey)
  {
    LinkEnd source = LinkEnd.ForCode(ItemKind.Member, CodeOwner.ForBuildUnit(ComponentId, BuildUnitId), memberKey);
    LinkEnd target = LinkEnd.ForCode(ItemKind.Member, CodeOwner.ForBuildUnit(ComponentId, CalledBuildUnitId), CodeKey.Parse(calledKey));
    return new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);
  }
}
