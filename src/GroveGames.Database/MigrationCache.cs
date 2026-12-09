namespace GroveGames.Database;

internal static class MigrationCache<T>
{
    public static IMigration<T>[]? Migrations;
}
