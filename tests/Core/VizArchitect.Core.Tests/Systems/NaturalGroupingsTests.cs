using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class NaturalGroupingsTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId FolderLanguageId = ItemId.Parse("folders");

  [Fact]
  public void For_BuildUnitOfAFolderLanguage_IsFolder()
  {
    // Given
    FakeCodeAdapter folderLanguage = new FakeCodeAdapter { Id = FolderLanguageId, NaturalGrouping = CodeGrouping.Folder };
    NaturalGroupings groupings = new NaturalGroupings(new[] { folderLanguage });
    SoftwareSystem system = SystemWithApi(FolderLanguageId);

    // When
    CodeGrouping grouping = groupings.For(system, CodeOwner.ForBuildUnit(OrdersId, ApiId));

    // Then
    Assert.Equal(CodeGrouping.Folder, grouping);
  }

  [Fact]
  public void For_PackageOwner_IsNamespace()
  {
    // Given
    FakeCodeAdapter folderLanguage = new FakeCodeAdapter { Id = FolderLanguageId, NaturalGrouping = CodeGrouping.Folder };
    NaturalGroupings groupings = new NaturalGroupings(new[] { folderLanguage });
    SoftwareSystem system = SystemWithApi(FolderLanguageId);

    // When
    CodeGrouping grouping = groupings.For(system, CodeOwner.ForPackage("Newtonsoft.Json"));

    // Then
    Assert.Equal(CodeGrouping.Namespace, grouping);
  }

  [Fact]
  public void For_UnknownAdapter_IsNamespace()
  {
    // Given
    NaturalGroupings groupings = new NaturalGroupings(Array.Empty<FakeCodeAdapter>());
    SoftwareSystem system = SystemWithApi(FolderLanguageId);

    // When
    CodeGrouping grouping = groupings.For(system, CodeOwner.ForBuildUnit(OrdersId, ApiId));

    // Then
    Assert.Equal(CodeGrouping.Namespace, grouping);
  }

  private static SoftwareSystem SystemWithApi(ItemId? languageAdapterId)
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Api", null, null, languageAdapterId);
    return system;
  }
}
