using System.Security.Cryptography;
using System.Text;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Names the file that holds one member's method flow. A member key can be hundreds of characters
/// long and hold characters some file systems refuse, so the name is a short readable part (the
/// key's last two dotted parts, such as <c>Service.Place</c>) and a hash of the whole key, which
/// tells overloads apart and keeps the name the same for as long as the key is.
/// </summary>
public static class FlowFileNames
{
  private const int ReadablePartLength = 60;
  private const int HashLength = 12;
  private const int ReadablePartCount = 2;
  private const int KindPrefixLength = 2;
  private const char KindSeparator = ':';
  private const char PartSeparator = '.';
  private const char ParameterListStart = '(';
  private const char HashSeparator = '-';
  private const char Replacement = '_';

  /// <summary>
  /// The file name for <paramref name="memberKey"/>'s flow, such as
  /// <c>Service.Place-9c1f0a7e42b3.json</c>: at most 78 characters, using only letters, digits,
  /// <c>.</c>, <c>_</c> and <c>-</c>.
  /// </summary>
  public static string NameOf(CodeKey memberKey)
  {
    string readablePart = ReadablePartOf(memberKey.Value);
    string hash = HashOf(memberKey.Value);
    return readablePart + HashSeparator + hash + JsonSystemFolderStore.ItemFileExtension;
  }

  private static string ReadablePartOf(string key)
  {
    string name = WithoutKindPrefix(key);
    int parameterListStart = name.IndexOf(ParameterListStart);
    if (parameterListStart >= 0)
    {
      name = name.Substring(0, parameterListStart);
    }

    string[] parts = name.Split(PartSeparator);
    string lastParts = string.Join(PartSeparator, parts.TakeLast(ReadablePartCount));
    string safe = SafeCharactersOf(lastParts);
    if (safe.Length <= ReadablePartLength)
    {
      return safe;
    }

    return safe.Substring(0, ReadablePartLength);
  }

  // A key such as "M:Orders.Service.Place" starts with its kind and a colon.
  private static string WithoutKindPrefix(string key)
  {
    bool hasKindPrefix = key.Length > KindPrefixLength && key[KindPrefixLength - 1] == KindSeparator;
    if (!hasKindPrefix)
    {
      return key;
    }

    return key.Substring(KindPrefixLength);
  }

  private static string SafeCharactersOf(string text)
  {
    StringBuilder safe = new StringBuilder(text.Length);
    foreach (char character in text)
    {
      if (IsSafe(character))
      {
        safe.Append(character);
      }
      else
      {
        safe.Append(Replacement);
      }
    }

    return safe.ToString();
  }

  private static bool IsSafe(char character)
  {
    bool isAsciiLetterOrDigit = char.IsAsciiLetterOrDigit(character);
    return isAsciiLetterOrDigit || character == PartSeparator || character == Replacement || character == HashSeparator;
  }

  private static string HashOf(string key)
  {
    byte[] keyBytes = Encoding.UTF8.GetBytes(key);
    byte[] hash = SHA256.HashData(keyBytes);
    return Convert.ToHexStringLower(hash).Substring(0, HashLength);
  }
}
