using GroveGames.Database.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GroveGames.Database.Generator;

internal static class MigrationParser
{
    private const string MigrationInterface = "GroveGames.Database.IMigration<T>";

    public static bool IsCandidate(SyntaxNode node)
    {
        return node is TypeDeclarationSyntax { BaseList: not null } and (ClassDeclarationSyntax or StructDeclarationSyntax or RecordDeclarationSyntax);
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

        if (migration == null || type.IsAbstract)
        {
            return null;
        }

        var target = migration.TypeArguments[0];
        var constructor = GetConstructor(type);
        var services = new string[constructor?.Parameters.Length ?? 0];

        for (var i = 0; i < services.Length; i++)
        {
            services[i] = constructor!.Parameters[i].Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }

        return new MigrationModel(
            type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            type.ToDisplayString(),
            target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            target.ToDisplayString(),
            GetFromVersion(context, cancellationToken),
            !type.IsGenericType && IsAccessible(type) && constructor != null,
            new EquatableArray<string>(services),
            target.TypeKind == TypeKind.TypeParameter || SymbolEqualityComparer.Default.Equals(target.ContainingAssembly, context.SemanticModel.Compilation.Assembly),
            LocationInfo.From(type.Locations.FirstOrDefault()));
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

    private static IMethodSymbol? GetConstructor(INamedTypeSymbol type)
    {
        IMethodSymbol? declared = null;
        IMethodSymbol? implicitlyDeclared = null;
        var declaredCount = 0;

        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal))
            {
                continue;
            }

            if (constructor.IsImplicitlyDeclared)
            {
                implicitlyDeclared = constructor;
                continue;
            }

            declared = constructor;
            declaredCount++;
        }

        if (declaredCount == 0)
        {
            return implicitlyDeclared;
        }

        if (declaredCount > 1)
        {
            return null;
        }

        foreach (var parameter in declared!.Parameters)
        {
            if (parameter.RefKind != RefKind.None)
            {
                return null;
            }
        }

        return declared;
    }
}
