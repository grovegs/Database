using System.Text;
using GroveGames.Database.Generator.Models;

namespace GroveGames.Database.Generator;

internal static class MigrationRegistrationEmitter
{
    public static string ClassName(string assemblyName)
    {
        var builder = new StringBuilder();
        var upper = true;

        foreach (var character in assemblyName)
        {
            if (!char.IsLetterOrDigit(character))
            {
                upper = true;
                continue;
            }

            builder.Append(upper ? char.ToUpperInvariant(character) : character);
            upper = false;
        }

        if (builder.Length == 0 || char.IsDigit(builder[0]))
        {
            builder.Insert(0, "Assembly");
        }

        return builder.Append("MigrationRegistration").ToString();
    }

    public static string Emit(TargetModel target, bool hasFormatterRegistration, IReadOnlyList<List<MigrationModel>> sequences)
    {
        var code = new CodeBuilder();
        code.Line("#nullable disable");

        if (!target.HasUnityEngine && !target.HasModuleInitializer && !hasFormatterRegistration)
        {
            code.Open("namespace System.Runtime.CompilerServices");
            code.Line("[global::System.AttributeUsage(global::System.AttributeTargets.Method, Inherited = false)]");
            code.Open("internal sealed class ModuleInitializerAttribute : global::System.Attribute");
            code.Close();
            code.Close();
        }

        if (target.HasUnityEngine && target.NeedsAlwaysLinkAssembly && !hasFormatterRegistration)
        {
            code.Line("[assembly: global::UnityEngine.Scripting.AlwaysLinkAssembly]");
        }

        code.Open("namespace GroveGames.Database");

        if (target.HasUnityEngine && target.HasPreserve)
        {
            code.Line("[global::UnityEngine.Scripting.Preserve]");
        }

        code.Open($"internal static class {ClassName(target.AssemblyName)}");

        if (target.HasUnityEngine)
        {
            code.Line("[global::UnityEngine.RuntimeInitializeOnLoadMethod(global::UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]");

            if (target.HasUnityEditor)
            {
                code.Line("[global::UnityEditor.InitializeOnLoadMethod]");
            }
        }
        else
        {
            code.Line("[global::System.Runtime.CompilerServices.ModuleInitializer]");
        }

        if (target.HasUnityEngine && target.HasPreserve)
        {
            code.Line("[global::UnityEngine.Scripting.Preserve]");
        }

        code.Open("internal static void Register()");

        foreach (var sequence in sequences)
        {
            var arguments = new StringBuilder();

            foreach (var migration in sequence)
            {
                arguments.Append(arguments.Length == 0 ? string.Empty : ", ").Append(migration.Services.Count == 0 ? "_" : "services").Append(" => new ").Append(migration.FullName).Append('(');

                for (var i = 0; i < migration.Services.Count; i++)
                {
                    arguments.Append(i == 0 ? string.Empty : ", ").Append("global::GroveGames.Database.Migrations.Resolve<").Append(migration.FullName).Append(", ").Append(migration.Services[i]).Append(">(services)");
                }

                arguments.Append(')');
            }

            code.Line($"global::GroveGames.Database.Migrations.Register<{sequence[0].TargetFullName}>({arguments});");
        }

        code.Close();
        code.Close();
        code.Close();
        return code.ToString();
    }
}
