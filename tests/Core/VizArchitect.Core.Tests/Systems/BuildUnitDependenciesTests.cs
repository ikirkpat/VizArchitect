using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.CodeMaps.CodeMapBuilderTests;
using static VizArchitect.Core.Tests.Systems.CodeMoveSystems;

namespace VizArchitect.Core.Tests.Systems;

public class BuildUnitDependenciesTests
{
  [Fact]
  public void Of_CountsSavedPackageReferencesBetweenBuildUnits()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(system);

    // Then
    Assert.Equal(SavedReference(WebUnit, DomainUnit), dependencies.SavedLinkOf(WebUnit, DomainUnit));
    Assert.NotNull(dependencies.SavedLinkOf(PayUnit, WebUnit));
    Assert.Null(dependencies.SavedLinkOf(DomainUnit, WebUnit));
  }

  [Fact]
  public void Of_CountsCodeLinksThatCrossBuildUnits()
  {
    // Given
    SoftwareSystem system = Shop();

    // When
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(system);

    // Then
    Assert.Equal(1, dependencies.CodeLinkCountOf(WebUnit, DomainUnit));
    Assert.Equal(1, dependencies.CodeLinkCountOf(PayUnit, WebUnit));
    Assert.Equal(0, dependencies.CodeLinkCountOf(DomainUnit, WebUnit));
  }

  [Fact]
  public void Of_IgnoresPackagesComponentsAndLinksInsideOneBuildUnit()
  {
    // Given
    Integration showCallsFormat = Calls(WebOwner, Show.Value, WebOwner, Format.Value, ItemKind.Member);
    Integration formatCallsJson = Calls(WebOwner, Format.Value, JsonOwner, "M:Json.Write", ItemKind.Member);
    SoftwareSystem system = Shop();
    BuildUnitCode code = system.Components[0].BuildUnits[0].Code!;
    List<Integration> links = code.Links.Append(showCallsFormat).Append(formatCallsJson).ToList();
    system.SetBuildUnitCode(OrdersId, WebId, new BuildUnitCode(code.LastGeneratedAt, null, code.Nodes, links, true));

    // When
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(system);

    // Then
    Assert.Equal(0, dependencies.CodeLinkCountOf(WebUnit, WebUnit));
    Assert.Equal(new[] { DomainUnit }, dependencies.DependenciesOf(WebUnit));
  }

  [Fact]
  public void WithMove_TakesTheMovedLinksCountFromTheOldPairAndAddsItToTheNew()
  {
    // Given
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(Shop());
    CodeMoveLink sendCallsFormat = new CodeMoveLink(SendCallsFormat(), false, true);

    // When
    BuildUnitDependencies after = dependencies.WithMove(new[] { sendCallsFormat }, DomainOwner);

    // Then
    Assert.Equal(0, after.CodeLinkCountOf(PayUnit, WebUnit));
    Assert.Equal(1, after.CodeLinkCountOf(PayUnit, DomainUnit));
    Assert.Equal(1, dependencies.CodeLinkCountOf(PayUnit, WebUnit));
  }

  [Fact]
  public void WithMove_ALinkBetweenTheItemAndItsNewBuildUnitNoLongerCounts()
  {
    // Given
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(Shop());
    CodeMoveLink showCallsPlace = new CodeMoveLink(ShowCallsPlace(), true, false);

    // When
    BuildUnitDependencies after = dependencies.WithMove(new[] { showCallsPlace }, DomainOwner);

    // Then
    Assert.Equal(0, after.CodeLinkCountOf(WebUnit, DomainUnit));
    Assert.Equal(0, after.CodeLinkCountOf(DomainUnit, DomainUnit));
  }

  [Fact]
  public void WithMove_ALinkBetweenTheItemAndItsOldBuildUnitNowCounts()
  {
    // Given
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(Shop());
    Integration showCallsFormat = Calls(WebOwner, Show.Value, WebOwner, Format.Value, ItemKind.Member);
    CodeMoveLink moved = new CodeMoveLink(showCallsFormat, false, true);

    // When
    BuildUnitDependencies after = dependencies.WithMove(new[] { moved }, DomainOwner);

    // Then
    Assert.Equal(2, after.CodeLinkCountOf(WebUnit, DomainUnit));
  }

  [Fact]
  public void Loop_WhenBuildUnitsDependOnEachOther_ReturnsThePath()
  {
    // Given
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(Shop());
    CodeMoveLink showCallsPlace = new CodeMoveLink(ShowCallsPlace(), false, true);

    // When
    BuildUnitDependencies after = dependencies.WithMove(new[] { showCallsPlace }, PayOwner);

    // Then
    Assert.Equal(new[] { WebUnit, PayUnit, WebUnit }, after.Loop());
  }

  [Fact]
  public void Loop_WithNoCycle_ReturnsNull()
  {
    // Given
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(Shop());
    CodeMoveLink sendCallsFormat = new CodeMoveLink(SendCallsFormat(), false, true);

    // When
    BuildUnitDependencies after = dependencies.WithMove(new[] { sendCallsFormat }, DomainOwner);

    // Then
    Assert.Null(after.Loop());
  }

  [Fact]
  public void LinksNeeded_ReturnsAPackageReferenceForEachPairWithCodeButNoSavedLink()
  {
    // Given
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(Shop());
    CodeMoveLink sendCallsFormat = new CodeMoveLink(SendCallsFormat(), false, true);

    // When
    BuildUnitDependencies after = dependencies.WithMove(new[] { sendCallsFormat }, DomainOwner);

    // Then
    Integration needed = Assert.Single(after.LinksNeeded());
    Assert.Equal(SavedReference(PayUnit, DomainUnit) with { IsFromCode = true }, needed);
  }

  [Fact]
  public void LinksUnused_ReturnsSavedPackageReferencesNoCodeUsesAnyMore()
  {
    // Given
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(Shop());
    CodeMoveLink sendCallsFormat = new CodeMoveLink(SendCallsFormat(), false, true);

    // When
    BuildUnitDependencies after = dependencies.WithMove(new[] { sendCallsFormat }, DomainOwner);

    // Then
    Integration unused = Assert.Single(after.LinksUnused());
    Assert.True(unused.IsSameLinkAs(SavedReference(PayUnit, WebUnit)));
  }

  [Fact]
  public void NameOf_IsTheBuildUnitsName()
  {
    // Given
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(Shop());

    // When
    string name = dependencies.NameOf(PayUnit);

    // Then
    Assert.Equal("Pay", name);
  }
}
