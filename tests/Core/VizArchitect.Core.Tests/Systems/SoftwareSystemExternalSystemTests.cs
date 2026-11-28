using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemExternalSystemTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId PaymentsId = ItemId.Parse("payments");
  private static readonly ItemId EmailId = ItemId.Parse("email");

  [Fact]
  public void Restore_WithExternalSystems_HoldsThemInOrder()
  {
    // Given
    ExternalSystem payments = new ExternalSystem(PaymentsId, "Payments", "Takes card payments", ShopId);
    ExternalSystem email = new ExternalSystem(EmailId, "Email", null, ShopId);

    // When
    SoftwareSystem system = SoftwareSystem.Restore(
      ShopId,
      "Shop",
      null,
      null,
      null,
      Array.Empty<Component>(),
      null,
      new[] { payments, email });

    // Then
    Assert.Equal(new[] { PaymentsId, EmailId }, system.ExternalSystems.Select(external => external.Id));
    ExternalSystem first = system.ExternalSystems[0];
    Assert.Equal("Payments", first.Name);
    Assert.Equal("Takes card payments", first.Description);
    Assert.Equal(ShopId, first.SystemId);
  }

  [Fact]
  public void Restore_WithTwoExternalSystemsSharingAnId_Throws()
  {
    // Given
    ExternalSystem payments = new ExternalSystem(PaymentsId, "Payments", null, ShopId);
    ExternalSystem samePayments = new ExternalSystem(PaymentsId, "Card payments", null, ShopId);
    ExternalSystem[] externalSystems = new[] { payments, samePayments };

    // When / Then
    Assert.Throws<DomainRuleException>(() => SoftwareSystem.Restore(
      ShopId,
      "Shop",
      null,
      null,
      null,
      Array.Empty<Component>(),
      null,
      externalSystems));
  }

  [Fact]
  public void AddExternalSystem_AddsIt()
  {
    // Given
    SoftwareSystem system = NewShop();

    // When
    system.AddExternalSystem(PaymentsId, "Payments", "Takes card payments");

    // Then
    ExternalSystem added = Assert.Single(system.ExternalSystems);
    Assert.Equal(PaymentsId, added.Id);
    Assert.Equal("Payments", added.Name);
    Assert.Equal("Takes card payments", added.Description);
    Assert.Equal(ShopId, added.SystemId);
  }

  [Fact]
  public void AddExternalSystem_WithABlankName_Throws()
  {
    // Given
    SoftwareSystem system = NewShop();

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddExternalSystem(PaymentsId, " ", null));
  }

  [Fact]
  public void AddExternalSystem_WithAnotherExternalSystemsId_Throws()
  {
    // Given
    SoftwareSystem system = NewShop();
    system.AddExternalSystem(PaymentsId, "Payments", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddExternalSystem(PaymentsId, "Card payments", null));
  }

  [Fact]
  public void AddExternalSystem_WithAnotherExternalSystemsNameInOtherCapitals_Throws()
  {
    // Given
    SoftwareSystem system = NewShop();
    system.AddExternalSystem(PaymentsId, "Payments", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddExternalSystem(EmailId, "PAYMENTS", null));
  }

  [Fact]
  public void AddExternalSystem_WithTheOpenSystemsId_Throws()
  {
    // Given
    SoftwareSystem system = NewShop();

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddExternalSystem(ShopId, "Another shop", null));
  }

  [Fact]
  public void AddExternalSystem_WithTheOpenSystemsName_Throws()
  {
    // Given
    SoftwareSystem system = NewShop();

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddExternalSystem(PaymentsId, "shop", null));
  }

  [Fact]
  public void EditExternalSystem_ChangesIt()
  {
    // Given
    SoftwareSystem system = NewShop();
    system.AddExternalSystem(PaymentsId, "Payments", null);

    // When
    system.EditExternalSystem(PaymentsId, PaymentsId, "Card payments", "Takes cards");

    // Then
    ExternalSystem edited = Assert.Single(system.ExternalSystems);
    Assert.Equal("Card payments", edited.Name);
    Assert.Equal("Takes cards", edited.Description);
    Assert.Equal(ShopId, edited.SystemId);
  }

  [Fact]
  public void EditExternalSystem_WithAnotherExternalSystemsName_Throws()
  {
    // Given
    SoftwareSystem system = NewShop();
    system.AddExternalSystem(PaymentsId, "Payments", null);
    system.AddExternalSystem(EmailId, "Email", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.EditExternalSystem(EmailId, EmailId, "payments", null));
  }

  [Fact]
  public void EditExternalSystem_WithTheOpenSystemsId_Throws()
  {
    // Given
    SoftwareSystem system = NewShop();
    system.AddExternalSystem(PaymentsId, "Payments", null);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.EditExternalSystem(PaymentsId, ShopId, "Payments", null));
  }

  [Fact]
  public void EditExternalSystem_Unknown_Throws()
  {
    // Given
    SoftwareSystem system = NewShop();

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.EditExternalSystem(PaymentsId, PaymentsId, "Payments", null));
  }

  [Fact]
  public void EditExternalSystem_WithANewId_RePointsItsLinksBothWays()
  {
    // Given
    SoftwareSystem system = NewShop();
    system.AddExternalSystem(PaymentsId, "Payments", null);
    system.AddIntegration(CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(PaymentsId)));
    system.AddIntegration(CallsOutTo(LinkEnd.ForExternalSystem(PaymentsId), LinkEnd.ForSystem(ShopId)));
    ItemId cardsId = ItemId.Parse("cards");

    // When
    system.EditExternalSystem(PaymentsId, cardsId, "Payments", null);

    // Then
    Assert.Equal(cardsId, Assert.Single(system.ExternalSystems).Id);
    Assert.Equal(LinkEnd.ForExternalSystem(cardsId), system.Integrations[0].Target);
    Assert.Equal(LinkEnd.ForExternalSystem(cardsId), system.Integrations[1].Source);
  }

  [Fact]
  public void RemoveExternalSystem_RemovesItAndItsLinksBothWays()
  {
    // Given
    SoftwareSystem system = NewShop();
    system.AddExternalSystem(PaymentsId, "Payments", null);
    system.AddExternalSystem(EmailId, "Email", null);
    system.AddIntegration(CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(PaymentsId)));
    system.AddIntegration(CallsOutTo(LinkEnd.ForExternalSystem(PaymentsId), LinkEnd.ForSystem(ShopId)));
    Integration kept = CallsOutTo(LinkEnd.ForSystem(ShopId), LinkEnd.ForExternalSystem(EmailId));
    system.AddIntegration(kept);

    // When
    system.RemoveExternalSystem(PaymentsId);

    // Then
    Assert.Equal(EmailId, Assert.Single(system.ExternalSystems).Id);
    Assert.Equal(kept, Assert.Single(system.Integrations));
  }

  [Fact]
  public void RemoveExternalSystem_Unknown_Throws()
  {
    // Given
    SoftwareSystem system = NewShop();

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.RemoveExternalSystem(PaymentsId));
  }

  private static Integration CallsOutTo(LinkEnd source, LinkEnd target)
  {
    return new Integration(
      source,
      IntegrationCatalog.SystemDependencyId,
      target,
      IntegrationCatalog.SystemDependencyTargetId,
      IntegrationCatalog.CallsOutToId);
  }

  private static SoftwareSystem NewShop() => new SoftwareSystem(ShopId, "Shop", null);
}
