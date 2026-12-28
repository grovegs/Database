using GroveGames.Serialization;

namespace GroveGames.Database.Tests;

public sealed class CollectionRankAddScore : IMigration<CollectionRank>
{
    public static int Applied;

    public int FromVersion => 1;

    public void Apply(DataValue root)
    {
        Applied++;
        root.AsObject.Rename("gold", "score");
    }
}
