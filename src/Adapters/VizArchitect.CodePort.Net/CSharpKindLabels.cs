using Microsoft.CodeAnalysis;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// The «kind» labels the map shows above C# nodes' names.
/// </summary>
public static class CSharpKindLabels
{
  /// <summary>A namespace.</summary>
  public const string Namespace = "«namespace»";

  /// <summary>A folder of code files.</summary>
  public const string Folder = "«folder»";

  /// <summary>A code file.</summary>
  public const string File = "«file»";

  /// <summary>A class.</summary>
  public const string Class = "«class»";

  /// <summary>An abstract class.</summary>
  public const string AbstractClass = "«abstract class»";

  /// <summary>A static class.</summary>
  public const string StaticClass = "«static class»";

  /// <summary>A struct.</summary>
  public const string Struct = "«struct»";

  /// <summary>An interface.</summary>
  public const string Interface = "«interface»";

  /// <summary>A record class.</summary>
  public const string Record = "«record»";

  /// <summary>A record struct.</summary>
  public const string RecordStruct = "«record struct»";

  /// <summary>An enum.</summary>
  public const string Enum = "«enum»";

  /// <summary>A delegate.</summary>
  public const string Delegate = "«delegate»";

  /// <summary>A method.</summary>
  public const string Method = "«method»";

  /// <summary>A constructor.</summary>
  public const string Constructor = "«constructor»";

  /// <summary>An operator or conversion.</summary>
  public const string Operator = "«operator»";

  /// <summary>A property.</summary>
  public const string Property = "«property»";

  /// <summary>An indexer.</summary>
  public const string Indexer = "«indexer»";

  /// <summary>A field.</summary>
  public const string Field = "«field»";

  /// <summary>A constant.</summary>
  public const string Constant = "«constant»";

  /// <summary>A value of an enum.</summary>
  public const string EnumValue = "«enum value»";

  /// <summary>An event.</summary>
  public const string Event = "«event»";

  /// <summary>
  /// The label for a type.
  /// </summary>
  public static string Of(INamedTypeSymbol type)
  {
    switch (type.TypeKind)
    {
      case TypeKind.Interface:
        return Interface;
      case TypeKind.Enum:
        return Enum;
      case TypeKind.Delegate:
        return Delegate;
      case TypeKind.Struct:
        return type.IsRecord ? RecordStruct : Struct;
      default:
        return ClassLabelOf(type);
    }
  }

  /// <summary>
  /// The label for a member.
  /// </summary>
  public static string Of(ISymbol member)
  {
    switch (member)
    {
      case IMethodSymbol method:
        return MethodLabelOf(method);
      case IPropertySymbol property:
        return property.IsIndexer ? Indexer : Property;
      case IFieldSymbol field:
        return FieldLabelOf(field);
      case IEventSymbol:
        return Event;
      default:
        return Method;
    }
  }

  private static string ClassLabelOf(INamedTypeSymbol type)
  {
    if (type.IsRecord)
    {
      return Record;
    }

    if (type.IsStatic)
    {
      return StaticClass;
    }

    if (type.IsAbstract)
    {
      return AbstractClass;
    }

    return Class;
  }

  private static string MethodLabelOf(IMethodSymbol method)
  {
    switch (method.MethodKind)
    {
      case MethodKind.Constructor:
      case MethodKind.StaticConstructor:
        return Constructor;
      case MethodKind.UserDefinedOperator:
      case MethodKind.Conversion:
        return Operator;
      default:
        return Method;
    }
  }

  private static string FieldLabelOf(IFieldSymbol field)
  {
    if (field.ContainingType.TypeKind == TypeKind.Enum)
    {
      return EnumValue;
    }

    return field.IsConst ? Constant : Field;
  }
}
