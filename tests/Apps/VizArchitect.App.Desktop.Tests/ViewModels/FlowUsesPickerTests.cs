using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class FlowUsesPickerTests
{
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));

  [Fact]
  public void Search_ListsFindResults()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    FoundItemDto load = new FoundItemDto(
      "Load()",
      "«method»",
      new[] { "Shop", "Store" },
      FoundPlace.ElsewhereInSystem,
      null,
      null,
      CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Store.Load")));
    FoundItemDto component = new FoundItemDto("Loans", "«component»", Array.Empty<string>(), FoundPlace.ElsewhereInSystem, null, ItemId.Parse("loans"), null);
    openSystem.ScriptFind(load, component);
    FlowUsesPicker picker = new FlowUsesPicker(openSystem);

    // When
    picker.Search("Lo");

    // Then
    Assert.Equal(new[] { load }, picker.Results);
  }
}
