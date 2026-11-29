using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class LinkingViewModelTests
{
  [Fact]
  public void VerdictFor_ReturnsThePairOrTheReason_AndNullForTheSource()
  {
    // Given
    MapBoxViewModel web = new MapBoxViewModel(ItemId.Parse("web"), "Web");
    MapBoxViewModel domain = new MapBoxViewModel(ItemId.Parse("domain"), "Domain");
    MapBoxViewModel data = new MapBoxViewModel(ItemId.Parse("data"), "Data");
    SourcePointDto packageManager = new SourcePointDto(ItemId.Parse("package-manager"), "package manager", IntegrationIcon.Package);
    LinkPairDto pair = new LinkPairDto(ItemId.Parse("package-reference"), "package reference", ItemId.Parse("package"), "package", IntegrationIcon.Package);
    Dictionary<ItemId, LinkTargetDto> verdicts = new Dictionary<ItemId, LinkTargetDto>
    {
      [domain.Id!] = new LinkTargetDto(pair, null),
      [data.Id!] = new LinkTargetDto(null, "This would make a loop."),
    };
    LinkingViewModel linking = new LinkingViewModel(web, packageManager, new LinkTargetsDto(new[] { pair }, verdicts));

    // When
    LinkTargetDto? forDomain = linking.VerdictFor(domain);
    LinkTargetDto? forData = linking.VerdictFor(data);
    LinkTargetDto? forSource = linking.VerdictFor(web);

    // Then
    Assert.Equal(pair, forDomain?.Pair);
    Assert.Equal("This would make a loop.", forData?.RefusedReason);
    Assert.Null(forSource);
  }
}
