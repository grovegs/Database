namespace GroveGames.Database;

public interface IReadOnlyDocumentCollection<TKey, T> : IReadOnlyCollection<T>
    where TKey : notnull
{
    public bool Contains(TKey key);
    public T Get(TKey key);
    public bool TryGet(TKey key, out T value);
}
