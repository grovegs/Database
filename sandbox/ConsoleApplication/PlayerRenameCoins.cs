using GroveGames.Database;
using DataValue = GroveGames.Serialization.DataValue;

namespace ConsoleApplication;

public sealed class PlayerRenameCoins : IMigration<Player>
{
    public int FromVersion => 1;

    public void Apply(DataValue root)
    {
        root.AsObject.Rename("coins", "gold");
    }
}
