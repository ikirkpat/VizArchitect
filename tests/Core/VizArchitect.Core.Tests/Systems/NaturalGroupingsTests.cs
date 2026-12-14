using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class NaturalGroupingsTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");

  [Fact]
  public void For_BuildUnitOfAFolderLanguage_IsFolder()
  {
    // Given
    FakeCodeAdapter folderLanguage = FakeCodeAdapter.FolderLanguage();
    NaturalGroupings groupings = new NaturalGroupings(new[] { folderLanguage });
    SoftwareSystem system = SystemWithApi(FakeCodeAdapter.FolderLanguageId);
    CodeOwner api = CodeOwner.ForBuildUnit(OrdersId, ApiId);

    // When
    CodeGrouping grouping = groupings.For(system, api);

    // Then
    Assert.Equal(CodeGrouping.Folder, grouping);
  }

  [Fact]
  public void For_PackageOwner_IsNamespace()
  {
    // Given
    FakeCodeAdapter folderLanguage = FakeCodeAdapter.FolderLanguage();
    NaturalGroupings groupings = new NaturalGroupings(new[] { folderLanguage });
    SoftwareSystem system = SystemWithApi(FakeCodeAdapter.FolderLanguageId);
    CodeOwner package = CodeOwner.ForPackage("Newtonsoft.Json");

    // When
    CodeGrouping grouping = groupings.For(system, package);

    // Then
    Assert.Equal(CodeGrouping.Namespace, grouping);
  }

  [Fact]
  public void For_UnknownAdapter_IsNamespace()
  {
    // Given
    NaturalGroupings groupings = new NaturalGroupings(Array.Empty<FakeCodeAdapter>());
    SoftwareSystem system = SystemWithApi(FakeCodeAdapter.FolderLanguageId);
    CodeOwner api = CodeOwner.ForBuildUnit(OrdersId, ApiId);

    // When
    CodeGrouping grouping = groupings.For(system, api);

    // Then
    Assert.Equal(CodeGrouping.Namespace, grouping);
  }

  /// <summary>Makes a shop with one Orders component whose Api build unit is in the given language.</summary>
  internal static SoftwareSystem SystemWithApi(ItemId? languageAdapterId)
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Api", null, null, languageAdapterId);
    return system;
  }
}
