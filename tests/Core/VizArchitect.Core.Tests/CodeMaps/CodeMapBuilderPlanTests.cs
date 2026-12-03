using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.CodeMaps.CodeMapBuilderTests;

namespace VizArchitect.Core.Tests.CodeMaps;

public class CodeMapBuilderPlanTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeOwner Core = CodeOwner.ForBuildUnit(OrdersId, CoreId);
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);

  [Fact]
  public void Build_UnderAPlan_GivesEachBoxAndLineItsStatus()
  {
    // Given
    PlanEntry renamed = PlanEntry.For(PlanItemRef.ForBuildUnit(OrdersId, CoreId), PlanEntryChange.Changed, Fields((PlanFields.Name, "Kernel")));
    PlannedSystem planned = OverlayMerge.Build(ApiCallingCore(), PlanWith(renamed));

    // When
    CodeMap map = BuildUnder(planned);

    // Then
    CodeMapBox core = Assert.Single(map.Boxes, box => box.Key == new CodeBoxKey(Core, null));
    CodeMapBox api = Assert.Single(map.Boxes, box => box.Key == new CodeBoxKey(Api, null));
    Assert.Equal(new[] { PlanStatus.Renamed }, core.PlanStatus?.Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, api.PlanStatus?.Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, Assert.Single(map.Lines).PlanStatus?.Statuses);
  }

  [Fact]
  public void Build_ARolledUpLineOfOnlyRemovedLinks_IsRemoved()
  {
    // Given
    PlanEntry removed = PlanEntry.For(PlanItemRef.ForBuildUnit(OrdersId, ApiId), PlanEntryChange.Removed, Fields());
    PlannedSystem planned = OverlayMerge.Build(ApiCallingCore(), PlanWith(removed));

    // When
    CodeMap map = BuildUnder(planned);

    // Then
    CodeMapLine line = Assert.Single(map.Lines);
    Assert.True(line.IsRollUp);
    Assert.Equal(new[] { PlanStatus.Removed }, line.PlanStatus?.Statuses);
  }

  [Fact]
  public void Build_WithNoPlan_LeavesStatusesOut()
  {
    // Given
    SoftwareSystem system = ApiCallingCore();

    // When
    CodeMap map = Build(system, CodeScope.ForComponent(OrdersId));

    // Then
    Assert.All(map.Boxes, box => Assert.Null(box.PlanStatus));
    Assert.All(map.Lines, line => Assert.Null(line.PlanStatus));
  }

  private static CodeMap BuildUnder(PlannedSystem planned)
  {
    CodeMapQuery query = new CodeMapQuery(CodeScope.ForComponent(OrdersId), Array.Empty<CodeBoxKey>(), false, CodeGrouping.Namespace, true, true, Array.Empty<CodeBoxKey>());
    CodeIndex index = new CodeIndex(planned.Shown);
    return CodeMapBuilder.Build(planned.Shown, index, query, Array.Empty<BuildUnitKey>(), planned);
  }

  private static SoftwareSystem ApiCallingCore()
  {
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Kernel.Clock.Tick", ItemKind.Member));
    CodeNode clock = Node("T:Kernel.Clock", CodeNodeKind.Type, "«class»", "Clock", null, null);
    CodeNode tick = Node("M:Kernel.Clock.Tick", CodeNodeKind.Member, "«method»", "Tick()", "T:Kernel.Clock", "T:Kernel.Clock");
    system.SetBuildUnitCode(OrdersId, CoreId, new BuildUnitCode(GeneratedAt, null, new[] { clock, tick }, Array.Empty<Integration>()));
    return system;
  }

  private static Plan PlanWith(params PlanEntry[] entries) => Planning.OverlayMergeTests.PlanWith(entries);

  private static IReadOnlyDictionary<string, string?> Fields(params (string Name, string? Value)[] fields)
  {
    return Planning.OverlayMergeTests.Fields(fields);
  }

  [Fact]
  public void Build_UnderAPlan_GivesTheGroupBoxItsPlanStatus()
  {
    // Given
    PlanEntry described = PlanEntry.For(PlanItemRef.ForPackageGroup(ItemId.Parse("logging")), PlanEntryChange.Changed, Fields((PlanFields.Description, "Writes logs")));
    PlannedSystem planned = OverlayMerge.Build(ApiCallingLogging(), PlanWith(described));

    // When
    CodeMap map = BuildUnder(planned);

    // Then
    CodeMapBox group = Assert.Single(map.Boxes, box => box.Key == LoggingGroupBox);
    Assert.Equal(new[] { PlanStatus.Modified }, group.PlanStatus?.Statuses);
  }
}
