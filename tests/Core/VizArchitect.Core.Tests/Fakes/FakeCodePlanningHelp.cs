using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// Planning help for one adapter ID that hands back scripted help, and makes keys as
/// <c>&lt;parent&gt;.&lt;name&gt;</c>, or <c>&lt;KeyPrefix&gt;&lt;name&gt;</c> at the top, so a test can tell its
/// keys from Core's. A member's name is shown with <c>()</c> after it, as a language shows a
/// method, so a test can tell the help's names from the names typed.
/// </summary>
public sealed class FakeCodePlanningHelp : ICodePlanningHelp
{
  public const string KeyPrefix = "help:";

  public ItemId AdapterId { get; set; } = ItemId.Parse("csharp");

  public CodePlanningInfo Help { get; set; } = new CodePlanningInfo(new[]
  {
    new CodeKindHelp(CodeNodeKind.Namespace, new[] { "namespace" }, Array.Empty<CodeDetailField>()),
    new CodeKindHelp(CodeNodeKind.Type, new[] { "class", "interface" }, new[] { new CodeDetailField("modifiers", "Modifiers", false) }),
    new CodeKindHelp(CodeNodeKind.Member, new[] { "method", "property" }, new[] { new CodeDetailField("parameters", "Parameters", true) }),
  });

  public CodeKey KeyFor(CodeKey? parent, CodeNodeKind kind, string kindLabel, string name, IReadOnlyDictionary<string, string> details)
  {
    if (parent is null)
    {
      return CodeKey.Parse(KeyPrefix + name);
    }

    return CodeKey.Parse(parent.Value + "." + name);
  }

  public string NameFor(CodeNodeKind kind, string kindLabel, string name, IReadOnlyDictionary<string, string> details)
  {
    if (kind != CodeNodeKind.Member)
    {
      return name;
    }

    int open = name.IndexOf('(');
    string baseName = open < 0 ? name : name.Substring(0, open);
    return baseName + "()";
  }
}
