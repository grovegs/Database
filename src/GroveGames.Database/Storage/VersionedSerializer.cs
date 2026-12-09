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
    private readonly Func<IServiceProvider?, IMigration<T>>[] _factories;
    private readonly IServiceProvider? _services;
    private readonly IMigration<T>?[] _migrations;
    private readonly int _version;

    public VersionedSerializer(MessagePackSerializer serializer, Func<IServiceProvider?, IMigration<T>>[] factories, IServiceProvider? services)
    {
        _serializer = serializer;
        _factories = factories;
        _services = services;
        _migrations = new IMigration<T>?[factories.Length];
        _version = factories.Length + 1;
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
            CreateOrGetMigration(version - 1).Apply(root);
        }

        var migrated = new ByteBuffer();
        _serializer.Serialize(root, migrated);
        return _serializer.Deserialize<T>(migrated.WrittenMemory);
    }

    private IMigration<T> CreateOrGetMigration(int index)
    {
        var migration = _migrations[index];

        if (migration is not null)
        {
            return migration;
        }

        migration = _factories[index](_services);

        if (migration is null || migration.FromVersion != index + 1)
        {
            throw new InvalidOperationException($"The migration of {typeof(T).Name} registered for v{index + 1} is {(migration is null ? "missing" : $"{migration.GetType().Name}, which is from v{migration.FromVersion}")}.");
        }

        _migrations[index] = migration;
        return migration;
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
