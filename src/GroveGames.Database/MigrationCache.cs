namespace GroveGames.Database;

internal static class MigrationCache<T>
{
    public static Func<IServiceProvider?, IMigration<T>>[]? Factories;
}
