using System.Buffers;
using GroveGames.Database.Storage;
using GroveGames.Serialization;

namespace GroveGames.Database;

public sealed class Document<T> : IDocument<T>, IStore
    where T : new()
{
    private const int CompactionThreshold = 16;

    private readonly StoreFile _file;
    private readonly VersionedSerializer<T> _serializer;
    private T _value;
    private int _entryCount;

    internal Document(string path, VersionedSerializer<T> serializer, IEntrySigner signer)
    {
        _serializer = serializer;
        _file = StoreFile.Open(path, StoreKind.Document, signer);

        try
        {
            _value = Load();
        }
        catch
        {
            _file.Dispose();
            throw;
        }
    }

    public T Value => _value;

    bool IStore.IsCollection => false;

    public void Set(T value)
    {
        value ??= new T();
        WriteValue(value);
        _value = value;
        _entryCount++;
    }

    object? IStore.Inspect()
    {
        return _value;
    }

    void IStore.Write(object value)
    {
        if (value is not T typed)
        {
            throw new ArgumentException($"The value must be a {typeof(T).Name}.", nameof(value));
        }

        Set(typed);
    }

    void IStore.WriteItem(int index, object value)
    {
        throw new InvalidOperationException("A document has no items.");
    }

    void IStore.WriteJson(JsonSerializer serializer, IBufferWriter<byte> output)
    {
        serializer.Serialize(_value, output);
    }

    void IStore.Sync()
    {
        _file.Sync();

        if (_entryCount > CompactionThreshold)
        {
            _file.Rewrite(this, static (_, document) => document.WriteValue(document._value));
            _entryCount = 1;
        }
    }

    void IStore.Clear()
    {
        Set(new T());
    }

    void IDisposable.Dispose()
    {
        _file.Dispose();
    }

    private void WriteValue(T value)
    {
        _serializer.Write(value, _file.BeginEntry(EntryKind.Value));
        _file.CommitEntry();
    }

    private T Load()
    {
        var entries = _file.Entries;
        var latest = -1;

        for (var i = entries.Count - 1; i >= 0; i--)
        {
            if (entries[i].Kind == EntryKind.Value)
            {
                latest = i;
                break;
            }
        }

        if (latest < 0)
        {
            _entryCount = entries.Count;
            _file.ReleaseContents();
            return new T();
        }

        _entryCount = 1;

        var payload = _file.Contents.AsMemory(entries[latest].PayloadStart, entries[latest].PayloadLength);
        var value = _serializer.Read(payload, out var isOutdated) ?? new T();

        if (isOutdated)
        {
            _file.Rewrite((this, value), static (_, state) => state.Item1.WriteValue(state.value));
        }
        else if (entries.Count > CompactionThreshold)
        {
            _file.Rewrite(entries[latest], static (file, entry) => file.CopyEntry(entry));
        }
        else
        {
            _entryCount = entries.Count;
        }

        _file.ReleaseContents();
        return value;
    }
}
