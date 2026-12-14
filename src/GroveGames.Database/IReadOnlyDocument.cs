namespace GroveGames.Database;

public interface IReadOnlyDocument<T>
{
    public T Value { get; }
}
