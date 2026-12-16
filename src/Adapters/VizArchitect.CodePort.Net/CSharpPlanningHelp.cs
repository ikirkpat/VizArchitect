using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// What C# offers when planning code that isn't written yet: its kinds of code item with the
/// labels the map shows for them, a member's parameters and return type, and the key a planned
/// item will have once it's written (see <see cref="CodeKeys.For"/>).
/// </summary>
public sealed class CSharpPlanningHelp : ICodePlanningHelp
{
  /// <summary>The detail field holding a method's or indexer's parameters, one per line.</summary>
  public const string ParametersField = "parameters";

  /// <summary>The detail field holding a member's return type.</summary>
  public const string ReturnTypeField = "returnType";

  private const string ParametersLabel = "Parameters";
  private const string ReturnTypeLabel = "Return type";

  private static readonly CodeDetailField[] NoDetails = Array.Empty<CodeDetailField>();

  private static readonly CodeDetailField[] MemberDetails =
  {
    new CodeDetailField(ParametersField, ParametersLabel, true, IsSignature: true),
    new CodeDetailField(ReturnTypeField, ReturnTypeLabel, false, IsSignature: true),
  };

  private static readonly string[] TypeLabels =
  {
    CSharpKindLabels.Class,
    CSharpKindLabels.AbstractClass,
    CSharpKindLabels.StaticClass,
    CSharpKindLabels.Interface,
    CSharpKindLabels.Record,
    CSharpKindLabels.Struct,
    CSharpKindLabels.RecordStruct,
    CSharpKindLabels.Enum,
    CSharpKindLabels.Delegate,
  };

  private static readonly string[] MemberLabels =
  {
    CSharpKindLabels.Method,
    CSharpKindLabels.Constructor,
    CSharpKindLabels.Property,
    CSharpKindLabels.Field,
    CSharpKindLabels.Constant,
    CSharpKindLabels.Event,
    CSharpKindLabels.Indexer,
    CSharpKindLabels.Operator,
    CSharpKindLabels.EnumValue,
  };

  /// <inheritdoc />
  public ItemId AdapterId { get; } = CSharpCodeAdapter.AdapterId;

  /// <inheritdoc />
  public CodePlanningInfo Help { get; } = new CodePlanningInfo(new[]
  {
    new CodeKindHelp(CodeNodeKind.Namespace, new[] { CSharpKindLabels.Namespace }, NoDetails),
    new CodeKindHelp(CodeNodeKind.Folder, new[] { CSharpKindLabels.Folder }, NoDetails),
    new CodeKindHelp(CodeNodeKind.File, new[] { CSharpKindLabels.File }, NoDetails),
    new CodeKindHelp(CodeNodeKind.Type, TypeLabels, NoDetails),
    new CodeKindHelp(CodeNodeKind.Member, MemberLabels, MemberDetails),
  });

  /// <inheritdoc />
  public CodeKey KeyFor(
    CodeKey? parent,
    CodeNodeKind kind,
    string kindLabel,
    string name,
    IReadOnlyDictionary<string, string> details,
    IReadOnlyCollection<CodeKey> knownTypes)
  {
    IReadOnlyList<PlannedParameter> parameters = ParametersOf(details);
    string? returnType = details.GetValueOrDefault(ReturnTypeField);
    KnownTypeNames typeNames = new KnownTypeNames(knownTypes);
    return CodeKeys.For(parent, kind, kindLabel, name, parameters, returnType, typeNames);
  }

  /// <inheritdoc />
  public string NameFor(CodeNodeKind kind, string kindLabel, string name, IReadOnlyDictionary<string, string> details)
  {
    if (kind != CodeNodeKind.Member)
    {
      return name.Trim();
    }

    IReadOnlyList<PlannedParameter> parameters = ParametersOf(details);
    string? returnType = details.GetValueOrDefault(ReturnTypeField);
    return PlannedNames.Of(kindLabel, name, parameters, returnType);
  }

  private static IReadOnlyList<PlannedParameter> ParametersOf(IReadOnlyDictionary<string, string> details)
  {
    string parameterText = details.GetValueOrDefault(ParametersField, string.Empty);
    return PlannedParameter.ListOf(parameterText);
  }
}
