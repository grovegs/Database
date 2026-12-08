using GroveGames.Database.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GroveGames.Database.Generator;

internal static class MigrationParser
{
    private const string MigrationInterface = "GroveGames.Database.IMigration<T>";

    public static bool IsCandidate(SyntaxNode node)
    {
        if (node is not (ClassDeclarationSyntax or StructDeclarationSyntax or RecordDeclarationSyntax) || ((TypeDeclarationSyntax)node).BaseList is not { } baseList)
        {
            return false;
        }

        foreach (var baseType in baseList.Types)
        {
            if (RightmostName(baseType.Type).IndexOf("Migration", StringComparison.Ordinal) >= 0 || IsGeneric(baseType.Type))
            {
                return true;
            }
        }

        return false;
    }

    public static MigrationModel? Parse(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is not INamedTypeSymbol type)
        {
            return null;
        }

        INamedTypeSymbol? migration = null;

        foreach (var candidate in type.AllInterfaces)
        {
            if (candidate.OriginalDefinition.ToDisplayString() == MigrationInterface)
            {
                migration = candidate;
                break;
            }
        }

        if (migration == null)
        {
            return null;
        }

        var target = migration.TypeArguments[0];

        return new MigrationModel(
            type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            type.ToDisplayString(),
            target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            target.ToDisplayString(),
            GetFromVersion(context, cancellationToken),
            !type.IsAbstract && !type.IsGenericType && IsAccessible(type) && HasParameterlessConstructor(type),
            target.TypeKind == TypeKind.TypeParameter || SymbolEqualityComparer.Default.Equals(target.ContainingAssembly, context.SemanticModel.Compilation.Assembly),
            LocationInfo.From(type.Locations.FirstOrDefault()));
    }

    private static bool IsGeneric(TypeSyntax type)
    {
        return type is GenericNameSyntax || (type is QualifiedNameSyntax { Right: GenericNameSyntax }) || (type is AliasQualifiedNameSyntax { Name: GenericNameSyntax });
    }

    private static string RightmostName(TypeSyntax type)
    {
        return type switch
        {
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            _ => string.Empty
        };
    }

    private static int? GetFromVersion(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        foreach (var member in ((TypeDeclarationSyntax)context.Node).Members)
        {
            if (member is not PropertyDeclarationSyntax { Identifier.Text: "FromVersion" } property)
            {
                continue;
            }

            var expression = property.ExpressionBody?.Expression ?? property.Initializer?.Value;

            if (expression == null && property.AccessorList != null)
            {
                foreach (var accessor in property.AccessorList.Accessors)
                {
                    if (accessor.Keyword.Text == "get")
                    {
                        expression = accessor.ExpressionBody?.Expression ?? (accessor.Body is { Statements.Count: 1 } body && body.Statements[0] is ReturnStatementSyntax returnStatement ? returnStatement.Expression : null);
                    }
                }
            }

            if (expression != null && context.SemanticModel.GetConstantValue(expression, cancellationToken) is { HasValue: true, Value: int version })
            {
                return version;
            }

            return null;
        }

        return null;
    }

    private static bool IsAccessible(INamedTypeSymbol type)
    {
        for (var current = type; current != null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasParameterlessConstructor(INamedTypeSymbol type)
    {
        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor.Parameters.Length == 0 && constructor.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal)
            {
                return true;
            }
        }

        return false;
    }
}
