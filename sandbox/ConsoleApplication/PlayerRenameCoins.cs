using GroveGames.Database;
using GroveGames.Serialization;

namespace ConsoleApplication;

public sealed class PlayerRenameCoins : IMigration<Player>
{
    public int FromVersion => 1;

    public void Apply(DataValue root)
    {
        root.AsObject.Rename("coins", "gold");
    }
}
