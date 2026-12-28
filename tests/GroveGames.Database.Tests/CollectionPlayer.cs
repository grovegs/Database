using GroveGames.Serialization;

namespace GroveGames.Database.Tests;

[Schema]
public sealed class CollectionPlayer
{
    public int Id;
    public string? Name;
    public long Gold;
}
