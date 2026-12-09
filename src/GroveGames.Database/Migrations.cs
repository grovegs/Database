using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace GroveGames.Database;

public static class Migrations
{
    private static readonly object s_lock = new();
    private static bool s_moduleInitializersUnsupported;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Register<T>(params IMigration<T>[] migrations)
    {
        ArgumentNullException.ThrowIfNull(migrations);

        for (var i = 0; i < migrations.Length; i++)
        {
            if (migrations[i] is null || migrations[i].FromVersion != i + 1)
            {
                throw new ArgumentException($"The migrations of {typeof(T).Name} must be in order from v1 with none missing, but the one at index {i} is not from v{i + 1}.", nameof(migrations));
            }
        }

        lock (s_lock)
        {
            var existing = MigrationCache<T>.Migrations;

            if (existing is null)
            {
                Volatile.Write(ref MigrationCache<T>.Migrations, migrations.AsSpan().ToArray());
                return;
            }

            if (!AreSameTypes(existing, migrations))
            {
                throw new InvalidOperationException($"{typeof(T).Name} already has other migrations, or a store of it was opened before its migrations were registered.");
            }
        }
    }

    internal static IMigration<T>[] Get<T>()
    {
        var migrations = Volatile.Read(ref MigrationCache<T>.Migrations);

        if (migrations is not null)
        {
            return migrations;
        }

        RunModuleInitializer(typeof(T));

        lock (s_lock)
        {
            MigrationCache<T>.Migrations ??= [];
            return MigrationCache<T>.Migrations;
        }
    }

    private static bool AreSameTypes<T>(IMigration<T>[] existing, IMigration<T>[] migrations)
    {
        if (existing.Length != migrations.Length)
        {
            return false;
        }

        for (var i = 0; i < existing.Length; i++)
        {
            if (existing[i].GetType() != migrations[i].GetType())
            {
                return false;
            }
        }

        return true;
    }

    private static void RunModuleInitializer(Type type)
    {
        if (Volatile.Read(ref s_moduleInitializersUnsupported))
        {
            return;
        }

        try
        {
            RuntimeHelpers.RunModuleConstructor(type.Module.ModuleHandle);
        }
        catch (NotSupportedException)
        {
            Volatile.Write(ref s_moduleInitializersUnsupported, true);
        }
    }
}
