using System.Security.Cryptography;
using System.Text;
using VizArchitect.Core.Storage;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Storage;

public class FlowFileNamesTests
{
  [Fact]
  public void NameOf_AMethodKey_IsTypeDotMemberDashTwelveHexDotJson()
  {
    // Given
    string key = "M:Orders.Service.Place(System.String,System.Int32)";
    byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
    string expectedHash = Convert.ToHexStringLower(hash).Substring(0, 12);

    // When
    string name = FlowFileNames.NameOf(CodeKey.Parse(key));

    // Then
    Assert.Equal("Service.Place-" + expectedHash + ".json", name);
  }

  [Fact]
  public void NameOf_OverloadsOfOneMember_GiveDifferentNames()
  {
    // Given
    CodeKey withText = CodeKey.Parse("M:Orders.Service.Place(System.String)");
    CodeKey withNumber = CodeKey.Parse("M:Orders.Service.Place(System.Int32)");

    // When
    string textName = FlowFileNames.NameOf(withText);
    string numberName = FlowFileNames.NameOf(withNumber);

    // Then
    Assert.StartsWith("Service.Place-", textName);
    Assert.StartsWith("Service.Place-", numberName);
    Assert.NotEqual(textName, numberName);
  }

  [Fact]
  public void NameOf_UnsafeCharacters_BecomeUnderscores()
  {
    // Given
    CodeKey key = CodeKey.Parse("M:Orders.Box`1.op#Implicit~Box{T}[]@");

    // When
    string name = FlowFileNames.NameOf(key);

    // Then
    string readablePart = name.Substring(0, name.LastIndexOf('-'));
    Assert.Matches("^[A-Za-z0-9._-]+$", readablePart);
    Assert.Equal("Box_1.op_Implicit_Box_T____", readablePart);
  }

  [Fact]
  public void NameOf_AVeryLongKey_KeepsTheNameUnder80Characters()
  {
    // Given
    CodeKey key = CodeKey.Parse("M:Orders.Service." + new string('A', 900) + "(System.String)");

    // When
    string name = FlowFileNames.NameOf(key);

    // Then
    string readablePart = name.Substring(0, name.LastIndexOf('-'));
    Assert.True(name.Length <= 78, $"The name is {name.Length} characters long.");
    Assert.Equal(60, readablePart.Length);
  }

  [Fact]
  public void NameOf_KeysDifferingOnlyInCase_GiveDifferentNames()
  {
    // Given
    CodeKey upper = CodeKey.Parse("M:Orders.Service.Place");
    CodeKey lower = CodeKey.Parse("M:Orders.Service.place");

    // When
    string upperName = FlowFileNames.NameOf(upper);
    string lowerName = FlowFileNames.NameOf(lower);

    // Then
    Assert.False(string.Equals(upperName, lowerName, StringComparison.OrdinalIgnoreCase));
  }
}
