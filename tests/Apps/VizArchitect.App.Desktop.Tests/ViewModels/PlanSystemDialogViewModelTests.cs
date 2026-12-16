using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanSystemDialogViewModelTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");

  [Fact]
  public void SystemFound_OffersItAndChooseAnother()
  {
    // Given
    PlanFileDto planFile = new PlanFileDto("/systems/shop/shop.vas", PlanId, "Add payments", true);
    PlanSystemDialogViewModel dialog = new PlanSystemDialogViewModel(planFile, null, new ScriptedDialogService());
    bool[] offered = { dialog.UsePlansSystemCommand.CanExecute(null), dialog.ChooseAnotherCommand.CanExecute(null) };

    // When
    dialog.UsePlansSystemCommand.Execute(null);

    // Then
    Assert.Equal(new[] { true, true }, offered);
    Assert.Equal(
      ("Add payments", "/systems/shop/shop.vas", true, "/systems/shop/shop.vas"),
      (dialog.PlanTitle, dialog.SystemFilePath, dialog.IsSystemFileFound, dialog.Chosen));
  }

  [Fact]
  public void WithASystemOpen_OffersUseTheOpenSystem()
  {
    // Given
    PlanFileDto planFile = new PlanFileDto("/systems/billing/billing.vas", PlanId, "Add payments", true);

    // When
    PlanSystemDialogViewModel dialog = new PlanSystemDialogViewModel(planFile, "Shop", new ScriptedDialogService());

    // Then
    Assert.True(dialog.HasOpenSystem);
    Assert.Equal("Shop", dialog.OpenSystemName);
    Assert.True(dialog.UseOpenSystemCommand.CanExecute(null));
  }

  [Fact]
  public void UseOpenSystem_ChoosesIt()
  {
    // Given
    PlanFileDto planFile = new PlanFileDto("/systems/billing/billing.vas", PlanId, "Add payments", true);
    PlanSystemDialogViewModel dialog = new PlanSystemDialogViewModel(planFile, "Shop", new ScriptedDialogService());

    // When
    dialog.UseOpenSystemCommand.Execute(null);

    // Then
    Assert.True(dialog.IsOpenSystemChosen);
    Assert.Null(dialog.Chosen);
  }

  [Fact]
  public void WithNoSystemOpen_DoesNotOfferTheOpenSystem()
  {
    // Given
    PlanFileDto planFile = new PlanFileDto("/systems/billing/billing.vas", PlanId, "Add payments", true);

    // When
    PlanSystemDialogViewModel dialog = new PlanSystemDialogViewModel(planFile, null, new ScriptedDialogService());

    // Then
    Assert.False(dialog.HasOpenSystem);
    Assert.False(dialog.UseOpenSystemCommand.CanExecute(null));
  }

  [Fact]
  public async Task SystemMissing_OffersOnlyChooseAnother()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen("/systems/shop-copy/shop.vas");
    PlanFileDto planFile = new PlanFileDto("/gone/shop.vas", PlanId, "Add payments", false);
    PlanSystemDialogViewModel dialog = new PlanSystemDialogViewModel(planFile, null, dialogs);
    bool[] offered = { dialog.UsePlansSystemCommand.CanExecute(null), dialog.ChooseAnotherCommand.CanExecute(null) };

    // When
    await dialog.ChooseAnotherCommand.ExecuteAsync(null);

    // Then
    Assert.Equal(new[] { false, true }, offered);
    Assert.Equal("/systems/shop-copy/shop.vas", dialog.Chosen);
  }

  [Fact]
  public async Task ChooseAnother_BackedOut_StaysOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(null);
    PlanFileDto planFile = new PlanFileDto("/systems/shop/shop.vas", PlanId, "Add payments", true);
    PlanSystemDialogViewModel dialog = new PlanSystemDialogViewModel(planFile, null, dialogs);

    // When
    await dialog.ChooseAnotherCommand.ExecuteAsync(null);

    // Then
    Assert.Null(dialog.Chosen);
  }
}
