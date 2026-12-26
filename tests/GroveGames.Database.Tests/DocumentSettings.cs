using GroveGames.Serialization;

namespace GroveGames.Database.Tests;

[Schema]
public sealed class DocumentSettings
{
    public float Volume = 1f;
    public string? Language;
}
