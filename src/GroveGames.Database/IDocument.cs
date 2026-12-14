namespace GroveGames.Database;

public interface IDocument<T> : IReadOnlyDocument<T>
{
    public void Set(T value);
}
