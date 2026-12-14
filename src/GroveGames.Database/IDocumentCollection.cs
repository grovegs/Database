namespace GroveGames.Database;

public interface IDocumentCollection<TKey, T> : IReadOnlyDocumentCollection<TKey, T>
    where TKey : notnull
{
    public void Upsert(T value);
    public bool Remove(TKey key);
    public void Clear();
}
