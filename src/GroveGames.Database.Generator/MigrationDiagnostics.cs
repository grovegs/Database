using Microsoft.CodeAnalysis;

namespace GroveGames.Database.Generator;

internal static class MigrationDiagnostics
{
    private const string Category = "GroveGames.Database";

    public static readonly DiagnosticDescriptor InvalidMigration = new(
        "GGD001", "Invalid migration", "Migration '{0}' must be a public or internal, non-abstract, non-generic class or struct with a parameterless constructor", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor InvalidSequence = new(
        "GGD002", "Invalid migration sequence", "The migrations of '{0}' must run from version 1 with none missing or repeated, but {1}", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor TargetInOtherAssembly = new(
        "GGD003", "Migration outside the assembly of its type", "Migration '{0}' is for '{1}', which is declared in another assembly, but a migration must be in the assembly of its type", Category, DiagnosticSeverity.Error, true);
}
