using GroveGames.Serialization;

namespace GroveGames.Database;

public interface IMigration<T>
{
    public int FromVersion { get; }
    public void Apply(DataValue root);
}
