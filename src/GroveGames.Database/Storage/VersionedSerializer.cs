using System.Buffers.Binary;
using GroveGames.Serialization;

namespace GroveGames.Database.Storage;

internal sealed class VersionedSerializer<T>
{
    private const byte ShortPrefix = 0xd4;
    private const byte WidePrefix = 0xd6;
    private const byte VersionExtension = 0x56;
    private const int ShortPrefixLength = 3;
    private const int WidePrefixLength = 6;

    private readonly MessagePackSerializer _serializer;
    private readonly IMigration<T>[] _migrations;
    private readonly int _version;
    private ByteBuffer? _migrated;

    public VersionedSerializer(MessagePackSerializer serializer, IMigration<T>[] migrations)
    {
        _serializer = serializer;
        _migrations = migrations;
        _version = migrations.Length + 1;
        _migrated = null;
    }

    public void Write(T value, ByteBuffer output)
    {
        if (_version > byte.MaxValue)
        {
            var prefix = output.Take(WidePrefixLength);
            prefix[0] = WidePrefix;
            prefix[1] = VersionExtension;
            BinaryPrimitives.WriteUInt32BigEndian(prefix.Slice(2), (uint)_version);
        }
        else if (_version > 1)
        {
            var prefix = output.Take(ShortPrefixLength);
            prefix[0] = ShortPrefix;
            prefix[1] = VersionExtension;
            prefix[2] = (byte)_version;
        }

        _serializer.Serialize(value, output);
    }

    public T? Read(ReadOnlyMemory<byte> payload, out bool isOutdated)
    {
        var stored = ReadVersion(payload.Span, out var prefixLength);
        var data = payload.Slice(prefixLength);
        isOutdated = stored < _version;

        if (stored > _version)
        {
            throw new FormatException($"{typeof(T).Name} data is v{stored}, but this build only knows up to v{_version}.");
        }

        if (!isOutdated)
        {
            return _serializer.Deserialize<T>(data);
        }

        var root = _serializer.Deserialize<DataValue>(data);

        for (var version = stored; version < _version; version++)
        {
            _migrations[version - 1].Apply(root);
        }

        _migrated ??= new ByteBuffer();
        _migrated.Reset();
        _serializer.Serialize(root, _migrated);
        return _serializer.Deserialize<T>(_migrated.WrittenMemory);
    }

    private static int ReadVersion(ReadOnlySpan<byte> payload, out int prefixLength)
    {
        prefixLength = 0;

        if (payload.Length < 2 || payload[1] != VersionExtension)
        {
            return 1;
        }

        long version;

        if (payload[0] == ShortPrefix && payload.Length >= ShortPrefixLength)
        {
            prefixLength = ShortPrefixLength;
            version = payload[2];
        }
        else if (payload[0] == WidePrefix && payload.Length >= WidePrefixLength)
        {
            prefixLength = WidePrefixLength;
            version = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(2));
        }
        else
        {
            return 1;
        }

        if (version is < 1 or > int.MaxValue)
        {
            throw new FormatException($"{typeof(T).Name} data has the invalid version {version}.");
        }

        return (int)version;
    }
}
