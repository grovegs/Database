using GroveGames.Serialization;

namespace GroveGames.Database.Tests;

public sealed class CollectionProfileRenameName : IMigration<CollectionProfile>
{
    public int FromVersion => 1;

    public void Apply(DataValue root)
    {
        root.AsObject.Rename("name", "displayName");
    }
}
