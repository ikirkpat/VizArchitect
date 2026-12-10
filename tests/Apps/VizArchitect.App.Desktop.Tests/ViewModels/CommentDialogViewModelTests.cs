using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class CommentDialogViewModelTests
{
  [Theory]
  [InlineData("")]
  [InlineData("   ")]
  public void Ok_BlankText_IsDisabled(string text)
  {
    // Given
    CommentDialogViewModel dialog = new CommentDialogViewModel();

    // When
    dialog.Text = text;

    // Then
    Assert.False(dialog.IsOkEnabled);
  }

  [Fact]
  public void Ok_KeepsTheText()
  {
    // Given
    CommentDialogViewModel dialog = new CommentDialogViewModel();

    // When
    dialog.Text = "Why **this**?";

    // Then
    Assert.True(dialog.IsOkEnabled);
    Assert.Equal("Why **this**?", dialog.Text);
  }
}
