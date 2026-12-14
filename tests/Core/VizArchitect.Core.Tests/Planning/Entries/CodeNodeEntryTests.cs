using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.CodeMaps;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning.Entries;

public class CodeNodeEntryTests
{
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));

  [Fact]
  public void FieldsIn_RecordsNamespaceParentForCSharp()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    CodeKey orderKey = CodeKey.Parse("T:Shop.Orders.Order");
    PlanItemRef order = PlanItemRef.ForCode(ItemKind.Type, Api, orderKey);
    PlanEntry entry = PlanEntry.For(order, PlanEntryChange.Changed, new Dictionary<string, string?>());

    // When
    IReadOnlyDictionary<string, string?>? fields = entry.FieldsIn(system, order);

    // Then
    Assert.Equal("N:Shop.Orders", fields![PlanFields.Parent]);
  }
}
