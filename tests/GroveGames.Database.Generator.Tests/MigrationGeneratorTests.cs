using System.Collections.Immutable;
using GroveGames.Serialization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GroveGames.Database.Generator.Tests;

public sealed class MigrationGeneratorTests
{
    private const string Unity = """
        namespace UnityEngine
        {
            public enum RuntimeInitializeLoadType { SubsystemRegistration }

            public sealed class RuntimeInitializeOnLoadMethodAttribute : System.Attribute
            {
                public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType)
                {
                }
            }
        }

        namespace UnityEngine.Scripting
        {
            [System.AttributeUsage(System.AttributeTargets.Assembly, AllowMultiple = false)]
            public sealed class AlwaysLinkAssemblyAttribute : System.Attribute
            {
            }

            public sealed class PreserveAttribute : System.Attribute
            {
            }
        }

        namespace UnityEditor
        {
            public sealed class InitializeOnLoadMethodAttribute : System.Attribute
            {
            }
        }

        """;

    private const string Migrations = """
        namespace Game
        {
            using GroveGames.Database;
            using DataValue = GroveGames.Serialization.DataValue;

            public sealed class Save
            {
                public int Level;
            }

            public sealed class SaveXpToLevel : IMigration<Save>
            {
                public int FromVersion => 2;

                public void Apply(DataValue root)
                {
                }
            }

            public sealed class SaveRenameCoins : IMigration<Save>
            {
                public int FromVersion => 1;

                public void Apply(DataValue root)
                {
                }
            }
        }
        """;

    [Fact]
    public void Generate_MigrationsOfOneType_RegistersThemInVersionOrder()
    {
        var result = Run(Migrations);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        var source = Assert.Single(result.GeneratedSources);
        Assert.Contains("internal static class TestsMigrationRegistration", source);
        Assert.Contains("[global::System.Runtime.CompilerServices.ModuleInitializer]", source);
        Assert.Contains("global::GroveGames.Database.Migrations.Register<global::Game.Save>(_ => new global::Game.SaveRenameCoins(), _ => new global::Game.SaveXpToLevel());", source);
    }

    [Fact]
    public void Generate_MigrationsOfTwoTypes_RegistersEachTypeOnce()
    {
        var result = Run("""
            using GroveGames.Database;
            using DataValue = GroveGames.Serialization.DataValue;

            namespace Game;

            public sealed class Save { }

            public struct Settings { }

            internal sealed class SettingsAddVolume : IMigration<Settings>
            {
                public int FromVersion
                {
                    get
                    {
                        return 1;
                    }
                }

                public void Apply(DataValue root)
                {
                }
            }

            public struct SaveAddLevel : IMigration<Save>
            {
                public const int Version = 1;

                public int FromVersion { get; } = Version;

                public SaveAddLevel()
                {
                }

                public void Apply(DataValue root)
                {
                }
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        var source = Assert.Single(result.GeneratedSources);
        Assert.Contains("Migrations.Register<global::Game.Save>(_ => new global::Game.SaveAddLevel());", source);
        Assert.Contains("Migrations.Register<global::Game.Settings>(_ => new global::Game.SettingsAddVolume());", source);
    }

    [Fact]
    public void Generate_AbstractMigration_RegistersOnlyTheClassesDerivedFromIt()
    {
        var result = Run(Header + """
            public abstract class RenameMigration<T> : IMigration<T>
            {
                public abstract int FromVersion { get; }

                public void Apply(DataValue root)
                {
                }
            }

            public sealed class SaveRenameCoins : RenameMigration<Save>
            {
                public override int FromVersion => 1;
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        var source = Assert.Single(result.GeneratedSources);
        Assert.Contains("Migrations.Register<global::Game.Save>(_ => new global::Game.SaveRenameCoins());", source);
        Assert.DoesNotContain("RenameMigration", source);
    }

    [Fact]
    public void Generate_MigrationsDerivedFromPlainBaseClass_RegistersEachOfThem()
    {
        var result = Run(Header + """
            public abstract class RenameBase : IMigration<Save>
            {
                public abstract int FromVersion { get; }

                public void Apply(DataValue root)
                {
                }
            }

            public sealed class SaveRenameCoins : RenameBase
            {
                public override int FromVersion => 1;
            }

            public sealed class SaveRenameGems : RenameBase
            {
                public override int FromVersion => 2;
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        var source = Assert.Single(result.GeneratedSources);
        Assert.Contains("Migrations.Register<global::Game.Save>(_ => new global::Game.SaveRenameCoins(), _ => new global::Game.SaveRenameGems());", source);
    }

    [Fact]
    public void Generate_MigrationWithConstructorParameters_ResolvesThemFromTheServices()
    {
        var result = Run(Header + """
            public interface ICatalog { }

            public sealed class Clock { }

            public sealed class SaveAddGems : IMigration<Save>
            {
                public SaveAddGems(ICatalog catalog, Clock clock)
                {
                }

                public int FromVersion => 1;

                public void Apply(DataValue root)
                {
                }
            }

            public sealed class SaveAddLevel : IMigration<Save>
            {
                public int FromVersion => 2;

                public void Apply(DataValue root)
                {
                }
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        var source = Assert.Single(result.GeneratedSources);
        Assert.Contains("Migrations.Register<global::Game.Save>(services => new global::Game.SaveAddGems(global::GroveGames.Database.Migrations.Resolve<global::Game.SaveAddGems, global::Game.ICatalog>(services), global::GroveGames.Database.Migrations.Resolve<global::Game.SaveAddGems, global::Game.Clock>(services)), _ => new global::Game.SaveAddLevel());", source);
    }

    [Fact]
    public void Generate_NoMigrations_EmitsNothing()
    {
        var result = Run("""
            namespace Game;

            public sealed class Save : System.IEquatable<Save>
            {
                public bool Equals(Save? other)
                {
                    return true;
                }
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.GeneratedSources);
    }

    [Fact]
    public void Generate_UnityCompilation_RegistersOnLoadAndSurvivesStripping()
    {
        var result = Run(Unity + Migrations);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        var source = Assert.Single(result.GeneratedSources);
        Assert.Contains("[global::UnityEngine.RuntimeInitializeOnLoadMethod(global::UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]", source);
        Assert.Contains("[global::UnityEditor.InitializeOnLoadMethod]", source);
        Assert.Contains("[assembly: global::UnityEngine.Scripting.AlwaysLinkAssembly]", source);
        Assert.Contains("[global::UnityEngine.Scripting.Preserve]", source);
        Assert.DoesNotContain("ModuleInitializer", source);
    }

    [Theory]
    [InlineData("[GroveGames.Serialization.Schema] public sealed class Other { public int Value; }")]
    [InlineData("[GroveGames.Serialization.Formatter] public sealed class OtherFormatter { }")]
    [InlineData("[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]")]
    public void Generate_UnityCompilationAlreadyAlwaysLinked_DoesNotLinkItAgain(string declaration)
    {
        var result = Run(declaration + "\n" + Unity + Migrations);

        Assert.Empty(result.GeneratorDiagnostics);
        var source = Assert.Single(result.GeneratedSources);
        Assert.DoesNotContain("AlwaysLinkAssembly", source);
        Assert.Contains("[global::UnityEngine.Scripting.Preserve]", source);
    }

    [Theory]
    [InlineData("public sealed class SaveAddLevel<T> : IMigration<T> { public int FromVersion => 1; public void Apply(DataValue root) { } }")]
    [InlineData("public sealed class SaveAddLevel : IMigration<Save> { public SaveAddLevel() { } public SaveAddLevel(int step) { } public int FromVersion => 1; public void Apply(DataValue root) { } }")]
    [InlineData("public sealed class SaveAddLevel : IMigration<Save> { public SaveAddLevel(ref int step) { } public int FromVersion => 1; public void Apply(DataValue root) { } }")]
    [InlineData("public sealed class SaveAddLevel : IMigration<Save> { private SaveAddLevel() { } public int FromVersion => 1; public void Apply(DataValue root) { } }")]
    [InlineData("public sealed class Outer { private sealed class SaveAddLevel : IMigration<Save> { public int FromVersion => 1; public void Apply(DataValue root) { } } }")]
    public void Generate_MigrationThatCannotBeCreated_ReportsInvalidMigration(string declaration)
    {
        var result = Run(Header + declaration);

        Assert.Equal("GGD001", Assert.Single(result.GeneratorDiagnostics).Id);
        Assert.Empty(result.GeneratedSources);
    }

    [Theory]
    [InlineData(2, 3)]
    [InlineData(1, 3)]
    [InlineData(1, 1)]
    [InlineData(0, 1)]
    public void Generate_SequenceNotFromVersionOneWithoutGaps_ReportsInvalidSequence(int first, int second)
    {
        var result = Run(Header + $$"""
            public sealed class SaveFirst : IMigration<Save> { public int FromVersion => {{first}}; public void Apply(DataValue root) { } }
            public sealed class SaveSecond : IMigration<Save> { public int FromVersion => {{second}}; public void Apply(DataValue root) { } }
            """);

        Assert.Equal("GGD002", Assert.Single(result.GeneratorDiagnostics).Id);
        Assert.Empty(result.GeneratedSources);
    }

    [Theory]
    [InlineData("public int FromVersion => System.Environment.ProcessorCount;")]
    [InlineData("public int FromVersion { get; set; }")]
    [InlineData("private readonly int _version = 1; public int FromVersion => _version;")]
    public void Generate_FromVersionNotConstant_ReportsInvalidSequence(string property)
    {
        var result = Run(Header + $$"""
            public sealed class SaveAddLevel : IMigration<Save> { {{property}} public void Apply(DataValue root) { } }
            """);

        Assert.Equal("GGD002", Assert.Single(result.GeneratorDiagnostics).Id);
        Assert.Empty(result.GeneratedSources);
    }

    [Fact]
    public void Generate_MigrationForTypeOfOtherAssembly_ReportsTargetInOtherAssembly()
    {
        var result = Run(Header + """
            public sealed class VersionAddBuild : IMigration<System.Version> { public int FromVersion => 1; public void Apply(DataValue root) { } }
            """);

        Assert.Equal("GGD003", Assert.Single(result.GeneratorDiagnostics).Id);
        Assert.Empty(result.GeneratedSources);
    }

    [Fact]
    public void Generate_OneInvalidSequence_StillRegistersTheOthers()
    {
        var result = Run(Header + """
            public sealed class Settings { }
            public sealed class SaveFromTwo : IMigration<Save> { public int FromVersion => 2; public void Apply(DataValue root) { } }
            public sealed class SettingsAddVolume : IMigration<Settings> { public int FromVersion => 1; public void Apply(DataValue root) { } }
            """);

        Assert.Equal("GGD002", Assert.Single(result.GeneratorDiagnostics).Id);
        var source = Assert.Single(result.GeneratedSources);
        Assert.Contains("Migrations.Register<global::Game.Settings>(_ => new global::Game.SettingsAddVolume());", source);
        Assert.DoesNotContain("SaveFromTwo", source);
    }

    private const string Header = """
        using GroveGames.Database;
        using DataValue = GroveGames.Serialization.DataValue;

        namespace Game;

        public sealed class Save { }

        """;

    private static GeneratorResult Run(string source)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path))
            .Append(MetadataReference.CreateFromFile(typeof(IMigration<>).Assembly.Location))
            .Append(MetadataReference.CreateFromFile(typeof(DataValue).Assembly.Location));
        var compilation = CSharpCompilation.Create(
            "Tests",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new MigrationGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        var run = driver.GetRunResult();

        return new GeneratorResult(
            diagnostics,
            output.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToImmutableArray(),
            run.GeneratedTrees.Select(tree => tree.ToString()).ToImmutableArray());
    }

    private sealed record GeneratorResult(ImmutableArray<Diagnostic> GeneratorDiagnostics, ImmutableArray<Diagnostic> CompilationErrors, ImmutableArray<string> GeneratedSources);
}
