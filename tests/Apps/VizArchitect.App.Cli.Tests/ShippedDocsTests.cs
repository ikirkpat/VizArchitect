using VizArchitect.App.Cli.Running;

namespace VizArchitect.App.Cli.Tests;

public class ShippedDocsTests
{
  private const string DescriptionHeading = ".SH DESCRIPTION";
  private const string ParagraphBreak = ".PP";

  [Fact]
  public void ManPage_TellsAgentsAboutJsonNearTheTop()
  {
    // Given
    string pagePath = Path.Combine(CliRun.ShippedDocsFolder, ManPage.FileName);
    string page = File.ReadAllText(pagePath);

    // When
    int descriptionStart = page.IndexOf(DescriptionHeading, StringComparison.Ordinal);
    int firstParagraphEnd = page.IndexOf(ParagraphBreak, descriptionStart, StringComparison.Ordinal);
    string firstParagraph = page.Substring(descriptionStart, firstParagraphEnd - descriptionStart);

    // Then
    Assert.Contains(@"vizarchitect man \-\-json", firstParagraph);
  }

  [Theory]
  [InlineData("README.md")]
  [InlineData("commands.md")]
  [InlineData("answers-and-failures.md")]
  [InlineData("guides/create-a-system.md")]
  [InlineData("guides/look-around-the-map.md")]
  [InlineData("guides/change-the-system.md")]
  [InlineData("guides/comments.md")]
  [InlineData("guides/read-code.md")]
  [InlineData("guides/edit-lock.md")]
  [InlineData("guides/plans.md")]
  public void Docs_IncludeTheReferenceDocsAndGuides(string docPath)
  {
    // Given
    string fullPath = Path.Combine(CliRun.ShippedDocsFolder, docPath);

    // When
    bool isShipped = File.Exists(fullPath);

    // Then
    Assert.True(isShipped, $"{docPath} isn't in the docs folder beside the app.");
  }
}
