using GroveGames.Serialization;

namespace GroveGames.Database.Tests;

public sealed class DatabaseSaveRenameCoins : IMigration<DatabaseSave>
{
    public static int Applied;

    public int FromVersion => 1;

    public void Apply(DataValue root)
    {
        Applied++;
        root.AsObject.Rename("coins", "gems");
    }
}
