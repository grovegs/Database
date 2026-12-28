using GroveGames.Serialization;

namespace GroveGames.Database.Tests;

public sealed class DatabaseSaveXpToLevel : IMigration<DatabaseSave>
{
    public int FromVersion => 2;

    public void Apply(DataValue root)
    {
        var save = root.AsObject;
        save["level"] = save.TryGetValue("xp", out var xp) ? xp.AsInt64 / 100 : 0;
        save.Remove("xp");
    }
}
