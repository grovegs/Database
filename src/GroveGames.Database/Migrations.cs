using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace GroveGames.Database;

public static class Migrations
{
    private static readonly object s_lock = new();
    private static bool s_moduleInitializersUnsupported;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Register<T>(params Func<IServiceProvider?, IMigration<T>>[] factories)
    {
        ArgumentNullException.ThrowIfNull(factories);

        for (var i = 0; i < factories.Length; i++)
        {
            if (factories[i] is null)
            {
                throw new ArgumentException($"The migration of {typeof(T).Name} from v{i + 1} is missing.", nameof(factories));
            }
        }

        lock (s_lock)
        {
            var existing = MigrationCache<T>.Factories;

            if (existing is null)
            {
                Volatile.Write(ref MigrationCache<T>.Factories, factories.AsSpan().ToArray());
                return;
            }

            if (!AreSame(existing, factories))
            {
                throw new InvalidOperationException($"{typeof(T).Name} already has other migrations, or a store of it was opened before its migrations were registered.");
            }
        }
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public static TService Resolve<TMigration, TService>(IServiceProvider? services)
    {
        if (services is null)
        {
            throw new InvalidOperationException($"{typeof(TMigration).Name} needs {typeof(TService).Name}, but the database was created without services.");
        }

        if (services.GetService(typeof(TService)) is not TService service)
        {
            throw new InvalidOperationException($"{typeof(TMigration).Name} needs {typeof(TService).Name}, but the services of the database do not have it.");
        }

        return service;
    }

    internal static Func<IServiceProvider?, IMigration<T>>[] Get<T>()
    {
        var factories = Volatile.Read(ref MigrationCache<T>.Factories);

        if (factories is not null)
        {
            return factories;
        }

        RunModuleInitializer(typeof(T));

        lock (s_lock)
        {
            MigrationCache<T>.Factories ??= [];
            return MigrationCache<T>.Factories;
        }
    }

    private static bool AreSame<T>(Func<IServiceProvider?, IMigration<T>>[] existing, Func<IServiceProvider?, IMigration<T>>[] factories)
    {
        if (existing.Length != factories.Length)
        {
            return false;
        }

        for (var i = 0; i < existing.Length; i++)
        {
            if (!existing[i].Equals(factories[i]))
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
