using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class StartingGroupingTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId NamespaceLanguageId = ItemId.Parse("csharp");

  [Fact]
  public void Of_AllBuildUnitsOneLanguage_IsThatLanguagesGrouping()
  {
    // Given
    NaturalGroupings groupings = GroupingsOfBothLanguages();
    SoftwareSystem system = SystemWithBuildUnitsIn(FakeCodeAdapter.FolderLanguageId, FakeCodeAdapter.FolderLanguageId);

    // When
    CodeGrouping grouping = StartingGrouping.Of(system, groupings);

    // Then
    Assert.Equal(CodeGrouping.Folder, grouping);
  }

  [Fact]
  public void Of_MixedGroupings_IsNamespace()
  {
    // Given
    NaturalGroupings groupings = GroupingsOfBothLanguages();
    SoftwareSystem system = SystemWithBuildUnitsIn(FakeCodeAdapter.FolderLanguageId, NamespaceLanguageId);

    // When
    CodeGrouping grouping = StartingGrouping.Of(system, groupings);

    // Then
    Assert.Equal(CodeGrouping.Namespace, grouping);
  }

  [Fact]
  public void Of_NoBuildUnits_IsNamespace()
  {
    // Given
    NaturalGroupings groupings = GroupingsOfBothLanguages();
    SoftwareSystem system = SystemWithBuildUnitsIn();

    // When
    CodeGrouping grouping = StartingGrouping.Of(system, groupings);

    // Then
    Assert.Equal(CodeGrouping.Namespace, grouping);
  }

  private static NaturalGroupings GroupingsOfBothLanguages()
  {
    FakeCodeAdapter folderLanguage = FakeCodeAdapter.FolderLanguage();
    FakeCodeAdapter namespaceLanguage = new FakeCodeAdapter(NamespaceLanguageId, CodeGrouping.Namespace);
    return new NaturalGroupings(new[] { folderLanguage, namespaceLanguage });
  }

  private static SoftwareSystem SystemWithBuildUnitsIn(params ItemId[] languageAdapterIds)
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    for (int index = 0; index < languageAdapterIds.Length; index++)
    {
      string buildUnitKey = "unit-" + index;
      ItemId buildUnitId = ItemId.Parse(buildUnitKey);
      string buildUnitName = "Unit " + index;
      ItemId languageAdapterId = languageAdapterIds[index];
      system.AddBuildUnit(OrdersId, buildUnitId, buildUnitName, null, null, languageAdapterId);
    }

    return system;
  }
}
