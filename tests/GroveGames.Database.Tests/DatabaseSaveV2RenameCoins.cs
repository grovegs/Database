using GroveGames.Serialization;

namespace GroveGames.Database.Tests;

public sealed class DatabaseSaveV2RenameCoins : IMigration<DatabaseSaveV2>
{
    public int FromVersion => 1;

    public void Apply(DataValue root)
    {
        root.AsObject.Rename("coins", "gems");
    }
}
