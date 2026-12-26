using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RegionDialogViewModelTests
{
  private static readonly CodeScopeRef Level = CodeScopeRef.ForSystem();

  [Fact]
  public void ForAdd_StartsAsASolidRectangleInTheSuggestedColor()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.SuggestedRegionColor = RegionColor.Parse("#ABCDEF");

    // When
    RegionDialogViewModel dialog = RegionDialogViewModel.ForAdd(openSystem, Level, null);

    // Then
    Assert.Equal(DialogText.AddRegionTitle, dialog.Title);
    Assert.Equal(RegionShape.Rectangle, dialog.SelectedShape.Shape);
    Assert.Equal(Enum.GetValues<RegionShape>(), dialog.Shapes.Select(choice => choice.Shape));
    Assert.False(dialog.IsHollow);
    Assert.Equal(openSystem.SuggestedRegionColor, dialog.Color.Color);
  }

  [Fact]
  public async Task Accept_AddsTheRegionOnTheLevelAtTheSpot()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    RegionDialogViewModel dialog = RegionDialogViewModel.ForAdd(openSystem, Level, new MapDropSpot(40, 60));
    dialog.IdText = "domain";
    dialog.Name = "Domain";
    dialog.Description = " ";
    dialog.SelectedShape = dialog.Shapes.Single(choice => choice.Shape == RegionShape.Octagon);
    dialog.IsHollow = true;
    dialog.Color.Color = RegionColor.Parse("#102030");

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    RegionDto region = Assert.Single(openSystem.Current.Regions);
    Assert.Equal((ItemId.Parse("domain"), "Domain", null), (region.Id, region.Name, region.Description));
    Assert.Equal((RegionShape.Octagon, true, RegionColor.Parse("#102030")), (region.Shape, region.IsHollow, region.Color));
    Assert.Equal(new RegionPlacementOnLevelDto(Level, new RegionArrangementDto(X: 40, Y: 60), null), Assert.Single(region.Levels));
  }

  [Fact]
  public async Task ForAddSubRegion_AsksForNoShape()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    ItemId outerId = ItemId.Parse("outer");
    openSystem.AddRegion(outerId, "Outer", null, RegionShape.Circle, false, null, null, null, Level, null);
    RegionDialogViewModel dialog = RegionDialogViewModel.ForAddSubRegion(openSystem, Level, outerId);
    dialog.IdText = "part";
    dialog.Name = "Part";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.False(dialog.AsksForShape);
    Assert.Equal(DialogText.AddSubRegionTitle, dialog.Title);
    RegionDto part = openSystem.Current.Regions.Single(region => region.Id == ItemId.Parse("part"));
    Assert.True(part.IsSubRegion);
    Assert.Equal(outerId, part.ParentId);
  }

  [Fact]
  public async Task Accept_WhenCoreRefuses_ShowsTheReasonAndStaysOpen()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    string reason = "Another region already has the ID \"domain\".";
    openSystem.FailNextWith(reason);
    RegionDialogViewModel dialog = RegionDialogViewModel.ForAdd(openSystem, Level, null);
    dialog.IdText = "domain";
    dialog.Name = "Domain";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.Equal(reason, dialog.ErrorMessage);
    Assert.Empty(openSystem.Current.Regions);
  }

  [Fact]
  public async Task ForEdit_ASubRegion_HasNoShapeChoice()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    ItemId outerId = ItemId.Parse("outer");
    openSystem.AddRegion(outerId, "Outer", null, RegionShape.Circle, true, null, null, null, Level, null);
    openSystem.AddSubRegion(ItemId.Parse("part"), "Part", null, null, outerId, Level);
    RegionDialogViewModel ofPart = RegionDialogViewModel.ForEdit(openSystem, openSystem.Current.Regions[1]);
    RegionDialogViewModel ofOuter = RegionDialogViewModel.ForEdit(openSystem, openSystem.Current.Regions[0]);
    ofPart.Name = "Ports";

    // When
    bool isClosing = await ofPart.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.False(ofPart.AsksForShape);
    RegionDto part = openSystem.Current.Regions[1];
    Assert.Equal(("Ports", null, true), (part.Name, part.Shape, part.IsSubRegion));
    Assert.True(ofOuter.AsksForShape);
    Assert.Equal(DialogText.EditRegionTitle, ofOuter.Title);
    Assert.Equal(("outer", "Outer", RegionShape.Circle, true), (ofOuter.IdText, ofOuter.Name, ofOuter.SelectedShape.Shape, ofOuter.IsHollow));
  }
}
