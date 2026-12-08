using System.Collections.Immutable;
using GroveGames.Database.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GroveGames.Database.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class MigrationGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var migrations = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => MigrationParser.IsCandidate(node),
                static (context, cancellationToken) => MigrationParser.Parse(context, cancellationToken))
            .Where(static model => model != null);

        var registration = migrations.Collect()
            .Combine(context.CompilationProvider.Select(static (compilation, _) => CreateTarget(compilation)))
            .Combine(HasAny(context, "GroveGames.Serialization.SchemaAttribute"))
            .Combine(HasAny(context, "GroveGames.Serialization.FormatterAttribute"));

        context.RegisterSourceOutput(registration, static (context, data) => Register(context, data.Left.Left.Left!, data.Left.Left.Right, data.Left.Right || data.Right));
    }

    private static IncrementalValueProvider<bool> HasAny(IncrementalGeneratorInitializationContext context, string attribute)
    {
        return context.SyntaxProvider.ForAttributeWithMetadataName(
                attribute,
                static (node, _) => node is TypeDeclarationSyntax,
                static (_, _) => true)
            .Collect()
            .Select(static (found, _) => found.Length > 0);
    }

    private static TargetModel CreateTarget(Compilation compilation)
    {
        var alwaysLinkAssembly = compilation.GetTypeByMetadataName("UnityEngine.Scripting.AlwaysLinkAssemblyAttribute");
        var isAlwaysLinked = false;

        if (alwaysLinkAssembly != null)
        {
            foreach (var attribute in compilation.Assembly.GetAttributes())
            {
                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, alwaysLinkAssembly))
                {
                    isAlwaysLinked = true;
                    break;
                }
            }
        }

        return new TargetModel(
            compilation.AssemblyName ?? "Assembly",
            compilation.GetTypeByMetadataName("UnityEngine.RuntimeInitializeOnLoadMethodAttribute") != null,
            compilation.GetTypeByMetadataName("UnityEditor.InitializeOnLoadMethodAttribute") != null,
            compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.ModuleInitializerAttribute") != null,
            alwaysLinkAssembly != null && !isAlwaysLinked,
            compilation.GetTypeByMetadataName("UnityEngine.Scripting.PreserveAttribute") != null);
    }

    private static void Register(SourceProductionContext context, ImmutableArray<MigrationModel> migrations, TargetModel target, bool hasFormatterRegistration)
    {
        var byTarget = new SortedDictionary<string, List<MigrationModel>>(StringComparer.Ordinal);
        var seen = new HashSet<string>();

        foreach (var migration in migrations)
        {
            if (!seen.Add(migration.FullName))
            {
                continue;
            }

            if (!byTarget.TryGetValue(migration.TargetFullName, out var sequence))
            {
                sequence = [];
                byTarget.Add(migration.TargetFullName, sequence);
            }

            sequence.Add(migration);
        }

        var sequences = new List<List<MigrationModel>>();

        foreach (var sequence in byTarget.Values)
        {
            if (IsValid(context, sequence))
            {
                sequences.Add(sequence);
            }
        }

        if (sequences.Count > 0)
        {
            context.AddSource("MigrationRegistration.g.cs", MigrationRegistrationEmitter.Emit(target, hasFormatterRegistration, sequences));
        }
    }

    private static bool IsValid(SourceProductionContext context, List<MigrationModel> sequence)
    {
        var isValid = true;

        foreach (var migration in sequence)
        {
            if (!migration.CanBeCreated)
            {
                context.ReportDiagnostic(Diagnostic.Create(MigrationDiagnostics.InvalidMigration, migration.Location?.ToLocation(), migration.Name));
                isValid = false;
            }

            if (!migration.IsTargetInAssembly)
            {
                context.ReportDiagnostic(Diagnostic.Create(MigrationDiagnostics.TargetInOtherAssembly, migration.Location?.ToLocation(), migration.Name, migration.TargetName));
                isValid = false;
            }

            if (migration.CanBeCreated && migration.FromVersion == null)
            {
                context.ReportDiagnostic(Diagnostic.Create(MigrationDiagnostics.InvalidSequence, migration.Location?.ToLocation(), migration.TargetName, $"FromVersion of '{migration.Name}' does not return a constant"));
                isValid = false;
            }
        }

        if (!isValid)
        {
            return false;
        }

        sequence.Sort(static (left, right) => left.FromVersion != right.FromVersion ? left.FromVersion!.Value.CompareTo(right.FromVersion!.Value) : string.CompareOrdinal(left.FullName, right.FullName));

        for (var i = 0; i < sequence.Count; i++)
        {
            if (sequence[i].FromVersion != i + 1)
            {
                context.ReportDiagnostic(Diagnostic.Create(MigrationDiagnostics.InvalidSequence, sequence[i].Location?.ToLocation(), sequence[i].TargetName, $"'{sequence[i].Name}' is from version {sequence[i].FromVersion} where one from version {i + 1} is needed"));
                return false;
            }
        }

        return true;
    }
}
