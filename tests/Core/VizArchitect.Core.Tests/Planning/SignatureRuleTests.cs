using VizArchitect.CodePort;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using static VizArchitect.Core.Tests.Planning.OverlayMergeTests;

namespace VizArchitect.Core.Tests.Planning;

public class SignatureRuleTests
{
  private static readonly SoftwareSystem Shop = FollowPlans.Shop();
  private static readonly SignatureRule WithHelp = SignatureRule.For(new PlanningHelpFinder(new ICodePlanningHelp[] { new FakeCodePlanningHelp() }));

  [Fact]
  public void IsSignatureChange_NameChanged_IsTrue()
  {
    // Given
    PlanEntry renamed = LoadChanged(PlanFields.Name, "Fetch()");

    // When
    bool isSignatureChange = WithHelp.IsSignatureChange(FollowPlans.LoadPlace, renamed, Shop);

    // Then
    Assert.True(isSignatureChange);
  }

  [Theory]
  [InlineData(PlanFields.Id, "M:Shop.Store.Fetch")]
  [InlineData(PlanFields.KindLabel, "«property»")]
  public void IsSignatureChange_IdOrKindLabelChanged_IsTrue(string field, string value)
  {
    // Given
    PlanEntry changed = LoadChanged(field, value);

    // When
    bool isSignatureChange = WithHelp.IsSignatureChange(FollowPlans.LoadPlace, changed, Shop);

    // Then
    Assert.True(isSignatureChange);
  }

  [Fact]
  public void IsSignatureChange_DetailTheHelpMarksAsSignature_IsTrue()
  {
    // Given
    PlanEntry changed = LoadChanged(PlanFields.DetailPrefix + FakeCodePlanningHelp.ParametersField, "int id");

    // When
    bool isSignatureChange = WithHelp.IsSignatureChange(FollowPlans.LoadPlace, changed, Shop);

    // Then
    Assert.True(isSignatureChange);
  }

  [Fact]
  public void IsSignatureChange_DetailTheHelpDoesNotMark_IsFalse()
  {
    // Given
    PlanEntry changed = LoadChanged(PlanFields.DetailPrefix + FakeCodePlanningHelp.AttributesField, "[Obsolete]");

    // When
    bool isSignatureChange = WithHelp.IsSignatureChange(FollowPlans.LoadPlace, changed, Shop);

    // Then
    Assert.False(isSignatureChange);
  }

  [Theory]
  [InlineData(PlanFields.Description)]
  [InlineData(PlanFields.Parent)]
  [InlineData(PlanFields.OwnerBuildUnitId)]
  public void IsSignatureChange_DescriptionOrMoveOnly_IsFalse(string field)
  {
    // Given
    PlanEntry changed = LoadChanged(field, "web");

    // When
    bool isSignatureChange = WithHelp.IsSignatureChange(FollowPlans.LoadPlace, changed, Shop);

    // Then
    Assert.False(isSignatureChange);
  }

  [Fact]
  public void IsSignatureChange_DetailOfAPackagesMember_IsFalse()
  {
    // Given
    PlanEntry parameters = PlanEntry.For(FollowPlans.ReadPlace, PlanEntryChange.Changed, Fields((PlanFields.DetailPrefix + FakeCodePlanningHelp.ParametersField, "int id")));
    PlanEntry renamed = PlanEntry.For(FollowPlans.ReadPlace, PlanEntryChange.Changed, Fields((PlanFields.Name, "ReadAll()")));

    // When
    bool isParametersSignature = WithHelp.IsSignatureChange(FollowPlans.ReadPlace, parameters, Shop);
    bool isNameSignature = WithHelp.IsSignatureChange(FollowPlans.ReadPlace, renamed, Shop);

    // Then
    Assert.False(isParametersSignature);
    Assert.True(isNameSignature);
  }

  [Fact]
  public void NamesOnly_DetailChanged_IsFalse()
  {
    // Given
    PlanEntry parameters = LoadChanged(PlanFields.DetailPrefix + FakeCodePlanningHelp.ParametersField, "int id");
    PlanEntry kindLabel = LoadChanged(PlanFields.KindLabel, "«property»");

    // When
    bool isParametersSignature = SignatureRule.NamesOnly.IsSignatureChange(FollowPlans.LoadPlace, parameters, Shop);
    bool isKindLabelSignature = SignatureRule.NamesOnly.IsSignatureChange(FollowPlans.LoadPlace, kindLabel, Shop);

    // Then
    Assert.False(isParametersSignature);
    Assert.True(isKindLabelSignature);
  }

  private static PlanEntry LoadChanged(string field, string value)
  {
    return PlanEntry.For(FollowPlans.LoadPlace, PlanEntryChange.Changed, Fields((field, value)));
  }
}
